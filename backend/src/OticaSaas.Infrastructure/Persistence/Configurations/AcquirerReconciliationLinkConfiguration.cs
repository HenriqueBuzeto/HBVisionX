using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class AcquirerReconciliationLinkConfiguration : IEntityTypeConfiguration<AcquirerReconciliationLink>
{
    public void Configure(EntityTypeBuilder<AcquirerReconciliationLink> builder)
    {
        builder.ToTable("acquirer_reconciliation_links");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.ReconciledAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.MdrDiscrepancy).HasPrecision(18, 2).IsRequired();

        builder.Property(x => x.MatchReason)
            .IsRequired()
            .HasMaxLength(500);

        builder.HasIndex(x => new { x.TenantId, x.GroupId })
            .HasDatabaseName("ix_acquirer_reconciliation_links_tenant_group");

        builder.HasIndex(x => new { x.TenantId, x.AcquirerStatementItemId })
            .HasDatabaseName("ix_acquirer_reconciliation_links_acquirer_item");

        builder.HasIndex(x => new { x.TenantId, x.CardSettlementExpectedId })
            .HasDatabaseName("ix_acquirer_reconciliation_links_card_expected");

        builder.HasOne(x => x.Group)
            .WithMany(g => g.Links)
            .HasForeignKey(x => x.GroupId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.AcquirerStatementItem)
            .WithMany()
            .HasForeignKey(x => x.AcquirerStatementItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CardSettlementExpected)
            .WithMany()
            .HasForeignKey(x => x.CardSettlementExpectedId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CashMovement)
            .WithMany()
            .HasForeignKey(x => x.CashMovementId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
