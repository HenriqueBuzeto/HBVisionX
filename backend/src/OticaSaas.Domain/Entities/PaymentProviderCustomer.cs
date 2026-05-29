namespace OticaSaas.Domain.Entities;

public sealed class PaymentProviderCustomer : AuditableEntity
{
    public string Provider { get; set; } = "asaas";
    public string CustomerId { get; set; } = string.Empty;

    public DateTimeOffset SyncedAt { get; set; }
}
