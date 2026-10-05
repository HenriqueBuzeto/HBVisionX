using System;

namespace OticaSaas.Application.DataMigrations.Product.Canonical;

public sealed class CanonicalInventoryMovement
{
    public string SourcePrimaryKey { get; init; } = string.Empty;
    public string BranchSourcePrimaryKey { get; init; } = string.Empty;
    public DateTime MovementDate { get; init; }
    public decimal QuantityBefore { get; init; }
    public decimal QuantityNew { get; init; }
    public string? Reason { get; init; }
    public string? DocumentNumber { get; init; }
    public string MovementType { get; init; } = "E"; // E (Entrada), S (Saída)
    public string? Justification { get; init; }
}
