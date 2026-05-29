using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class FiscalJobConfiguration : IEntityTypeConfiguration<FiscalJob>
{
    public void Configure(EntityTypeBuilder<FiscalJob> builder)
    {
        builder.ToTable("fiscal_jobs");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Type).IsRequired().HasMaxLength(32);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(32).HasDefaultValue("pending");
        builder.Property(x => x.ErrorMessage).HasMaxLength(2048);
        builder.Property(x => x.LockedBy).HasMaxLength(128);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.Status, x.NextAttemptAt })
            .HasDatabaseName("ix_fiscal_jobs_tenant_branch_status_next_attempt");

        builder.HasIndex(x => new { x.TenantId, x.FiscalDocumentId })
            .HasDatabaseName("ix_fiscal_jobs_tenant_document_id");

        builder.HasOne(x => x.FiscalDocument)
            .WithMany()
            .HasForeignKey(x => x.FiscalDocumentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
