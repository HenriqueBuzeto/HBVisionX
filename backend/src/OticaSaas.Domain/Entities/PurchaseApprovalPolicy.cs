using System;

namespace OticaSaas.Domain.Entities;

public class PurchaseApprovalPolicy : AuditableEntity
{
    public Guid? BranchId { get; set; }
    public Guid? RoleId { get; set; }
    public Guid? UserId { get; set; }
    public decimal MinimumAmount { get; set; }
    public decimal MaximumAmount { get; set; }
    public int ApprovalLevel { get; set; }
    public int Sequence { get; set; }
    public bool RequiresDistinctApprover { get; set; } = true;
    public bool AllowsOwnApproval { get; set; } = false;
    public bool IsActive { get; set; } = true;
}
