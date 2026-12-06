using System.Globalization;
using VritraGcsWeb.Interfaces;
using VritraGcsWeb.Models;

namespace VritraGcsWeb.Services;

public abstract class BasePacketParser
{
    public abstract TelemetryPacket Parse(string rawLine);

    protected static double ParseFinite(string[] parts, int index, double fallback = 0.0)
    {
        if (index < 0 || index >= parts.Length) return fallback;
        string cell = parts[index].Trim();
        if (double.TryParse(cell, NumberStyles.Float, CultureInfo.InvariantCulture, out double val)
            && double.IsFinite(val))
        {
            return val;
        }
        return fallback;
    }
}

public class VritraCsvParser : BasePacketParser
{
    private const string DefaultTeamId = "2026-INSPACe-CAN-7USAT-025";

    public override TelemetryPacket Parse(string rawLine)
    {
        if (string.IsNullOrWhiteSpace(rawLine))
            throw new FormatException("Telemetry CSV line is empty.");

        string cleaned = rawLine.Trim().TrimStart('$').TrimEnd('*');
        string[] parts = cleaned.Split(',');

        int offset = 0;
        string teamId = DefaultTeamId;
        if (parts.Length > 0 && parts[0].Trim().StartsWith("2026-"))
        {
            teamId = parts[0].Trim();
            offset = 1;
        }

        return new TelemetryPacket
        {
            TeamId = teamId,
            ReceivedUtc = DateTime.UtcNow,
            TimeS = ParseFinite(parts, offset + 0),
            Pkt = (int)Math.Round(ParseFinite(parts, offset + 1)),
            AltM = ParseFinite(parts, offset + 2),
            PresPa = ParseFinite(parts, offset + 3, 101325.0),
            TempC = ParseFinite(parts, offset + 4, 24.0),
            BusV = ParseFinite(parts, offset + 5, 12.2),
            Lat = ParseFinite(parts, offset + 7),
            Lon = ParseFinite(parts, offset + 8),
            GpsAltM = ParseFinite(parts, offset + 9),
            Sats = (int)Math.Round(ParseFinite(parts, offset + 10)),
            SpinRate = ParseFinite(parts, offset + 14),
            FlightState = (int)Math.Round(ParseFinite(parts, offset + 15)),
            HumPct = ParseFinite(parts, offset + 19, 50.0),
            Rssi = ParseFinite(parts, offset + 58, -70.0),
            Snr = ParseFinite(parts, offset + 59, 10.0),
            FreqMhz = ParseFinite(parts, offset + 60, 866.50)
        };
    }
}

public class TelemetryCsvExporter : ITelemetryCsvExporter
{
    private readonly string _csvPath;
    private static readonly SemaphoreSlim FileLock = new(1, 1);

    public TelemetryCsvExporter(IWebHostEnvironment env)
    {
        string logDir = Path.Combine(env.ContentRootPath, "MissionLogs");
        Directory.CreateDirectory(logDir);
        _csvPath = Path.Combine(logDir, "Flight_2026-INSPACe-CAN-7USAT-025.csv");
    }

    public string GetCsvFilePath() => _csvPath;

    public async Task AppendPacketAsync(TelemetryPacket p)
    {
        await FileLock.WaitAsync();
        try
        {
            bool writeHeader = !File.Exists(_csvPath) || new FileInfo(_csvPath).Length == 0;
            await using var writer = new StreamWriter(_csvPath, append: true) { AutoFlush = true };
            if (writeHeader)
            {
                await writer.WriteLineAsync("TEAM_ID,TIME_S,PKT,ALT_M,PRES_PA,TEMP_C,BUS_V,LAT,LON,GPS_ALT_M,SATS,SPIN_RATE,STATE,RSSI,SNR,ALARM");
            }
            string row = string.Format(CultureInfo.InvariantCulture,
                "{0},{1:F2},{2},{3:F2},{4:F1},{5:F2},{6:F3},{7:F7},{8:F7},{9:F2},{10},{11:F2},{12},{13:F1},{14:F1},{15}",
                p.TeamId, p.TimeS, p.Pkt, p.AltM, p.PresPa, p.TempC, p.BusV,
                p.Lat, p.Lon, p.GpsAltM, p.Sats, p.SpinRate, p.FlightState, p.Rssi, p.Snr, p.AlarmStatus);
            await writer.WriteLineAsync(row);
        }
        finally
        {
            FileLock.Release();
        }
    }
}
