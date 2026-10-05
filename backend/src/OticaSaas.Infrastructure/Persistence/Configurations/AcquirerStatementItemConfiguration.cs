using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class AcquirerStatementItemConfiguration : IEntityTypeConfiguration<AcquirerStatementItem>
{
    public void Configure(EntityTypeBuilder<AcquirerStatementItem> builder)
    {
        builder.ToTable("acquirer_statement_items");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.AcquirerName).IsRequired().HasMaxLength(60);
        builder.Property(x => x.MerchantId).IsRequired().HasMaxLength(60);
        builder.Property(x => x.Nsu).IsRequired().HasMaxLength(60);
        builder.Property(x => x.AuthorizationCode).IsRequired().HasMaxLength(60);

        builder.Property(x => x.GrossAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.MdrAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.AnticipationFeeAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.NetAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.FeeDiscrepancyAmount).HasPrecision(18, 2).IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.AcquirerName, x.MerchantId, x.Nsu, x.AuthorizationCode, x.InstallmentNumber, x.SettlementDate })
            .IsUnique()
            .HasDatabaseName("ux_acquirer_statement_items_unique_scope");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.Status })
            .HasDatabaseName("ix_acquirer_statement_items_status");

        builder.HasIndex(x => new { x.TenantId, x.SettlementDate })
            .HasDatabaseName("ix_acquirer_statement_items_settlement_date");

        builder.HasOne(x => x.Import)
            .WithMany()
            .HasForeignKey(x => x.ImportId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
