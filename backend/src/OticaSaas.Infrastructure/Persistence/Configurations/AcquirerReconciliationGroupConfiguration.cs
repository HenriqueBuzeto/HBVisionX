using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class AcquirerReconciliationGroupConfiguration : IEntityTypeConfiguration<AcquirerReconciliationGroup>
{
    public void Configure(EntityTypeBuilder<AcquirerReconciliationGroup> builder)
    {
        builder.ToTable("acquirer_reconciliation_groups");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.HasIndex(x => new { x.TenantId, x.BranchId })
            .HasDatabaseName("ix_acquirer_reconciliation_groups_tenant_branch");

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
