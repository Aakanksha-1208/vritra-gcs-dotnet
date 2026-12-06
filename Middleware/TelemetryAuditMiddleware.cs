using System.Diagnostics;

namespace VritraGcsWeb.Middleware;

public class TelemetryAuditMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TelemetryAuditMiddleware> _logger;

    public TelemetryAuditMiddleware(RequestDelegate next, ILogger<TelemetryAuditMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var sw = Stopwatch.StartNew();
        await _next(context);
        sw.Stop();

        _logger.LogInformation(
            "[VRITRA AUDIT] {Method} {Path} -> {StatusCode} ({ElapsedMs} ms)",
            context.Request.Method,
            context.Request.Path,
            context.Response.StatusCode,
            sw.ElapsedMilliseconds);
    }
}
