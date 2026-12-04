using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

/// <summary>
/// Módulo Consignação Mercantil (Fase 2)
/// Controla mercadorias de terceiros mantidas na ótica (Inbound) e mercadorias próprias enviadas a parceiros (Outbound).
/// </summary>
public class ConsignmentAgreement : AuditableEntity
{
    public string AgreementNumber { get; set; } = string.Empty;

    /// <summary>
    /// Modalidade: INBOUND_CONSIGNMENT ou OUTBOUND_CONSIGNMENT
    /// </summary>
    public string Modality { get; set; } = "INBOUND_CONSIGNMENT";

    public Guid BranchId { get; set; }
    public Guid WarehouseId { get; set; }

    /// <summary>
    /// Fornecedor consignante (se Inbound)
    /// </summary>
    public Guid? SupplierId { get; set; }

    /// <summary>
    /// Parceiro/Empresa consignatária (se Outbound)
    /// </summary>
    public Guid? PartnerBranchId { get; set; }

    public DateTimeOffset StartDate { get; set; }
    public DateTimeOffset? EndDate { get; set; }

    public string Status { get; set; } = "DRAFT";
    public string FiscalStatus { get; set; } = "NOT_REQUIRED";
    public Guid? FiscalDocumentId { get; set; }
    public string? FiscalDocumentKey { get; set; }

    public decimal CommissionPercentage { get; set; }
    public string? SettlementTerms { get; set; }
    public string? Notes { get; set; }

    public long Version { get; set; } = 1;

    public Branch Branch { get; set; } = null!;
    public Warehouse Warehouse { get; set; } = null!;
    public Supplier? Supplier { get; set; }
    public Branch? PartnerBranch { get; set; }
    public FiscalDocument? FiscalDocument { get; set; }

    public ICollection<ConsignmentAgreementItem> Items { get; set; } = new List<ConsignmentAgreementItem>();
    public ICollection<ConsignmentEvent> Events { get; set; } = new List<ConsignmentEvent>();
}
