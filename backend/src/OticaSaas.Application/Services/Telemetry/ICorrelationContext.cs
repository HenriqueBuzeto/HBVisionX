namespace OticaSaas.Application.Services.Telemetry;

public interface ICorrelationContext
{
    string? CorrelationId { get; set; }
    string? TraceId { get; set; }
    string? SpanId { get; set; }
}
