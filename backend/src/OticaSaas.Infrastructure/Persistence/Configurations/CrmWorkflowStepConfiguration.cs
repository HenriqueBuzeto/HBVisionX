using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CrmWorkflowStepConfiguration : IEntityTypeConfiguration<CrmWorkflowStep>
{
    public void Configure(EntityTypeBuilder<CrmWorkflowStep> builder)
    {
        builder.ToTable("crm_workflow_steps");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.WorkflowId)
            .IsRequired();

        builder.Property(x => x.Type)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Order)
            .IsRequired();

        builder.Property(x => x.Configuration)
            .HasColumnType("jsonb");

        builder.Property(x => x.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false);

        builder.Property(x => x.DeletedAt)
            .IsRequired(false);

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.WorkflowId, x.Order })
            .HasDatabaseName("ix_crm_workflow_steps_tenant_workflow_order");

        builder.HasIndex(x => new { x.TenantId, x.WorkflowId, x.IsActive })
            .HasDatabaseName("ix_crm_workflow_steps_tenant_workflow_active");

        builder.HasIndex(x => x.DeletedAt)
            .HasDatabaseName("ix_crm_workflow_steps_deleted_at");

        // Navigation properties
        builder.HasOne(x => x.Workflow)
            .WithMany(x => x.Steps)
            .HasForeignKey(x => x.WorkflowId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.NextStep)
            .WithMany()
            .HasForeignKey(x => x.NextStepId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
