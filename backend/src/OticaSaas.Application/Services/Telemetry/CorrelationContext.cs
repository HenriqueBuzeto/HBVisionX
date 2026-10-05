using System.Threading;

namespace OticaSaas.Application.Services.Telemetry;

public sealed class CorrelationContext : ICorrelationContext
{
    private static readonly AsyncLocal<string?> _correlationId = new();
    private static readonly AsyncLocal<string?> _traceId = new();
    private static readonly AsyncLocal<string?> _spanId = new();

    public string? CorrelationId
    {
        get => _correlationId.Value;
        set => _correlationId.Value = value;
    }

    public string? TraceId
    {
        get => _traceId.Value;
        set => _traceId.Value = value;
    }

    public string? SpanId
    {
        get => _spanId.Value;
        set => _spanId.Value = value;
    }
}
