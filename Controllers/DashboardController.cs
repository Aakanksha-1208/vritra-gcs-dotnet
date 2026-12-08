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
    private readonly FlightSimulatorService _sim;

    public DashboardController(
        VritraDbContext db,
        TelemetryIngestionService ingestion,
        IRadioCalculator radio,
        IRepository<UplinkCommand> cmdRepo,
        ITelemetryCsvExporter csv,
        FlightSimulatorService sim)
    {
        _db = db;
        _ingestion = ingestion;
        _radio = radio;
        _cmdRepo = cmdRepo;
        _csv = csv;
        _sim = sim;
    }

    public async Task<IActionResult> Index()
    {
        var packets = await _db.TelemetryPackets
            .OrderByDescending(p => p.Id)
            .Take(30)
            .ToListAsync();

        ViewData["OperatorSession"] = HttpContext.Session.GetString("ActiveOperator") ?? "Guest Observer";
        return View(packets);
    }

    private static double Safe(double v) => double.IsFinite(v) ? v : 0.0;

    [HttpGet]
    public async Task<IActionResult> LiveFeed()
    {
        var packets = await _db.TelemetryPackets
            .OrderByDescending(p => p.Id)
            .Take(35)
            .ToListAsync();

        foreach (var p in packets)
        {
            p.AltM = Safe(p.AltM);
            p.PresPa = Safe(p.PresPa);
            p.TempC = Safe(p.TempC);
            p.BusV = Safe(p.BusV);
            p.AirDensity = Safe(p.AirDensity);
            p.PressureAltM = Safe(p.PressureAltM);
            p.DewPointC = Safe(p.DewPointC);
            p.LinkMarginDb = Safe(p.LinkMarginDb);
            p.RangeFromPadM = Safe(p.RangeFromPadM);
            p.Rssi = Safe(p.Rssi);
            p.SpinRate = Safe(p.SpinRate);
            p.Lat = Safe(p.Lat);
            p.Lon = Safe(p.Lon);
        }

        var alarms = await _db.AlarmEvents
            .OrderByDescending(a => a.Id)
            .Take(6)
            .ToListAsync();

        int total = await _db.TelemetryPackets.CountAsync();
        double maxAlt = packets.Any() ? packets.Max(p => p.AltM) : 0.0;
        double minBusV = packets.Any() ? packets.Min(p => p.BusV) : 0.0;
        double avgRssi = packets.Any() ? Math.Round(packets.Average(p => p.Rssi), 1) : 0.0;

        return Json(new
        {
            sim = new
            {
                isRunning = _sim.IsRunning,
                manualMode = _sim.ManualMode,
                speed = _sim.SpeedMultiplier,
                forceLowVoltage = _sim.ForceLowVoltage,
                sensorDropout = _sim.SensorDropout,
                roll = Safe(_sim.RollDeg),
                pitch = Safe(_sim.PitchDeg),
                yaw = Safe(_sim.YawDeg),
                spin = Safe(_sim.SpinDps),
                alt = Safe(_sim.ManualAltM),
                busV = Safe(_sim.ManualBusV),
                state = _sim.ManualState
            },
            stats = new { total, maxAlt, minBusV, avgRssi },
            latest = packets.FirstOrDefault(),
            history = packets.OrderBy(p => p.Id).ToList(),
            alarms
        });
    }

    [HttpPost]
    public IActionResult ControlSim([FromBody] SimControlRequest req)
    {
        if (req.Action == "toggleRun") _sim.IsRunning = !_sim.IsRunning;
        else if (req.Action == "toggleFault") _sim.ForceLowVoltage = !_sim.ForceLowVoltage;
        else if (req.Action == "toggleDropout") _sim.SensorDropout = !_sim.SensorDropout;
        else if (req.Action == "reset") _sim.Reset();
        else if (req.Action == "setSpeed" && req.Speed.HasValue)
        {
            _sim.SpeedMultiplier = req.Speed.Value;
            _sim.IsRunning = true;
        }
        else if (req.Action == "setMode" && req.ManualMode.HasValue)
        {
            _sim.ManualMode = req.ManualMode.Value;
            _sim.IsRunning = true;
        }
        else if (req.Action == "update")
        {
            _sim.ManualMode = true;
            _sim.IsRunning = true;
            if (req.Roll.HasValue) _sim.RollDeg = req.Roll.Value;
            if (req.Pitch.HasValue) _sim.PitchDeg = req.Pitch.Value;
            if (req.Yaw.HasValue) _sim.YawDeg = req.Yaw.Value;
            if (req.Spin.HasValue) _sim.SpinDps = req.Spin.Value;
            if (req.Alt.HasValue) _sim.ManualAltM = req.Alt.Value;
            if (req.BusV.HasValue) _sim.ManualBusV = req.BusV.Value;
            if (req.State.HasValue) _sim.ManualState = req.State.Value;
        }
        return Ok(new { ok = true });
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
        return View(_radio.Compute(new RadioToolboxViewModel()));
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
            TempData["Notice"] = "No telemetry CSV logged yet.";
            return RedirectToAction(nameof(Index));
        }
        return File(System.IO.File.ReadAllBytes(path), "text/csv", "Flight_2026-INSPACe-CAN-7USAT-025.csv");
    }
}

public class SimControlRequest
{
    public string Action { get; set; } = "";
    public bool? ManualMode { get; set; }
    public double? Speed { get; set; }
    public double? Roll { get; set; }
    public double? Pitch { get; set; }
    public double? Yaw { get; set; }
    public double? Spin { get; set; }
    public double? Alt { get; set; }
    public double? BusV { get; set; }
    public int? State { get; set; }
}
