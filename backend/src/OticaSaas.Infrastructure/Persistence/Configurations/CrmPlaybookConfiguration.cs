using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CrmPlaybookConfiguration : IEntityTypeConfiguration<CrmPlaybook>
{
    public void Configure(EntityTypeBuilder<CrmPlaybook> builder)
    {
        builder.ToTable("crm_playbooks");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Description)
            .HasMaxLength(1000);

        builder.Property(x => x.TriggerCondition)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.IsActive)
            .IsRequired();

        builder.Property(x => x.Priority)
            .IsRequired();

        builder.Property(x => x.CooldownDaysPerCustomer)
            .IsRequired();

        builder.Property(x => x.RequiresHumanApproval)
            .IsRequired();

        builder.Property(x => x.QuietHourStart);

        builder.Property(x => x.QuietHourEnd);

        builder.Property(x => x.PauseOnCustomerResponse)
            .IsRequired();

        builder.Property(x => x.GeneratedRevenue)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt);

        builder.Property(x => x.CreatedBy);

        builder.Property(x => x.UpdatedBy);

        builder.Property(x => x.DeletedAt);

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.IsActive })
            .HasDatabaseName("ix_crm_playbooks_tenant_active");

        builder.HasIndex(x => x.TriggerCondition)
            .HasDatabaseName("ix_crm_playbooks_trigger_condition");

        builder.HasIndex(x => new { x.TenantId, x.CreatedAt })
            .HasDatabaseName("ix_crm_playbooks_tenant_created_at");
    }
}
