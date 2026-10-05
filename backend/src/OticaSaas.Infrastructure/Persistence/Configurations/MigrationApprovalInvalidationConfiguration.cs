using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationApprovalInvalidationConfiguration : IEntityTypeConfiguration<MigrationApprovalInvalidation>
{
    public void Configure(EntityTypeBuilder<MigrationApprovalInvalidation> builder)
    {
        builder.ToTable("migration_approval_invalidations");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.MigrationJobId)
            .IsRequired();

        builder.Property(x => x.PreviousPlanHash)
            .IsRequired();

        builder.Property(x => x.NewPlanHash)
            .IsRequired();

        builder.Property(x => x.InvalidatedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.MigrationJobId })
            .HasDatabaseName("ix_migration_approval_invalidations_tenant_job");
    }
}
