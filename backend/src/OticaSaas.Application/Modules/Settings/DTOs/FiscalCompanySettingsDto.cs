namespace OticaSaas.Application.Modules.Settings.DTOs;

public record FiscalCompanySettingsDto
{
    public Guid Id { get; init; }
    public Guid BranchId { get; init; }
    public string Cnpj { get; init; } = string.Empty;
    public string RazaoSocial { get; init; } = string.Empty;
    public string? NomeFantasia { get; init; }
    public string? Ie { get; init; }
    public string? Im { get; init; }
    public string? Crt { get; init; }
    public string? RegimeTributario { get; init; }
    public string Uf { get; init; } = string.Empty;
    public string CidadeCodigoIbge { get; init; } = string.Empty;
    public string? CscToken { get; init; }
    public string? CscId { get; init; }
    public string AmbienteSefaz { get; init; } = string.Empty;
    public bool EmiteNfe { get; init; }
    public bool EmiteNfce { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
