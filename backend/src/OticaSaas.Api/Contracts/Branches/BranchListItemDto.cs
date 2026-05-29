namespace OticaSaas.Api.Contracts.Branches;

public sealed class BranchListItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
}
