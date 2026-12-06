using VritraGcsWeb.Models;

namespace VritraGcsWeb.Services;

public class FlightSimulatorService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private int _pkt = 0;
    private double _simTime = 0.0;

    public bool IsRunning { get; set; } = true;
    public bool ForceLowVoltage { get; set; } = false;

    public FlightSimulatorService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public void Reset()
    {
        _pkt = 0;
        _simTime = 0.0;
        ForceLowVoltage = false;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            if (IsRunning)
            {
                _pkt++;
                _simTime += 1.0;
                double t = _simTime;

                int state;
                double alt;
                if (t < 6) { state = 0; alt = 0.0; }
                else if (t < 30) { state = 1; double x = (t - 6) / 24.0; alt = 700.0 * Math.Pow(x, 1.5); }
                else if (t < 38) { state = 1; double x = (t - 30) / 8.0; alt = 700.0 + 60.0 * Math.Sin(Math.PI * x / 2.0); }
                else if (t < 50) { state = 2; alt = Math.Max(0.0, 760.0 - 14.0 * (t - 38)); }
                else if (t < 110) { state = 3; alt = Math.Max(0.0, 592.0 - 9.8 * (t - 50)); }
                else { state = 4; alt = 0.0; if (t > 125) _simTime = 0.0; }

                double pres = 101325.0 * Math.Pow(1.0 - 2.25577e-5 * alt, 5.25588);
                double temp = 24.5 - 0.0065 * alt + Math.Sin(t * 0.5) * 0.2;
                double busV = ForceLowVoltage ? 9.25 : Math.Max(9.8, 12.35 - (t * 0.015));

                var packet = new TelemetryPacket
                {
                    TeamId = "2026-INSPACe-CAN-7USAT-025",
                    TimeS = Math.Round(t, 1),
                    Pkt = _pkt,
                    AltM = Math.Round(alt, 2),
                    PresPa = Math.Round(pres, 1),
                    TempC = Math.Round(temp, 2),
                    BusV = Math.Round(busV, 2),
                    Lat = Math.Round(26.7400 + t * 0.000018, 7),
                    Lon = Math.Round(83.8900 + t * 0.000025, 7),
                    GpsAltM = Math.Round(alt + 4.2, 2),
                    Sats = 12,
                    SpinRate = state >= 2 && state < 4 ? Math.Round(85.0 + Math.Sin(t) * 10.0, 1) : 0.5,
                    FlightState = state,
                    HumPct = 51.0,
                    Rssi = Math.Round(-65.0 - alt * 0.025, 1),
                    Snr = Math.Round(10.5 - alt * 0.004, 1),
                    FreqMhz = 866.50
                };

                using var scope = _scopeFactory.CreateScope();
                var ingestion = scope.ServiceProvider.GetRequiredService<TelemetryIngestionService>();
                await ingestion.ProcessAndStoreAsync(packet);
            }

            await Task.Delay(1000, stoppingToken);
        }
    }
}
