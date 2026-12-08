using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VritraGcsWeb.Data;

namespace VritraGcsWeb.Controllers;

public class HomeController : Controller
{
    private readonly VritraDbContext _db;

    public HomeController(VritraDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        int totalPackets = await _db.TelemetryPackets.CountAsync();
        double maxAlt = totalPackets > 0
            ? await _db.TelemetryPackets.MaxAsync(p => p.AltM)
            : 0.0;
        int alarmCount = await _db.AlarmEvents.CountAsync();
        int commandCount = await _db.UplinkCommands.CountAsync();

        ViewBag.TotalPackets = totalPackets;
        ViewBag.MaxAltitude = Math.Round(maxAlt, 1);
        ViewBag.AlarmCount = alarmCount;
        ViewBag.CommandCount = commandCount;

        return View();
    }

    public IActionResult Architecture()
    {
        return View();
    }
}
