using VritraGcsWeb.Interfaces;
using VritraGcsWeb.Models;

namespace VritraGcsWeb.Services;

public class PhysicsEngine : IPhysicsEngine
{
    private const double SeaLevelPPa = 101325.0;
    private const double SeaLevelTK = 288.15;
    private const double TropoLapseKM = 0.0065;
    private const double RAir = 287.05;
    private const double GEarth = 9.80665;
    private const double LoraSensDbm = -129.5;
    private const double PadLat = 26.7400;
    private const double PadLon = 83.8900;

    public void ApplyDerivedPhysics(TelemetryPacket packet)
    {
        double tempK = packet.TempC + 273.15;
        packet.AirDensity = tempK > 1.0 ? Math.Round(packet.PresPa / (RAir * tempK), 4) : 0.0;

        if (packet.PresPa > 0)
        {
            double exponent = (RAir * TropoLapseKM) / GEarth;
            packet.PressureAltM = Math.Round(
                (SeaLevelTK / TropoLapseKM) * (1.0 - Math.Pow(packet.PresPa / SeaLevelPPa, exponent)), 2);
        }

        if (packet.HumPct > 0)
        {
            const double a = 17.62;
            const double b = 243.12;
            double gamma = Math.Log(Math.Max(packet.HumPct, 1e-3) / 100.0) + (a * packet.TempC) / (b + packet.TempC);
            packet.DewPointC = Math.Round((b * gamma) / (a - gamma), 2);
        }

        packet.LinkMarginDb = packet.Rssi < 0 ? Math.Round(packet.Rssi - LoraSensDbm, 2) : 0.0;
        packet.RangeFromPadM = (packet.Lat != 0 || packet.Lon != 0)
            ? Math.Round(HaversineDistanceM(PadLat, PadLon, packet.Lat, packet.Lon), 1)
            : 0.0;
    }

    private static double HaversineDistanceM(double lat1, double lon1, double lat2, double lon2)
    {
        const double r = 6371000.0;
        double p1 = lat1 * Math.PI / 180.0;
        double p2 = lat2 * Math.PI / 180.0;
        double dp = (lat2 - lat1) * Math.PI / 180.0;
        double dl = (lon2 - lon1) * Math.PI / 180.0;
        double a = Math.Pow(Math.Sin(dp / 2.0), 2)
                 + Math.Cos(p1) * Math.Cos(p2) * Math.Pow(Math.Sin(dl / 2.0), 2);
        return 2.0 * r * Math.Asin(Math.Min(1.0, Math.Sqrt(a)));
    }
}
