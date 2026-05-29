using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CrmAuditLogConfiguration : IEntityTypeConfiguration<CrmAuditLog>
{
    public void Configure(EntityTypeBuilder<CrmAuditLog> builder)
    {
        builder.ToTable("crm_audit_logs");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId).IsRequired();

        builder.Property(x => x.AutomationId);
        builder.Property(x => x.WorkflowId);
        builder.Property(x => x.WorkflowStepId);
        builder.Property(x => x.CustomerId);
        builder.Property(x => x.TriggerSaleId);

        builder.Property(x => x.Action).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Channel).HasMaxLength(20);
        builder.Property(x => x.Provider).HasMaxLength(50);
        builder.Property(x => x.BlockReason).HasMaxLength(100);
        builder.Property(x => x.ErrorMessage).HasMaxLength(1000);
        builder.Property(x => x.ErrorDetails).HasColumnType("text");
        builder.Property(x => x.InputData).HasColumnType("jsonb");
        builder.Property(x => x.OutputData).HasColumnType("jsonb");
        builder.Property(x => x.MessagePreview).HasColumnType("text");
        builder.Property(x => x.Recipient).HasMaxLength(255);
        builder.Property(x => x.ActorUserId);
        builder.Property(x => x.IpAddress).HasMaxLength(45);
        builder.Property(x => x.UserAgent).HasMaxLength(500);
        builder.Property(x => x.CreatedAt).IsRequired().HasDefaultValueSql("now()");

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.CreatedAt }).HasDatabaseName("ix_crm_audit_logs_tenant_created");
        builder.HasIndex(x => new { x.TenantId, x.AutomationId, x.CreatedAt }).HasDatabaseName("ix_crm_audit_logs_tenant_automation_created");
        builder.HasIndex(x => new { x.TenantId, x.CustomerId, x.CreatedAt }).HasDatabaseName("ix_crm_audit_logs_tenant_customer_created");
        builder.HasIndex(x => new { x.TenantId, x.Action, x.CreatedAt }).HasDatabaseName("ix_crm_audit_logs_tenant_action_created");
        builder.HasIndex(x => x.BlockReason).HasDatabaseName("ix_crm_audit_logs_block_reason");

        // Relationships
        builder.HasOne(x => x.Automation)
            .WithMany()
            .HasForeignKey(x => x.AutomationId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.Workflow)
            .WithMany()
            .HasForeignKey(x => x.WorkflowId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.WorkflowStep)
            .WithMany()
            .HasForeignKey(x => x.WorkflowStepId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
