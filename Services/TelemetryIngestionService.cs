using VritraGcsWeb.Data;
using VritraGcsWeb.Interfaces;
using VritraGcsWeb.Models;

namespace VritraGcsWeb.Services;

public class TelemetryIngestionService
{
    private readonly VritraDbContext _db;
    private readonly IPhysicsEngine _physics;
    private readonly ILimitsEvaluator _limits;
    private readonly ITelemetryCsvExporter _csv;

    public TelemetryIngestionService(
        VritraDbContext db,
        IPhysicsEngine physics,
        ILimitsEvaluator limits,
        ITelemetryCsvExporter csv)
    {
        _db = db;
        _physics = physics;
        _limits = limits;
        _csv = csv;
    }

    public async Task<TelemetryPacket> ProcessAndStoreAsync(TelemetryPacket packet)
    {
        var raisedAlarms = new List<AlarmEvent>();

        void HandleAlarm(string paramName, string severity, double val, string msg)
        {
            raisedAlarms.Add(new AlarmEvent
            {
                OccurredUtc = DateTime.UtcNow,
                ParameterName = paramName,
                Severity = severity,
                MeasuredValue = val,
                Message = msg
            });
        }

        _limits.OnAlarmTriggered += HandleAlarm;
        try
        {
            _physics.ApplyDerivedPhysics(packet);
            _limits.EvaluatePacket(packet);

            await _db.TelemetryPackets.AddAsync(packet);
            if (raisedAlarms.Count > 0)
            {
                await _db.AlarmEvents.AddRangeAsync(raisedAlarms);
            }
            await _db.SaveChangesAsync();
            await _csv.AppendPacketAsync(packet);
        }
        finally
        {
            _limits.OnAlarmTriggered -= HandleAlarm;
        }

        return packet;
    }
}
