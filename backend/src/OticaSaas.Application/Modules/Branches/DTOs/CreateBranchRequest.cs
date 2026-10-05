namespace OticaSaas.Application.Modules.Branches.DTOs;

public record CreateBranchRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Code { get; init; }
    public string? Cnpj { get; init; }
    public string? Address { get; init; }
}
