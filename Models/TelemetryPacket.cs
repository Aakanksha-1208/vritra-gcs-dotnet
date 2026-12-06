using System.ComponentModel.DataAnnotations;

namespace VritraGcsWeb.Models;

public class TelemetryPacket
{
    public int Id { get; set; }

    [Required]
    [StringLength(64)]
    public string TeamId { get; set; } = "2026-INSPACe-CAN-7USAT-025";

    public DateTime ReceivedUtc { get; set; } = DateTime.UtcNow;

    [Range(0, 100000)]
    public double TimeS { get; set; }

    public int Pkt { get; set; }

    [Range(-500, 10000)]
    public double AltM { get; set; }

    [Range(1000, 130000)]
    public double PresPa { get; set; } = 101325.0;

    [Range(-60, 100)]
    public double TempC { get; set; } = 24.0;

    [Range(0, 20)]
    public double BusV { get; set; } = 12.2;

    public double Lat { get; set; }
    public double Lon { get; set; }
    public double GpsAltM { get; set; }
    public int Sats { get; set; }
    public double SpinRate { get; set; }

    [Range(0, 4)]
    public int FlightState { get; set; }

    public double HumPct { get; set; } = 50.0;
    public double Rssi { get; set; } = -70.0;
    public double Snr { get; set; } = 10.0;
    public double FreqMhz { get; set; } = 866.50;

    public double AirDensity { get; set; }
    public double PressureAltM { get; set; }
    public double DewPointC { get; set; }
    public double LinkMarginDb { get; set; }
    public double RangeFromPadM { get; set; }

    [StringLength(32)]
    public string AlarmStatus { get; set; } = "NOMINAL";

    public string FlightStateName => FlightState switch
    {
        0 => "BOOT",
        1 => "LAUNCH",
        2 => "EJECT",
        3 => "SEC_EJECT",
        4 => "TOUCHDOWN",
        _ => "UNKNOWN"
    };
}
