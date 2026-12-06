using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VritraGcsWeb.Data;
using VritraGcsWeb.DTOs;
using VritraGcsWeb.Models;
using VritraGcsWeb.Services;

namespace VritraGcsWeb.Controllers.Api;

[ApiController]
[Route("api/telemetry")]
public class TelemetryApiController : ControllerBase
{
    private readonly VritraDbContext _db;
    private readonly TelemetryIngestionService _ingestion;
    private readonly BasePacketParser _parser;

    public TelemetryApiController(
        VritraDbContext db,
        TelemetryIngestionService ingestion,
        BasePacketParser parser)
    {
        _db = db;
        _ingestion = ingestion;
        _parser = parser;
    }

    [HttpGet]
    public async Task<ActionResult<List<TelemetryPacket>>> GetAll([FromQuery] int limit = 50)
    {
        var list = await _db.TelemetryPackets
            .OrderByDescending(p => p.Id)
            .Take(Math.Clamp(limit, 1, 500))
            .ToListAsync();
        return Ok(list);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TelemetryPacket>> GetById(int id)
    {
        var packet = await _db.TelemetryPackets.FindAsync(id);
        return packet is null ? NotFound() : Ok(packet);
    }

    [HttpGet("stats")]
    public async Task<ActionResult<TelemetryStatsDto>> GetStats()
    {
        int count = await _db.TelemetryPackets.CountAsync();
        if (count == 0) return Ok(new TelemetryStatsDto(0, 0, 0, 0, 0));

        var stats = new TelemetryStatsDto(
            TotalPackets: count,
            MaxAltitudeM: await _db.TelemetryPackets.MaxAsync(p => p.AltM),
            MinBusVoltageV: await _db.TelemetryPackets.MinAsync(p => p.BusV),
            AverageRssiDbm: Math.Round(await _db.TelemetryPackets.AverageAsync(p => p.Rssi), 2),
            ActiveAlarmCount: await _db.AlarmEvents.CountAsync()
        );
        return Ok(stats);
    }

    [HttpPost]
    public async Task<ActionResult<TelemetryPacket>> Create([FromBody] TelemetryIngestDto dto)
    {
        var entity = new TelemetryPacket
        {
            TeamId = dto.TeamId,
            TimeS = dto.TimeS,
            Pkt = dto.Pkt,
            AltM = dto.AltM,
            PresPa = dto.PresPa,
            TempC = dto.TempC,
            BusV = dto.BusV,
            Lat = dto.Lat,
            Lon = dto.Lon,
            GpsAltM = dto.GpsAltM,
            Sats = dto.Sats,
            SpinRate = dto.SpinRate,
            FlightState = dto.FlightState,
            HumPct = dto.HumPct,
            Rssi = dto.Rssi,
            Snr = dto.Snr,
            FreqMhz = dto.FreqMhz
        };

        var saved = await _ingestion.ProcessAndStoreAsync(entity);
        return CreatedAtAction(nameof(GetById), new { id = saved.Id }, saved);
    }

    [HttpPost("raw-csv")]
    public async Task<ActionResult<TelemetryPacket>> IngestRawCsv([FromBody] RawCsvIngestDto dto)
    {
        try
        {
            TelemetryPacket parsed = _parser.Parse(dto.RawLine);
            TelemetryPacket saved = await _ingestion.ProcessAndStoreAsync(parsed);
            return CreatedAtAction(nameof(GetById), new { id = saved.Id }, saved);
        }
        catch (FormatException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] TelemetryIngestDto dto)
    {
        var existing = await _db.TelemetryPackets.FindAsync(id);
        if (existing is null) return NotFound();

        existing.AltM = dto.AltM;
        existing.TempC = dto.TempC;
        existing.BusV = dto.BusV;
        existing.Rssi = dto.Rssi;
        existing.FlightState = dto.FlightState;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var existing = await _db.TelemetryPackets.FindAsync(id);
        if (existing is null) return NotFound();

        _db.TelemetryPackets.Remove(existing);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
