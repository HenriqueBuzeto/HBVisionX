using System;
using System.Text.Json;

namespace OticaSaas.Application.Services.Telemetry;

public sealed class StructuredLogger
{
    private readonly ICorrelationContext _correlationContext;

    public StructuredLogger(ICorrelationContext correlationContext)
    {
        _correlationContext = correlationContext;
    }

    public string Log(string level, Guid? tenantId, Guid? userId, string requestPath, long elapsedMs, string message, Exception? ex = null)
    {
        var logPayload = new
        {
            Timestamp = DateTimeOffset.UtcNow.ToString("o"),
            Level = level,
            CorrelationId = _correlationContext.CorrelationId ?? string.Empty,
            TraceId = _correlationContext.TraceId ?? string.Empty,
            TenantId = tenantId?.ToString() ?? string.Empty,
            UserId = userId?.ToString() ?? string.Empty,
            RequestPath = requestPath,
            ElapsedMs = elapsedMs.ToString(),
            Message = message,
            Exception = ex?.ToString() ?? string.Empty
        };

        var json = JsonSerializer.Serialize(logPayload);
        Console.WriteLine(json);
        return json;
    }
}
