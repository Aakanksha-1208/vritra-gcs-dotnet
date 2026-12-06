using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VritraGcsWeb.Data;
using VritraGcsWeb.Interfaces;
using VritraGcsWeb.Models;
using VritraGcsWeb.Services;

namespace VritraGcsWeb.Controllers;

public class DashboardController : Controller
{
    private readonly VritraDbContext _db;
    private readonly TelemetryIngestionService _ingestion;
    private readonly IRadioCalculator _radio;
    private readonly IRepository<UplinkCommand> _cmdRepo;
    private readonly ITelemetryCsvExporter _csv;

    public DashboardController(
        VritraDbContext db,
        TelemetryIngestionService ingestion,
        IRadioCalculator radio,
        IRepository<UplinkCommand> cmdRepo,
        ITelemetryCsvExporter csv)
    {
        _db = db;
        _ingestion = ingestion;
        _radio = radio;
        _cmdRepo = cmdRepo;
        _csv = csv;
    }

    public async Task<IActionResult> Index()
    {
        var packets = await _db.TelemetryPackets
            .OrderByDescending(p => p.Id)
            .Take(25)
            .ToListAsync();

        var alarms = await _db.AlarmEvents
            .OrderByDescending(a => a.Id)
            .Take(10)
            .ToListAsync();

        ViewBag.TotalPackets = await _db.TelemetryPackets.CountAsync();
        ViewBag.MaxAltitude = packets.Any() ? packets.Max(p => p.AltM) : 0.0;
        ViewBag.MinBusV = packets.Any() ? packets.Min(p => p.BusV) : 0.0;
        ViewBag.AvgRssi = packets.Any() ? Math.Round(packets.Average(p => p.Rssi), 1) : 0.0;
        ViewBag.Alarms = alarms;
        ViewData["OperatorSession"] = HttpContext.Session.GetString("ActiveOperator") ?? "Guest Observer";

        return View(packets);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SimulatePacket(bool triggerLowVoltage = false)
    {
        int nextPkt = (await _db.TelemetryPackets.CountAsync()) + 1;
        double t = nextPkt * 2.0;
        double alt = Math.Max(0.0, 750.0 - (nextPkt * 12.5));
        int state = nextPkt < 3 ? 0 : (nextPkt < 10 ? 1 : (nextPkt < 25 ? 2 : 3));
        double pres = 101325.0 * Math.Pow(1.0 - 2.25577e-5 * alt, 5.25588);

        var packet = new TelemetryPacket
        {
            TeamId = "2026-INSPACe-CAN-7USAT-025",
            TimeS = t,
            Pkt = nextPkt,
            AltM = Math.Round(alt, 2),
            PresPa = Math.Round(pres, 1),
            TempC = Math.Round(24.5 - 0.0065 * alt, 2),
            BusV = triggerLowVoltage ? 9.25 : Math.Round(12.3 - nextPkt * 0.02, 2),
            Lat = Math.Round(26.7400 + nextPkt * 0.00015, 7),
            Lon = Math.Round(83.8900 + nextPkt * 0.00022, 7),
            GpsAltM = Math.Round(alt + 4.1, 2),
            Sats = 12,
            SpinRate = state >= 2 ? 14.5 : 0.5,
            FlightState = state,
            HumPct = 51.0,
            Rssi = Math.Round(-68.0 - alt * 0.02, 1),
            Snr = 10.2,
            FreqMhz = 866.50
        };

        await _ingestion.ProcessAndStoreAsync(packet);
        TempData["Notice"] = $"Packet #{nextPkt} processed and logged (Status: {packet.AlarmStatus}).";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Commands()
    {
        var history = (await _cmdRepo.GetAllAsync()).OrderByDescending(c => c.Id).ToList();
        ViewBag.CommandHistory = history;
        return View(new UplinkCommand());
    }

    [Authorize(Roles = "FlightDirector")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendCommand(UplinkCommand model)
    {
        model.OperatorName = User.Identity?.Name ?? "operator";
        model.SentUtc = DateTime.UtcNow;
        model.Status = "DISPATCHED";

        if (!ModelState.IsValid)
        {
            ViewBag.CommandHistory = (await _cmdRepo.GetAllAsync()).OrderByDescending(c => c.Id).ToList();
            return View("Commands", model);
        }

        await _cmdRepo.AddAsync(model);
        TempData["Notice"] = $"Uplink command {model.CommandCode} dispatched.";
        return RedirectToAction(nameof(Commands));
    }

    [Authorize(Roles = "FlightDirector")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCommand(int id)
    {
        await _cmdRepo.DeleteAsync(id);
        TempData["Notice"] = $"Command record #{id} deleted.";
        return RedirectToAction(nameof(Commands));
    }

    [HttpGet]
    public IActionResult RadioToolbox()
    {
        var model = _radio.Compute(new RadioToolboxViewModel());
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult RadioToolbox(RadioToolboxViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        return View(_radio.Compute(model));
    }

    public IActionResult DownloadCsv()
    {
        string path = _csv.GetCsvFilePath();
        if (!System.IO.File.Exists(path))
        {
            TempData["Notice"] = "No telemetry CSV logged yet. Simulate or ingest a packet first.";
            return RedirectToAction(nameof(Index));
        }
        byte[] bytes = System.IO.File.ReadAllBytes(path);
        return File(bytes, "text/csv", "Flight_2026-INSPACe-CAN-7USAT-025.csv");
    }
}
