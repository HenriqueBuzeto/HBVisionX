namespace OticaSaas.Domain.Entities;

public class Laboratory : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Contact { get; set; }
    public string? Address { get; set; }
    public string[]? Tags { get; set; }
    public string? Notes { get; set; }
}
