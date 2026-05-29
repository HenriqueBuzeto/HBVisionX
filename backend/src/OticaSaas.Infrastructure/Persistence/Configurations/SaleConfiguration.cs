using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class SaleConfiguration : IEntityTypeConfiguration<Sale>
{
    public void Configure(EntityTypeBuilder<Sale> b)
    {
        b.ToTable("sales");

        b.HasKey(x => x.Id).HasName("pk_sales");
        b.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        b.Property(x => x.SaleNumber).HasColumnType("text");
        b.Property(x => x.Type).HasColumnType("text").IsRequired();
        b.Property(x => x.Status).HasColumnType("text").IsRequired();

        b.Property(x => x.SubtotalAmount).HasPrecision(12, 2).HasDefaultValue(0m);
        b.Property(x => x.DiscountAmount).HasPrecision(12, 2).HasDefaultValue(0m);
        b.Property(x => x.TotalAmount).HasPrecision(12, 2);

        b.Property(x => x.Notes).HasColumnType("text");
        b.Property(x => x.SoldAt).HasColumnType("timestamp with time zone");

        b.HasIndex(x => x.TenantId).HasDatabaseName("ix_sales_tenant_id");
        b.HasIndex(x => new { x.TenantId, x.CreatedAt }).HasDatabaseName("ix_sales_tenant_id_created_at_desc");
        b.HasIndex(x => new { x.TenantId, x.BranchId, x.CreatedAt }).HasDatabaseName("ix_sales_tenant_id_branch_id_created_at_desc");
        b.HasIndex(x => new { x.TenantId, x.Status, x.CreatedAt }).HasDatabaseName("ix_sales_tenant_id_status_created_at_desc");

        b.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .HasConstraintName("fk_sales_branches_branch_id")
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .HasConstraintName("fk_sales_customers_customer_id")
            .OnDelete(DeleteBehavior.SetNull);

        b.HasOne(x => x.Doctor)
            .WithMany()
            .HasForeignKey(x => x.DoctorId)
            .HasConstraintName("fk_sales_doctors_doctor_id")
            .OnDelete(DeleteBehavior.SetNull);

        b.HasOne(x => x.SellerUser)
            .WithMany()
            .HasForeignKey(x => x.SellerUserId)
            .HasConstraintName("fk_sales_users_seller_user_id")
            .OnDelete(DeleteBehavior.SetNull);

        b.HasOne(x => x.SellerProfile)
            .WithMany()
            .HasForeignKey(x => x.SellerProfileId)
            .HasConstraintName("fk_sales_seller_profiles_seller_profile_id")
            .OnDelete(DeleteBehavior.SetNull);

        b.HasOne(x => x.CashSession)
            .WithMany()
            .HasForeignKey(x => x.CashSessionId)
            .HasConstraintName("fk_sales_cash_sessions_cash_session_id")
            .OnDelete(DeleteBehavior.SetNull);

        b.HasMany(x => x.Items).WithOne(x => x.Sale).HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.Cascade);

        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_sales_type_valid", "type IN ('sale','quote','consignment','conditional')");
            t.HasCheckConstraint("ck_sales_status_valid", "status IN ('draft','completed','cancelled')");
            t.HasCheckConstraint("ck_sales_amounts_nonnegative", "subtotal_amount >= 0 AND discount_amount >= 0 AND total_amount >= 0");
        });
    }
}
