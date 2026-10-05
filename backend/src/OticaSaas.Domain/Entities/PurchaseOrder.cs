using System;
using System.Collections.Generic;
using System.Linq;

namespace OticaSaas.Domain.Entities;

public class PurchaseOrder : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid SupplierId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public long Version { get; set; } = 1;
    public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Draft;
    public string OrderType { get; set; } = "STOCK_PRODUCT";
    public string Priority { get; set; } = "NORMAL";
    public DateTimeOffset IssuedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateOnly? EstimatedDeliveryDate { get; set; }
    public Guid BuyerId { get; set; }
    public Guid? CostCenterId { get; set; }
    public string? PaymentCondition { get; set; }
    public string? ExternalReference { get; set; }
    
    // Financial properties
    public decimal SubtotalAmount { get; set; }
    public decimal ItemsDiscountAmount { get; set; }
    public decimal GeneralDiscountAmount { get; set; }
    public decimal FreightAmount { get; set; }
    public decimal InsuranceAmount { get; set; }
    public decimal OtherExpensesAmount { get; set; }
    public decimal EstimatedTaxesAmount { get; set; }
    public decimal TotalAmount { get; set; }

    public string? InternalNotes { get; set; }
    public string? SupplierNotes { get; set; }
    public string? RejectionReason { get; set; }
    public string? CancellationReason { get; set; }
    public string? CorrectionNotes { get; set; }
    public string? OrderSnapshotHash { get; set; }
    public Guid? ApprovalCycleId { get; set; }
    public PurchaseOrderStatus? PreReceivingStatus { get; set; }

    public Supplier? Supplier { get; set; }
    public ICollection<PurchaseOrderItem> Items { get; set; } = new List<PurchaseOrderItem>();

    public void RecalculateTotals()
    {
        ItemsDiscountAmount = Items.Sum(i => i.DiscountAmount);
        SubtotalAmount = Items.Sum(i => (i.QuantityOrdered * i.UnitCost) - i.DiscountAmount + i.AdditionalAmount);
        
        // Arredondamento bancário (ToEven)
        SubtotalAmount = Math.Round(SubtotalAmount, 2, MidpointRounding.ToEven);
        TotalAmount = Math.Round(SubtotalAmount - GeneralDiscountAmount + FreightAmount + InsuranceAmount + OtherExpensesAmount, 2, MidpointRounding.ToEven);
    }

    public void SubmitForApproval(Guid userId)
    {
        if (Status != PurchaseOrderStatus.Draft && Status != PurchaseOrderStatus.ReturnedForCorrection)
            throw new InvalidOperationException("Pedido só pode ser submetido se estiver em rascunho ou devolvido para correção.");
        if (!Items.Any())
            throw new InvalidOperationException("Não é possível submeter um pedido sem itens.");

        Status = PurchaseOrderStatus.PendingApproval;
        ApprovalCycleId = Guid.NewGuid();
        OrderSnapshotHash = null; // Limpa para ser gerado pelo ApprovalService
        UpdatedAt = DateTimeOffset.UtcNow;
        UpdatedBy = userId;
    }

    public void Approve(Guid userId, string? hash)
    {
        // Obs: O status final do pedido será controlado pelo IPurchaseApprovalPolicyService
        // para suportar múltiplas alçadas. Esta função apenas prepara/grava as alterações locais.
        if (Status != PurchaseOrderStatus.PendingApproval)
            throw new InvalidOperationException("Pedido não está aguardando aprovação.");

        OrderSnapshotHash = hash;
        UpdatedAt = DateTimeOffset.UtcNow;
        UpdatedBy = userId;
    }

    public void Reject(Guid userId, string reason)
    {
        if (Status != PurchaseOrderStatus.PendingApproval)
            throw new InvalidOperationException("Pedido não está aguardando aprovação.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("O motivo da rejeição é obrigatório.", nameof(reason));

        Status = PurchaseOrderStatus.Rejected;
        RejectionReason = reason;
        UpdatedAt = DateTimeOffset.UtcNow;
        UpdatedBy = userId;
    }

    public void ReturnForCorrection(Guid userId, string notes)
    {
        if (Status != PurchaseOrderStatus.PendingApproval)
            throw new InvalidOperationException("Pedido não está aguardando aprovação.");
        if (string.IsNullOrWhiteSpace(notes))
            throw new ArgumentException("As anotações de correção são obrigatórias.", nameof(notes));

        Status = PurchaseOrderStatus.ReturnedForCorrection;
        CorrectionNotes = notes;
        ApprovalCycleId = null; // Invalida o ciclo atual
        OrderSnapshotHash = null;
        UpdatedAt = DateTimeOffset.UtcNow;
        UpdatedBy = userId;
    }

    public void Cancel(Guid userId, string reason)
    {
        if (Status == PurchaseOrderStatus.Canceled || Status == PurchaseOrderStatus.Completed)
            throw new InvalidOperationException("Não é possível cancelar um pedido concluído ou já cancelado.");
        if (Items.Any(i => i.QuantityReceived > 0))
            throw new InvalidOperationException("Não é possível cancelar um pedido que já possui itens recebidos.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("O motivo de cancelamento é obrigatório.", nameof(reason));

        Status = PurchaseOrderStatus.Canceled;
        CancellationReason = reason;
        UpdatedAt = DateTimeOffset.UtcNow;
        UpdatedBy = userId;
    }

    public void SendToSupplier(Guid userId)
    {
        if (Status != PurchaseOrderStatus.Approved)
            throw new InvalidOperationException("Pedido precisa estar aprovado para ser enviado ao fornecedor.");

        Status = PurchaseOrderStatus.SentToSupplier;
        UpdatedAt = DateTimeOffset.UtcNow;
        UpdatedBy = userId;
    }

    public void ConfirmSupplier(Guid userId, DateOnly confirmedDate, string? contact, string? extRef, string? notes)
    {
        if (Status != PurchaseOrderStatus.SentToSupplier)
            throw new InvalidOperationException("Pedido precisa ter sido enviado ao fornecedor para confirmar.");

        Status = PurchaseOrderStatus.SupplierConfirmed;
        EstimatedDeliveryDate = confirmedDate;
        ExternalReference = extRef ?? ExternalReference;
        SupplierNotes = notes ?? SupplierNotes;
        UpdatedAt = DateTimeOffset.UtcNow;
        UpdatedBy = userId;
    }
}
