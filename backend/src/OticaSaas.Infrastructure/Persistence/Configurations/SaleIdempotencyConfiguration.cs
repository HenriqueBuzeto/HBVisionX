using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class SaleIdempotencyConfiguration : IEntityTypeConfiguration<SaleIdempotency>
{
    public void Configure(EntityTypeBuilder<SaleIdempotency> b)
    {
        b.ToTable("sale_idempotency");

        b.HasKey(x => x.Id).HasName("pk_sale_idempotency");
        b.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        b.Property(x => x.IdempotencyKey).HasColumnType("text").IsRequired();
        b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");

        b.HasIndex(x => new { x.TenantId, x.IdempotencyKey })
            .IsUnique()
            .HasDatabaseName("ux_sale_idempotency_tenant_key");

        b.HasIndex(x => x.SaleId)
            .HasDatabaseName("ix_sale_idempotency_sale_id");

        b.HasOne(x => x.Sale)
            .WithMany()
            .HasForeignKey(x => x.SaleId)
            .HasConstraintName("fk_sale_idempotency_sales_sale_id")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
