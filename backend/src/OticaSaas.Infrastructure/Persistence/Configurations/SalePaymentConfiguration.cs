using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class SalePaymentConfiguration : IEntityTypeConfiguration<SalePayment>
{
    public void Configure(EntityTypeBuilder<SalePayment> b)
    {
        b.ToTable("sale_payments");

        b.HasKey(x => x.Id).HasName("pk_sale_payments");
        b.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        b.Property(x => x.PaidAt).HasDefaultValueSql("now()");

        b.Property(x => x.Method).HasColumnType("text").IsRequired();
        b.Property(x => x.Amount).HasPrecision(12, 2);

        b.HasIndex(x => x.SaleId).HasDatabaseName("ix_sale_payments_sale_id");
        b.HasIndex(x => new { x.TenantId, x.BranchId, x.PaidAt }).HasDatabaseName("ix_sale_payments_tenant_id_branch_id_paid_at_desc");
        b.HasIndex(x => new { x.TenantId, x.Method, x.PaidAt }).HasDatabaseName("ix_sale_payments_tenant_id_method_paid_at_desc");

        b.HasOne(x => x.Sale)
            .WithMany()
            .HasForeignKey(x => x.SaleId)
            .HasConstraintName("fk_sale_payments_sales_sale_id")
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.CashSession)
            .WithMany()
            .HasForeignKey(x => x.CashSessionId)
            .HasConstraintName("fk_sale_payments_cash_sessions_cash_session_id")
            .OnDelete(DeleteBehavior.SetNull);

        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_sale_payments_amount_positive", "amount > 0");
            t.HasCheckConstraint("ck_sale_payments_method_valid", "method IN ('pix','cash','card','transfer','boleto','other','gift_card','giftcard')");
        });
    }
}
