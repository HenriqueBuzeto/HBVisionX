using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class DiscountTableConfiguration : IEntityTypeConfiguration<DiscountTable>
{
    public void Configure(EntityTypeBuilder<DiscountTable> b)
    {
        b.ToTable("discount_tables");

        b.HasKey(x => x.Id).HasName("pk_discount_tables");
        b.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        b.Property(x => x.Name).HasColumnType("text").IsRequired();
        b.Property(x => x.Description).HasColumnType("text");
        b.Property(x => x.Scope).HasColumnType("text").IsRequired();

        b.Property(x => x.DiscountType).HasColumnType("text").IsRequired();
        b.Property(x => x.DiscountValue).HasPrecision(12, 4);

        b.Property(x => x.ValidFrom).HasColumnType("date");
        b.Property(x => x.ValidUntil).HasColumnType("date");

        b.HasIndex(x => new { x.TenantId, x.Name })
            .HasDatabaseName("ux_discount_tables_tenant_name_not_deleted")
            .IsUnique()
            .HasFilter("deleted_at IS NULL");

        b.HasIndex(x => new { x.TenantId, x.Active })
            .HasDatabaseName("ix_discount_tables_tenant_active");

        b.HasMany(x => x.Rules)
            .WithOne(x => x.DiscountTable)
            .HasForeignKey(x => x.DiscountTableId)
            .HasConstraintName("fk_discount_table_rules_discount_tables_discount_table_id")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
