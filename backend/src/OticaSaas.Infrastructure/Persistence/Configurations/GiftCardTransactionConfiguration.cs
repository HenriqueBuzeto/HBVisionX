using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class GiftCardTransactionConfiguration : IEntityTypeConfiguration<GiftCardTransaction>
{
    public void Configure(EntityTypeBuilder<GiftCardTransaction> builder)
    {
        builder.ToTable("gift_card_transactions");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.TenantId).IsRequired();
        builder.Property(t => t.GiftCardId).IsRequired();
        builder.Property(t => t.TransactionType).HasMaxLength(30).IsRequired();
        builder.Property(t => t.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(t => t.BalanceAfter).HasPrecision(18, 2).IsRequired();
        builder.Property(t => t.IdempotencyKey).HasMaxLength(128).IsRequired();

        builder.HasIndex(t => new { t.TenantId, t.IdempotencyKey })
               .IsUnique();

        builder.HasIndex(t => new { t.TenantId, t.GiftCardId });
        builder.HasIndex(t => new { t.TenantId, t.SaleId });

        builder.HasOne(t => t.GiftCard)
               .WithMany(g => g.Transactions)
               .HasForeignKey(t => t.GiftCardId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}

