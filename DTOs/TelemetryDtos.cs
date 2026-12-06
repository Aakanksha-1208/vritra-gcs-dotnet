using System.ComponentModel.DataAnnotations;

namespace VritraGcsWeb.DTOs;

public record TelemetryIngestDto(
    [Required] string TeamId,
    double TimeS,
    int Pkt,
    double AltM,
    double PresPa,
    double TempC,
    double BusV,
    double Lat,
    double Lon,
    double GpsAltM,
    int Sats,
    double SpinRate,
    int FlightState,
    double HumPct,
    double Rssi,
    double Snr,
    double FreqMhz
);

public record RawCsvIngestDto([Required] string RawLine);

public record TelemetryStatsDto(
    int TotalPackets,
    double MaxAltitudeM,
    double MinBusVoltageV,
    double AverageRssiDbm,
    int ActiveAlarmCount
);
