using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class GiftCardConfiguration : IEntityTypeConfiguration<GiftCard>
{
    public void Configure(EntityTypeBuilder<GiftCard> builder)
    {
        builder.ToTable("gift_cards");

        builder.HasKey(g => g.Id);

        builder.Property(g => g.TenantId).IsRequired();
        builder.Property(g => g.IssuedBranchId).IsRequired();
        builder.Property(g => g.RedeemScope).HasMaxLength(40).IsRequired().HasDefaultValue("TENANT");
        builder.Property(g => g.Code).HasMaxLength(64).IsRequired();
        builder.Property(g => g.OriginalBalance).HasPrecision(18, 2).IsRequired();
        builder.Property(g => g.AvailableBalance).HasPrecision(18, 2).IsRequired();
        builder.Property(g => g.Status).HasMaxLength(30).IsRequired().HasDefaultValue("ACTIVE");

        builder.Property(g => g.Version).IsConcurrencyToken();

        builder.Ignore(g => g.MaskedCode);

        builder.HasIndex(g => new { g.TenantId, g.Code })
               .IsUnique()
               .HasFilter("deleted_at IS NULL");

        builder.HasIndex(g => new { g.TenantId, g.Status })
               .HasFilter("deleted_at IS NULL");

        builder.HasIndex(g => new { g.TenantId, g.IssuedBranchId })
               .HasFilter("deleted_at IS NULL");

        builder.HasMany(g => g.Transactions)
               .WithOne(t => t.GiftCard)
               .HasForeignKey(t => t.GiftCardId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}

