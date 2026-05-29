using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CrmPlaybookStepExecutionConfiguration : IEntityTypeConfiguration<CrmPlaybookStepExecution>
{
    public void Configure(EntityTypeBuilder<CrmPlaybookStepExecution> builder)
    {
        builder.ToTable("crm_playbook_step_executions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.EnrollmentId)
            .IsRequired();

        builder.Property(x => x.StepId)
            .IsRequired();

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Message)
            .HasMaxLength(2000);

        builder.Property(x => x.PhoneNumber)
            .HasMaxLength(50);

        builder.Property(x => x.ExternalMessageId)
            .HasMaxLength(255);

        builder.Property(x => x.ScheduledAt);

        builder.Property(x => x.SentAt);

        builder.Property(x => x.DeliveredAt);

        builder.Property(x => x.ReadAt);

        builder.Property(x => x.RequiresHumanAction)
            .IsRequired();

        builder.Property(x => x.AssignedToUserId);

        builder.Property(x => x.AssignedAt);

        builder.Property(x => x.ConversionSaleId);

        builder.Property(x => x.GeneratedRevenue)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt);

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.EnrollmentId })
            .HasDatabaseName("ix_crm_playbook_step_executions_tenant_enrollment");

        builder.HasIndex(x => new { x.TenantId, x.StepId })
            .HasDatabaseName("ix_crm_playbook_step_executions_tenant_step");

        builder.HasIndex(x => new { x.TenantId, x.Status })
            .HasDatabaseName("ix_crm_playbook_step_executions_tenant_status");

        builder.HasIndex(x => new { x.TenantId, x.EnrollmentId, x.StepId })
            .HasDatabaseName("ux_crm_playbook_step_executions_tenant_enrollment_step")
            .IsUnique();

        // Relationships
        builder.HasOne(x => x.Enrollment)
            .WithMany(x => x.StepExecutions)
            .HasForeignKey(x => x.EnrollmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Step)
            .WithMany(x => x.Executions)
            .HasForeignKey(x => x.StepId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.AssignedToUser)
            .WithMany()
            .HasForeignKey(x => x.AssignedToUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
