using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationJobStateHistoryConfiguration : IEntityTypeConfiguration<MigrationJobStateHistory>
{
    public void Configure(EntityTypeBuilder<MigrationJobStateHistory> builder)
    {
        builder.ToTable("migration_job_state_histories");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.MigrationJobId)
            .IsRequired();

        builder.Property(x => x.OldState)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(x => x.NewState)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(x => x.TransitionedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.MigrationJobId })
            .HasDatabaseName("ix_migration_job_state_histories_tenant_job");
    }
}
