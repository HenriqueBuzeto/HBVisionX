namespace OticaSaas.Domain.Entities;

public class DiscountApprovalLog
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? SaleId { get; set; }
    public Guid? DiscountTableRuleId { get; set; }
    public Guid? DiscountTableId { get; set; }
    public Guid? ApprovedByUserId { get; set; }
    public string? ApprovalReason { get; set; }
    public bool Approved { get; set; }
    public DateTimeOffset ApprovedAt { get; set; }
    public string? RejectionReason { get; set; }
    public decimal? DiscountAmount { get; set; }
    public string? DiscountType { get; set; }
    public Guid? RequestedByUserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    // Navigation properties
    public User? ApprovedByUser { get; set; }
    public User? RequestedByUser { get; set; }
    public Sale? Sale { get; set; }
    public DiscountTableRule? DiscountTableRule { get; set; }
    public DiscountTable? DiscountTable { get; set; }
}
