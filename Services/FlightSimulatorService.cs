using VritraGcsWeb.Models;

namespace VritraGcsWeb.Services;

public class FlightSimulatorService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<FlightSimulatorService> _logger;
    private int _pkt = 0;
    private double _simTime = 0.0;

    public bool IsRunning { get; set; } = true;
    public bool ManualMode { get; set; } = false;
    public double SpeedMultiplier { get; set; } = 1.0;
    public bool ForceLowVoltage { get; set; } = false;
    public bool SensorDropout { get; set; } = false;

    public double RollDeg { get; set; } = 0.0;
    public double PitchDeg { get; set; } = 0.0;
    public double YawDeg { get; set; } = 0.0;
    public double SpinDps { get; set; } = 0.0;
    public double ManualAltM { get; set; } = 0.0;
    public double ManualBusV { get; set; } = 12.2;
    public int ManualState { get; set; } = 0;

    public FlightSimulatorService(IServiceScopeFactory scopeFactory, ILogger<FlightSimulatorService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public void Reset()
    {
        _pkt = 0;
        _simTime = 0.0;
        ManualMode = false;
        IsRunning = true;
        SpeedMultiplier = 1.0;
        ForceLowVoltage = false;
        SensorDropout = false;
        RollDeg = 0.0;
        PitchDeg = 0.0;
        YawDeg = 0.0;
        SpinDps = 0.0;
        ManualAltM = 0.0;
        ManualBusV = 12.2;
        ManualState = 0;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (IsRunning)
                {
                    _pkt++;
                    _simTime += 1.0 * SpeedMultiplier;
                    double t = _simTime;

                    int state;
                    double alt;

                    if (ManualMode)
                    {
                        state = ManualState;
                        alt = ManualAltM;
                    }
                    else
                    {
                        if (t < 6) { state = 0; alt = 0.0; }
                        else if (t < 30) { state = 1; double x = (t - 6) / 24.0; alt = 700.0 * Math.Pow(x, 1.5); }
                        else if (t < 38) { state = 1; double x = (t - 30) / 8.0; alt = 700.0 + 60.0 * Math.Sin(Math.PI * x / 2.0); }
                        else if (t < 50) { state = 2; alt = Math.Max(0.0, 760.0 - 14.0 * (t - 38)); }
                        else if (t < 110) { state = 3; alt = Math.Max(0.0, 592.0 - 9.8 * (t - 50)); }
                        else { state = 4; alt = 0.0; if (t > 125) _simTime = 0.0; }

                        RollDeg = state == 0 ? 0.0 : Math.Round(Math.Sin(t * 0.45) * (state >= 2 ? 24.0 : 6.0), 1);
                        PitchDeg = state == 0 ? 0.0 : Math.Round(Math.Cos(t * 0.35) * (state >= 2 ? 18.0 : 8.0), 1);
                        SpinDps = state >= 2 && state < 4 ? Math.Round(85.0 + Math.Sin(t) * 12.0, 1) : (state == 1 ? 15.0 : 0.0);
                        YawDeg = Math.Round((YawDeg + (SpinDps > 5 ? SpinDps * 0.25 : 4.0)) % 360.0, 1);
                    }

                    double pres = 101325.0 * Math.Pow(1.0 - 2.25577e-5 * alt, 5.25588);
                    double temp = 24.5 - 0.0065 * alt + Math.Sin(t * 0.5) * 0.2;
                    double busV = ForceLowVoltage ? 9.25 : (ManualMode ? ManualBusV : Math.Max(9.8, 12.35 - (t * 0.015)));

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
                        Sats = SensorDropout ? 0 : 12,
                        SpinRate = SpinDps,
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
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Simulator tick failed");
            }

            int delayMs = Math.Max(200, (int)(1000.0 / Math.Max(0.5, SpeedMultiplier)));
            await Task.Delay(delayMs, stoppingToken);
        }
    }
}
