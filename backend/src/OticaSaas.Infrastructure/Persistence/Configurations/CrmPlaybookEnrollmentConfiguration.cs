using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CrmPlaybookEnrollmentConfiguration : IEntityTypeConfiguration<CrmPlaybookEnrollment>
{
    public void Configure(EntityTypeBuilder<CrmPlaybookEnrollment> builder)
    {
        builder.ToTable("crm_playbook_enrollments");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.PlaybookId)
            .IsRequired();

        builder.Property(x => x.CustomerId)
            .IsRequired();

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.CurrentStepIndex)
            .IsRequired();

        builder.Property(x => x.EnrolledAt)
            .IsRequired();

        builder.Property(x => x.StartedAt);

        builder.Property(x => x.CompletedAt);

        builder.Property(x => x.PausedAt);

        builder.Property(x => x.CancelledAt);

        builder.Property(x => x.PauseReason)
            .HasMaxLength(500);

        builder.Property(x => x.FailureReason)
            .HasMaxLength(1000);

        builder.Property(x => x.CustomerResponded)
            .IsRequired();

        builder.Property(x => x.FirstResponseAt);

        builder.Property(x => x.ConversionSaleId);

        builder.Property(x => x.GeneratedRevenue)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt);

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.PlaybookId })
            .HasDatabaseName("ix_crm_playbook_enrollments_tenant_playbook");

        builder.HasIndex(x => new { x.TenantId, x.CustomerId })
            .HasDatabaseName("ix_crm_playbook_enrollments_tenant_customer");

        builder.HasIndex(x => new { x.TenantId, x.Status })
            .HasDatabaseName("ix_crm_playbook_enrollments_tenant_status");

        builder.HasIndex(x => new { x.TenantId, x.CustomerId, x.PlaybookId })
            .HasDatabaseName("ux_crm_playbook_enrollments_tenant_customer_playbook")
            .IsUnique();

        // Relationships
        builder.HasOne(x => x.Playbook)
            .WithMany(x => x.Enrollments)
            .HasForeignKey(x => x.PlaybookId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
