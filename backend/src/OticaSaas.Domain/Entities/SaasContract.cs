using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

/// <summary>
/// Contrato SaaS formal entre a plataforma HB Vision X e o CNPJ Contratante.
/// </summary>
public sealed class SaasContract : AuditableEntity
{
    public string ContractNumber { get; set; } = string.Empty;

    public Guid LegalEntityId { get; set; }
    public Guid? CustomerGroupId { get; set; }

    /// <summary>
    /// draft, pending_acceptance, active, suspended, terminated, expired
    /// </summary>
    public string Status { get; set; } = "draft";

    public int Version { get; set; } = 1;

    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public int BillingDay { get; set; } = 10;

    /// <summary>
    /// Condições comerciais e termos
    /// </summary>
    public string TermsContent { get; set; } = string.Empty;
    public string? TermsHashSha256 { get; set; }

    // Aceite digital do cliente
    public DateTimeOffset? AcceptedAt { get; set; }
    public string? AcceptedByIp { get; set; }
    public string? AcceptedByName { get; set; }
    public string? AcceptedByCpf { get; set; }

    // Aceite/Aprovação Operacional Interna da equipe HBVision X
    /// <summary>
    /// pending, approved, rejected
    /// </summary>
    public string ApprovalStatus { get; set; } = "pending";
    public DateTimeOffset? ReviewedAt { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public string? ReviewedByName { get; set; }
    public string? ReviewedByRole { get; set; }
    public string? ReviewNotes { get; set; }

    // Concorrência Otimista
    public long ConcurrencyToken { get; set; } = 1;

    // Relações
    public PlatformLegalEntity LegalEntity { get; set; } = null!;
    public PlatformCustomerGroup? CustomerGroup { get; set; }
    public ICollection<BranchSubscription> Subscriptions { get; set; } = [];
}
