namespace OticaSaas.Api.Contracts.CompanyProfile;

public sealed class CompanyProfileDto
{
    public Guid Id { get; init; }
    public Guid TenantId { get; init; }

    public string Cnpj { get; init; } = string.Empty;
    public string CnpjRoot { get; init; } = string.Empty;

    public string? RazaoSocial { get; init; }
    public string? NomeFantasia { get; init; }

    public string? InscricaoEstadual { get; init; }
    public string? InscricaoMunicipal { get; init; }

    public string? RegimeTributario { get; init; }
    public string? CnaePrincipal { get; init; }

    public string? EmailFiscal { get; init; }
    public string? EmailFinanceiro { get; init; }
    public string? Telefone { get; init; }
    public string? Whatsapp { get; init; }
}

public sealed class CompanyAddressDto
{
    public Guid Id { get; init; }
    public Guid CompanyProfileId { get; init; }

    public string? Cep { get; init; }
    public string? Rua { get; init; }
    public string? Numero { get; init; }
    public string? Complemento { get; init; }
    public string? Bairro { get; init; }
    public string? Cidade { get; init; }
    public string? Estado { get; init; }
    public string? Pais { get; init; }
}

public sealed class CompanyLegalResponsibleDto
{
    public Guid Id { get; init; }
    public Guid CompanyProfileId { get; init; }

    public string? Nome { get; init; }
    public string? Cpf { get; init; }
    public string? Email { get; init; }
    public string? Telefone { get; init; }
    public string? Cargo { get; init; }
}

public sealed class CompanyProfileGetResponse
{
    public string Status { get; init; } = "ok";
    public CompanyProfileDto? CompanyProfile { get; init; }
    public CompanyAddressDto? Address { get; init; }
    public CompanyLegalResponsibleDto? LegalResponsible { get; init; }
}

public sealed class CompanyProfileUpsertRequest
{
    public CompanyProfileUpsertData CompanyProfile { get; init; } = new();
    public CompanyAddressUpsertData? Address { get; init; }
    public CompanyLegalResponsibleUpsertData? LegalResponsible { get; init; }
}

public sealed class CompanyProfileUpsertData
{
    public string Cnpj { get; init; } = string.Empty;
    public string? RazaoSocial { get; init; }
    public string? NomeFantasia { get; init; }
    public string? InscricaoEstadual { get; init; }
    public string? InscricaoMunicipal { get; init; }
    public string? RegimeTributario { get; init; }
    public string? CnaePrincipal { get; init; }
    public string? EmailFiscal { get; init; }
    public string? EmailFinanceiro { get; init; }
    public string? Telefone { get; init; }
    public string? Whatsapp { get; init; }
}

public sealed class CompanyAddressUpsertData
{
    public string? Cep { get; init; }
    public string? Rua { get; init; }
    public string? Numero { get; init; }
    public string? Complemento { get; init; }
    public string? Bairro { get; init; }
    public string? Cidade { get; init; }
    public string? Estado { get; init; }
    public string? Pais { get; init; }
}

public sealed class CompanyLegalResponsibleUpsertData
{
    public string? Nome { get; init; }
    public string? Cpf { get; init; }
    public string? Email { get; init; }
    public string? Telefone { get; init; }
    public string? Cargo { get; init; }
}
