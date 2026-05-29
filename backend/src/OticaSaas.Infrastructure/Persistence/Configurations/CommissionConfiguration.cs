using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class CommissionConfiguration : IEntityTypeConfiguration<Commission>
{
    public void Configure(EntityTypeBuilder<Commission> builder)
    {
        builder.ToTable("commissions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.SellerProfileId)
            .IsRequired();

        builder.Property(x => x.SaleId)
            .IsRequired();

        builder.Property(x => x.SaleItemId)
            .IsRequired(false);

        builder.Property(x => x.ProductId)
            .IsRequired(false);

        builder.Property(x => x.ProductCategoryId)
            .IsRequired(false);

        builder.Property(x => x.ProductBrandId)
            .IsRequired(false);

        builder.Property(x => x.BaseAmount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.CommissionPercent)
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(x => x.CommissionAmount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.CommissionType)
            .HasMaxLength(50)
            .IsRequired(false);

        builder.Property(x => x.Status)
            .HasMaxLength(50)
            .IsRequired(false);

        builder.Property(x => x.GoalId)
            .IsRequired(false);

        builder.Property(x => x.GoalAchievedPercent)
            .HasPrecision(5, 2)
            .IsRequired(false);

        builder.Property(x => x.RefundedSaleId)
            .IsRequired(false);

        builder.Property(x => x.RefundedAt)
            .IsRequired(false);

        builder.Property(x => x.RefundReason)
            .HasMaxLength(500)
            .IsRequired(false);

        builder.Property(x => x.BlockedReason)
            .HasMaxLength(500)
            .IsRequired(false);

        builder.Property(x => x.BlockedAt)
            .IsRequired(false);

        builder.Property(x => x.PaidAt)
            .IsRequired(false);

        builder.Property(x => x.PaymentTransactionId)
            .IsRequired(false);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false);

        builder.Property(x => x.UpdatedBy)
            .IsRequired(false);

        builder.Property(x => x.DeletedAt)
            .IsRequired(false);

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.SellerProfileId })
            .HasDatabaseName("ix_commissions_tenant_seller");

        builder.HasIndex(x => x.SaleId)
            .HasDatabaseName("ix_commissions_sale_id");

        builder.HasIndex(x => x.SaleItemId)
            .HasDatabaseName("ix_commissions_sale_item_id");

        builder.HasIndex(x => x.Status)
            .HasDatabaseName("ix_commissions_status");

        builder.HasIndex(x => x.CommissionType)
            .HasDatabaseName("ix_commissions_type");

        builder.HasIndex(x => new { x.TenantId, x.CreatedAt })
            .HasDatabaseName("ix_commissions_tenant_created");

        builder.HasIndex(x => new { x.TenantId, x.DeletedAt })
            .HasDatabaseName("ix_commissions_tenant_deleted");

        // Navigation properties
        builder.HasOne(x => x.SellerProfile)
            .WithMany()
            .HasForeignKey(x => x.SellerProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Sale)
            .WithMany()
            .HasForeignKey(x => x.SaleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SaleItem)
            .WithMany()
            .HasForeignKey(x => x.SaleItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.ProductCategory)
            .WithMany()
            .HasForeignKey(x => x.ProductCategoryId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.ProductBrand)
            .WithMany()
            .HasForeignKey(x => x.ProductBrandId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
