using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CrmAutomationExecutionConfiguration : IEntityTypeConfiguration<CrmAutomationExecution>
{
    public void Configure(EntityTypeBuilder<CrmAutomationExecution> builder)
    {
        builder.ToTable("crm_automation_executions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.AutomationId)
            .IsRequired();

        builder.Property(x => x.WorkflowStepId)
            .IsRequired();

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(50)
            .HasDefaultValue("pending");

        builder.Property(x => x.StepType)
            .HasMaxLength(50);

        builder.Property(x => x.InputData)
            .HasColumnType("jsonb");

        builder.Property(x => x.OutputData)
            .HasColumnType("jsonb");

        builder.Property(x => x.ErrorMessage)
            .HasMaxLength(1000);

        builder.Property(x => x.ErrorDetails)
            .HasColumnType("text");

        builder.Property(x => x.RetryCount)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.MaxRetries)
            .IsRequired()
            .HasDefaultValue(3);

        builder.Property(x => x.NextRetryAt)
            .IsRequired(false);

        builder.Property(x => x.BlockReason)
            .HasMaxLength(100);

        builder.Property(x => x.ProviderUsed)
            .HasMaxLength(50);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false);

        builder.Property(x => x.DeletedAt)
            .IsRequired(false);

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.AutomationId, x.Status })
            .HasDatabaseName("ix_crm_automation_executions_tenant_automation_status");

        builder.HasIndex(x => new { x.TenantId, x.WorkflowStepId, x.Status })
            .HasDatabaseName("ix_crm_automation_executions_tenant_step_status");

        builder.HasIndex(x => x.DeletedAt)
            .HasDatabaseName("ix_crm_automation_executions_deleted_at");

        // Navigation properties
        builder.HasOne(x => x.Automation)
            .WithMany(x => x.Executions)
            .HasForeignKey(x => x.AutomationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
