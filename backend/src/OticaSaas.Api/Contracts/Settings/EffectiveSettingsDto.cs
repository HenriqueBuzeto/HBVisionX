namespace OticaSaas.Api.Contracts.Settings;

public sealed class EffectiveSettingsDto
{
    public string TenantId { get; set; } = string.Empty;
    public string BranchId { get; set; } = string.Empty;

    public CompanySettingsDto Company { get; set; } = new();
    public BranchSettingsDto Branch { get; set; } = new();
    public EffectiveFiscalSettingsDto Fiscal { get; set; } = new();
}

public sealed class CompanySettingsDto
{
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public sealed class BranchSettingsDto
{
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Address { get; set; }
    public string? Status { get; set; }
}

public sealed class EffectiveFiscalSettingsDto
{
    public string Environment { get; set; } = "homologation";

    public bool NfceEnabled { get; set; }
    public bool FocusEnabled { get; set; }

    public string? EmitenteCnpj { get; set; }
    public string? EmitenteIe { get; set; }
    public string? EmitenteCrt { get; set; }

    public bool CscConfigured { get; set; }

    public bool SeriesConfigured { get; set; }
    public int? Series { get; set; }
    public int? NextNumber { get; set; }

    public bool ReadyForNfce { get; set; }
    public List<string> Missing { get; set; } = [];
}
