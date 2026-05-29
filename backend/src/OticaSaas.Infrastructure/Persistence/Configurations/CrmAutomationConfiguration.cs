using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CrmAutomationConfiguration : IEntityTypeConfiguration<CrmAutomation>
{
    public void Configure(EntityTypeBuilder<CrmAutomation> builder)
    {
        builder.ToTable("crm_automations");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.WorkflowId)
            .IsRequired();

        builder.Property(x => x.CustomerId)
            .IsRequired();

        builder.Property(x => x.TriggerSaleId)
            .IsRequired(false);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(50)
            .HasDefaultValue("pending");

        builder.Property(x => x.CurrentStepIndex)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.FailureReason)
            .HasMaxLength(500);

        builder.Property(x => x.RetryCount)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false);

        builder.Property(x => x.DeletedAt)
            .IsRequired(false);

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.CustomerId, x.Status })
            .HasDatabaseName("ix_crm_automations_tenant_customer_status");

        builder.HasIndex(x => new { x.TenantId, x.Status, x.NextRetryAt })
            .HasDatabaseName("ix_crm_automations_tenant_status_retry");

        builder.HasIndex(x => new { x.TenantId, x.WorkflowId, x.Status })
            .HasDatabaseName("ix_crm_automations_tenant_workflow_status");

        builder.HasIndex(x => x.DeletedAt)
            .HasDatabaseName("ix_crm_automations_deleted_at");

        // Anti-duplication index: prevent duplicate automations for same tenant, customer, sale, workflow
        // Only applies when status is not failed (failed automations can be retried)
        builder.HasIndex(x => new { x.TenantId, x.CustomerId, x.TriggerSaleId, x.WorkflowId })
            .HasDatabaseName("ux_crm_automations_tenant_customer_sale_workflow")
            .HasFilter("trigger_sale_id IS NOT NULL AND status != 'failed'")
            .IsUnique();

        // Navigation properties
        builder.HasOne(x => x.Workflow)
            .WithMany(x => x.Automations)
            .HasForeignKey(x => x.WorkflowId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
