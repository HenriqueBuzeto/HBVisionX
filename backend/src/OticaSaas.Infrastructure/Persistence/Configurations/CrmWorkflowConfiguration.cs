using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CrmWorkflowConfiguration : IEntityTypeConfiguration<CrmWorkflow>
{
    public void Configure(EntityTypeBuilder<CrmWorkflow> builder)
    {
        builder.ToTable("crm_workflows");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Description)
            .HasMaxLength(500);

        builder.Property(x => x.TriggerEvent)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(x => x.Priority)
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
        builder.HasIndex(x => new { x.TenantId, x.TriggerEvent, x.IsActive })
            .HasDatabaseName("ix_crm_workflows_tenant_trigger_active");

        builder.HasIndex(x => new { x.TenantId, x.Priority, x.IsActive })
            .HasDatabaseName("ix_crm_workflows_tenant_priority_active");

        builder.HasIndex(x => x.DeletedAt)
            .HasDatabaseName("ix_crm_workflows_deleted_at");

        // Navigation properties
        builder.HasMany(x => x.Steps)
            .WithOne()
            .HasForeignKey(x => x.WorkflowId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Automations)
            .WithOne(x => x.Workflow)
            .HasForeignKey(x => x.WorkflowId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
