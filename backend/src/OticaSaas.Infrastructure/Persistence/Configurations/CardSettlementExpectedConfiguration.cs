using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CardSettlementExpectedConfiguration : IEntityTypeConfiguration<CardSettlementExpected>
{
    public void Configure(EntityTypeBuilder<CardSettlementExpected> builder)
    {
        builder.ToTable("card_settlements_expected");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.AcquirerName)
            .IsRequired()
            .HasMaxLength(60);

        builder.Property(x => x.MerchantId)
            .IsRequired()
            .HasMaxLength(60);

        builder.Property(x => x.Nsu)
            .IsRequired()
            .HasMaxLength(60);

        builder.Property(x => x.AuthorizationCode)
            .IsRequired()
            .HasMaxLength(60);

        builder.Property(x => x.GrossAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.ContractedMdrRate).HasPrecision(8, 4).IsRequired();
        builder.Property(x => x.ExpectedMdrAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.ExpectedAnticipationFeeAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.ExpectedNetAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.SettledNetAmount).HasPrecision(18, 2).IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.AcquirerName, x.MerchantId, x.Nsu, x.AuthorizationCode, x.InstallmentNumber, x.ExpectedDueDate })
            .IsUnique()
            .HasDatabaseName("ux_card_settlements_expected_unique_scope");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.Status })
            .HasDatabaseName("ix_card_settlements_expected_status");

        builder.HasIndex(x => new { x.TenantId, x.ExpectedDueDate })
            .HasDatabaseName("ix_card_settlements_expected_due_date");

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Sale)
            .WithMany()
            .HasForeignKey(x => x.SaleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SalePayment)
            .WithMany()
            .HasForeignKey(x => x.SalePaymentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
