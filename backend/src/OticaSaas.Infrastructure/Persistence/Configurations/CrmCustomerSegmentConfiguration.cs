using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CrmCustomerSegmentConfiguration : IEntityTypeConfiguration<CrmCustomerSegment>
{
    public void Configure(EntityTypeBuilder<CrmCustomerSegment> builder)
    {
        builder.ToTable("crm_customer_segments");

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

        builder.Property(x => x.Criteria)
            .HasColumnType("jsonb");

        builder.Property(x => x.CustomerCount)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(x => x.IsDynamic)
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
        builder.HasIndex(x => new { x.TenantId, x.IsActive })
            .HasDatabaseName("ix_crm_customer_segments_tenant_active");

        builder.HasIndex(x => new { x.TenantId, x.IsDynamic })
            .HasDatabaseName("ix_crm_customer_segments_tenant_dynamic");

        builder.HasIndex(x => x.DeletedAt)
            .HasDatabaseName("ix_crm_customer_segments_deleted_at");
    }
}
