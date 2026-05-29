namespace OticaSaas.Domain.Entities;

public sealed class FiscalProviderLog : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid FiscalDocumentId { get; set; }

    public string Provider { get; set; } = "focus";
    public string Environment { get; set; } = "homologation";
    public string Operation { get; set; } = string.Empty;

    public string? RequestJson { get; set; }
    public string? ResponseJson { get; set; }
    public int? HttpStatus { get; set; }
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
}
