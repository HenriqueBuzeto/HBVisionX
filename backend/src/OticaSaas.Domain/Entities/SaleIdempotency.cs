namespace OticaSaas.Domain.Entities;

public class SaleIdempotency : TenantEntity
{
    public Guid SaleId { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }

    public Sale? Sale { get; set; }
}
