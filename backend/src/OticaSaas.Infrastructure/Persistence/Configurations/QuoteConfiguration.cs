using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class QuoteConfiguration : IEntityTypeConfiguration<Quote>
{
    public void Configure(EntityTypeBuilder<Quote> builder)
    {
        builder.ToTable("quotes");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.QuoteNumber).IsRequired().HasMaxLength(50);
        
        builder.Property(x => x.Status).HasConversion<string>().IsRequired().HasMaxLength(50);
        builder.Property(x => x.GlobalDiscountType).HasConversion<string>().IsRequired().HasMaxLength(50);

        // OCC
        builder.Property(x => x.Version).IsConcurrencyToken();

        // Precision
        builder.Property(x => x.GlobalDiscountValue).HasPrecision(12, 4);
        builder.Property(x => x.GlobalDiscountAmount).HasPrecision(12, 2);
        builder.Property(x => x.SubtotalAmount).HasPrecision(12, 2);
        builder.Property(x => x.TotalAmount).HasPrecision(12, 2);

        // Indices
        builder.HasIndex(x => x.TenantId).HasDatabaseName("ix_quotes_tenant_id");
        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.CreatedAt }).HasDatabaseName("ix_quotes_tenant_branch_created_at");
        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.QuoteNumber }).IsUnique().HasDatabaseName("ux_quotes_tenant_branch_number");

        // Relations
        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.Seller)
            .WithMany()
            .HasForeignKey(x => x.SellerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Items)
            .WithOne(x => x.Quote)
            .HasForeignKey(x => x.QuoteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Events)
            .WithOne(x => x.Quote)
            .HasForeignKey(x => x.QuoteId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
