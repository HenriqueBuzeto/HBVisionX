using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class FinancialApprovalPolicyConfiguration : IEntityTypeConfiguration<FinancialApprovalPolicy>
{
    public void Configure(EntityTypeBuilder<FinancialApprovalPolicy> builder)
    {
        builder.ToTable("financial_approval_policies");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.TenantId, x.OperationType, x.IsActive, x.PriorityOrder });
    }
}

public class FinancialApprovalRequestConfiguration : IEntityTypeConfiguration<FinancialApprovalRequest>
{
    public void Configure(EntityTypeBuilder<FinancialApprovalRequest> builder)
    {
        builder.ToTable("financial_approval_requests");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.TenantId, x.Status });
        builder.HasIndex(x => new { x.TenantId, x.OperationType, x.SourceEntityType, x.SourceEntityId });

        // Enforce Optimistic Concurrency Control (OCC)
        builder.Property(x => x.Version).IsConcurrencyToken();

        builder.HasMany(x => x.Steps)
            .WithOne(s => s.Request)
            .HasForeignKey(s => s.RequestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.AuditLogs)
            .WithOne(a => a.Request)
            .HasForeignKey(a => a.RequestId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class FinancialApprovalStepConfiguration : IEntityTypeConfiguration<FinancialApprovalStep>
{
    public void Configure(EntityTypeBuilder<FinancialApprovalStep> builder)
    {
        builder.ToTable("financial_approval_steps");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.RequestId, x.StepOrder });
    }
}

public class FinancialApprovalAuditLogConfiguration : IEntityTypeConfiguration<FinancialApprovalAuditLog>
{
    public void Configure(EntityTypeBuilder<FinancialApprovalAuditLog> builder)
    {
        builder.ToTable("financial_approval_audit_logs");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.RequestId, x.Timestamp });
    }
}

