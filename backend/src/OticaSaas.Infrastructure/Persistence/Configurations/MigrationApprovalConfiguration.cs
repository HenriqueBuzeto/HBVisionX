using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationApprovalConfiguration : IEntityTypeConfiguration<MigrationApproval>
{
    public void Configure(EntityTypeBuilder<MigrationApproval> builder)
    {
        builder.ToTable("migration_approvals");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.MigrationJobId)
            .IsRequired();

        builder.Property(x => x.PlanHash)
            .IsRequired();

        builder.Property(x => x.ApprovedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.MigrationJobId, x.PlanHash })
            .HasDatabaseName("ix_migration_approvals_tenant_job_hash");
    }
}
