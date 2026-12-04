using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

/// <summary>
/// Entidade legal de uma empresa no SaaS, identificada pelo seu CNPJ (numérico ou alfanumérico).
/// </summary>
public sealed class PlatformLegalEntity : AuditableEntity
{
    public Guid? CustomerGroupId { get; set; }

    /// <summary>
    /// CNPJ alfanumérico ou numérico com 14 caracteres normalizados em maiúsculo sem pontuação.
    /// </summary>
    public string Cnpj { get; set; } = string.Empty;

    public string RazaoSocial { get; set; } = string.Empty;
    public string? NomeFantasia { get; set; }

    /// <summary>
    /// matriz, filial
    /// </summary>
    public string EstablishmentType { get; set; } = "matriz";

    public string? InscricaoEstadual { get; set; }
    public string? InscricaoMunicipal { get; set; }

    public string? EmailFiscal { get; set; }
    public string? EmailFinanceiro { get; set; }
    public string? Telefone { get; set; }

    public string? Logradouro { get; set; }
    public string? Numero { get; set; }
    public string? Complemento { get; set; }
    public string? Bairro { get; set; }
    public string? Cidade { get; set; }
    public string? Estado { get; set; }
    public string? Cep { get; set; }

    public bool IsActive { get; set; } = true;

    // Relações
    public PlatformCustomerGroup? CustomerGroup { get; set; }
    public ICollection<BranchSubscription> Subscriptions { get; set; } = [];
    public ICollection<SaasContract> ContractsAsContractor { get; set; } = [];
}
