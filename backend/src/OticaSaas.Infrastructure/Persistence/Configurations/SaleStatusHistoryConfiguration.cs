using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class SaleStatusHistoryConfiguration : IEntityTypeConfiguration<SaleStatusHistory>
{
    public void Configure(EntityTypeBuilder<SaleStatusHistory> b)
    {
        b.ToTable("sale_status_history");

        b.HasKey(x => x.Id).HasName("pk_sale_status_history");
        b.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        b.Property(x => x.ChangedAt).HasDefaultValueSql("now()");

        b.Property(x => x.FromStatus).HasColumnType("text");
        b.Property(x => x.ToStatus).HasColumnType("text").IsRequired();
        b.Property(x => x.Reason).HasColumnType("text");

        b.HasIndex(x => new { x.SaleId, x.ChangedAt }).HasDatabaseName("ix_sale_status_history_sale_id_changed_at_desc");
        b.HasIndex(x => new { x.TenantId, x.BranchId, x.ChangedAt }).HasDatabaseName("ix_sale_status_history_tenant_id_branch_id_changed_at_desc");

        b.HasOne(x => x.Sale)
            .WithMany()
            .HasForeignKey(x => x.SaleId)
            .HasConstraintName("fk_sale_status_history_sales_sale_id")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
