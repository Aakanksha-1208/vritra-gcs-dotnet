using VritraGcsWeb.Models;

namespace VritraGcsWeb.Interfaces;

public interface IRepository<T> where T : class
{
    Task<List<T>> GetAllAsync();
    Task<T?> GetByIdAsync(int id);
    Task AddAsync(T entity);
    Task UpdateAsync(T entity);
    Task DeleteAsync(int id);
}

public interface IPhysicsEngine
{
    void ApplyDerivedPhysics(TelemetryPacket packet);
}

public interface ILimitsEvaluator
{
    event Action<string, string, double, string>? OnAlarmTriggered;
    string EvaluatePacket(TelemetryPacket packet);
}

public interface IRadioCalculator
{
    RadioToolboxViewModel Compute(RadioToolboxViewModel input);
}

public interface ITelemetryCsvExporter
{
    Task AppendPacketAsync(TelemetryPacket packet);
    string GetCsvFilePath();
}
