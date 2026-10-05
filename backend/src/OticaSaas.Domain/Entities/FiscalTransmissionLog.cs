using System;

namespace OticaSaas.Domain.Entities;

public sealed class FiscalTransmissionLog : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid FiscalDocumentId { get; set; }

    public int AttemptNumber { get; set; }
    public string StatusBefore { get; set; } = string.Empty;
    public string StatusAfter { get; set; } = string.Empty;

    public string? RequestPayload { get; set; }
    public string? ResponsePayload { get; set; }
    public string? ErrorMessage { get; set; }
    public int DurationMs { get; set; }
    public string ProviderName { get; set; } = "MockFiscalProvider";
    public Guid? CorrelationId { get; set; }

    public FiscalDocument? FiscalDocument { get; set; }
}
