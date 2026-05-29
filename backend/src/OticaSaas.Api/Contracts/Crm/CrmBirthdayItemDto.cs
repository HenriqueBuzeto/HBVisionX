namespace OticaSaas.Api.Contracts.Crm;

public sealed class CrmBirthdayItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public DateOnly? BirthDate { get; set; }
    public string? Phone { get; set; }
}
