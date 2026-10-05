using System;

namespace OticaSaas.Domain.Entities;

public class UserBranchAccess : TenantEntity
{
    public Guid UserId { get; set; }
    public Guid BranchId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }

    public User User { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
}
