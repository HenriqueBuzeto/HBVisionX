using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class BankReconciliationLinkConfiguration : IEntityTypeConfiguration<BankReconciliationLink>
{
    public void Configure(EntityTypeBuilder<BankReconciliationLink> builder)
    {
        builder.ToTable("bank_reconciliation_links");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Amount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.MatchReason)
            .IsRequired()
            .HasMaxLength(500);

        builder.HasIndex(x => new { x.TenantId, x.GroupId })
            .HasDatabaseName("ix_bank_reconciliation_links_tenant_group");

        builder.HasIndex(x => new { x.TenantId, x.StatementItemId })
            .HasDatabaseName("ix_bank_reconciliation_links_tenant_statement_item");

        builder.HasIndex(x => new { x.TenantId, x.CashMovementId })
            .HasDatabaseName("ix_bank_reconciliation_links_tenant_cash_movement");

        builder.HasOne(x => x.Group)
            .WithMany(g => g.Links)
            .HasForeignKey(x => x.GroupId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.StatementItem)
            .WithMany()
            .HasForeignKey(x => x.StatementItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CashMovement)
            .WithMany()
            .HasForeignKey(x => x.CashMovementId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
