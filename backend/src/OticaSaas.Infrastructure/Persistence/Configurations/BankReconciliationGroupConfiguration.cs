using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class BankReconciliationGroupConfiguration : IEntityTypeConfiguration<BankReconciliationGroup>
{
    public void Configure(EntityTypeBuilder<BankReconciliationGroup> builder)
    {
        builder.ToTable("bank_reconciliation_groups");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.HasIndex(x => new { x.TenantId, x.BranchId })
            .HasDatabaseName("ix_bank_reconciliation_groups_tenant_branch");

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
