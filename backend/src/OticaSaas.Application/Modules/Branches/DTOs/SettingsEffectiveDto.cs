namespace OticaSaas.Application.Modules.Branches.DTOs;

public record SettingsEffectiveDto
{
    public List<BranchListItemDto> Branches { get; init; } = [];
}

public record BranchListItemDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Code { get; init; }
}
