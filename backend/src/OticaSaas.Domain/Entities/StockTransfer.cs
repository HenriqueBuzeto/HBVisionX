using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

public class StockTransfer : AuditableEntity
{
    public string TransferNumber { get; set; } = string.Empty;
    
    public Guid OriginBranchId { get; set; }
    public Guid OriginWarehouseId { get; set; }
    
    public Guid DestinationBranchId { get; set; }
    public Guid DestinationWarehouseId { get; set; }
    
    /// <summary>
    /// Classificação Jurídica Resolvida pelo Motor de Domínio:
    /// INTERNAL_WAREHOUSE_MOVE, SAME_OWNER_BRANCH_TRANSFER, INTERCOMPANY_SALE_REQUIRED, THIRD_PARTY_OPERATION_REQUIRED, UNCLASSIFIED_BLOCKED
    /// </summary>
    public string LegalClassification { get; set; } = "UNCLASSIFIED_BLOCKED";

    /// <summary>
    /// Status Logístico Operacional:
    /// DRAFT, REQUESTED, APPROVED, PICKING, READY_TO_DISPATCH, DISPATCHED, IN_TRANSIT, PARTIALLY_RECEIVED, RECEIVING, COMPLETED, REJECTED, CANCELLED, RECEIPT_DISCREPANCY, EXCEPTION
    /// </summary>
    public string Status { get; set; } = "DRAFT";

    /// <summary>
    /// Status Fiscal Independente:
    /// NOT_REQUIRED, AWAITING_CLASSIFICATION, AWAITING_ISSUE, AWAITING_AUTHORIZATION, AUTHORIZED, REJECTED, CANCELLED, PENDING_ADJUSTMENT
    /// </summary>
    public string FiscalStatus { get; set; } = "NOT_REQUIRED";

    /// <summary>
    /// Documento Fiscal Vinculado (NF-e de Transferência ou Venda Intercompany)
    /// </summary>
    public Guid? FiscalDocumentId { get; set; }
    public string? FiscalDocumentKey { get; set; }

    /// <summary>
    /// Natureza da Operação Fiscal / Regime (Ex: Transferência de mercadoria adquirida de terceiros, LC 204/2023, Convênio ICMS 109/2024)
    /// </summary>
    public string? FiscalOperationNature { get; set; }
    public string? FiscalNotes { get; set; }

    public Guid? RequestedBy { get; set; }
    public DateTimeOffset? RequestedAt { get; set; }
    
    public Guid? ApprovedBy { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    
    public Guid? DispatchedBy { get; set; }
    public DateTimeOffset? DispatchedAt { get; set; }
    
    public Guid? ReceivedBy { get; set; }
    public DateTimeOffset? ReceivedAt { get; set; }
    
    public string? Reason { get; set; }
    public string? Notes { get; set; }

    public long Version { get; set; } = 1;

    public Branch OriginBranch { get; set; } = null!;
    public Warehouse OriginWarehouse { get; set; } = null!;
    public Branch DestinationBranch { get; set; } = null!;
    public Warehouse DestinationWarehouse { get; set; } = null!;
    public FiscalDocument? FiscalDocument { get; set; }

    public ICollection<StockTransferItem> Items { get; set; } = new List<StockTransferItem>();
    public ICollection<StockTransferDiscrepancy> Discrepancies { get; set; } = new List<StockTransferDiscrepancy>();
}
