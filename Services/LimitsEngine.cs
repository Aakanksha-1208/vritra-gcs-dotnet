using VritraGcsWeb.Interfaces;
using VritraGcsWeb.Models;

namespace VritraGcsWeb.Services;

public class LimitsEngine : ILimitsEvaluator
{
    public event Action<string, string, double, string>? OnAlarmTriggered;

    public string EvaluatePacket(TelemetryPacket packet)
    {
        var verdicts = new List<string>
        {
            Check("BUS_V", packet.BusV, redLow: 9.6, yelLow: 10.5, yelHigh: 12.6, redHigh: 12.9),
            Check("ALT_M", packet.AltM, redLow: null, yelLow: null, yelHigh: 1200.0, redHigh: 1500.0),
            Check("TEMP_C", packet.TempC, redLow: -20.0, yelLow: -10.0, yelHigh: 60.0, redHigh: 75.0),
            Check("RSSI", packet.Rssi, redLow: -125.0, yelLow: -110.0, yelHigh: null, redHigh: null),
            Check("SATS", packet.Sats, redLow: 3.0, yelLow: 5.0, yelHigh: null, redHigh: null)
        };

        if (verdicts.Any(v => v.StartsWith("RED")))
        {
            packet.AlarmStatus = "ALARM";
        }
        else if (verdicts.Any(v => v.StartsWith("YELLOW")))
        {
            packet.AlarmStatus = "CAUTION";
        }
        else
        {
            packet.AlarmStatus = "NOMINAL";
        }

        return packet.AlarmStatus;
    }

    private string Check(string name, double value, double? redLow, double? yelLow, double? yelHigh, double? redHigh)
    {
        if (redLow.HasValue && value < redLow.Value)
        {
            OnAlarmTriggered?.Invoke(name, "RED_LOW", value, $"{name} dropped below {redLow.Value}");
            return "RED_LOW";
        }
        if (redHigh.HasValue && value > redHigh.Value)
        {
            OnAlarmTriggered?.Invoke(name, "RED_HIGH", value, $"{name} exceeded {redHigh.Value}");
            return "RED_HIGH";
        }
        if (yelLow.HasValue && value < yelLow.Value)
        {
            OnAlarmTriggered?.Invoke(name, "YELLOW_LOW", value, $"{name} below caution threshold {yelLow.Value}");
            return "YELLOW_LOW";
        }
        if (yelHigh.HasValue && value > yelHigh.Value)
        {
            OnAlarmTriggered?.Invoke(name, "YELLOW_HIGH", value, $"{name} above caution threshold {yelHigh.Value}");
            return "YELLOW_HIGH";
        }
        return "NOMINAL";
    }
}
