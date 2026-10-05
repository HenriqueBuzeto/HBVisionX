using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationRollbackConflictConfiguration : IEntityTypeConfiguration<MigrationRollbackConflict>
{
    public void Configure(EntityTypeBuilder<MigrationRollbackConflict> builder)
    {
        builder.ToTable("migration_rollback_conflicts");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.MigrationJobId)
            .IsRequired();

        builder.Property(x => x.SourceTableName)
            .IsRequired();

        builder.Property(x => x.SourcePrimaryKey)
            .IsRequired();

        builder.Property(x => x.TargetRecordId)
            .IsRequired();

        builder.Property(x => x.ConflictDetails)
            .IsRequired();

        builder.Property(x => x.DetectedAt)
            .IsRequired();

        builder.HasOne<MigrationJob>()
            .WithMany()
            .HasForeignKey(x => x.MigrationJobId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
