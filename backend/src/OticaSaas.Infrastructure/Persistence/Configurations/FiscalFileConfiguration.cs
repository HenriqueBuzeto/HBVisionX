using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class FiscalFileConfiguration : IEntityTypeConfiguration<FiscalFile>
{
    public void Configure(EntityTypeBuilder<FiscalFile> builder)
    {
        builder.ToTable("fiscal_files");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.FileType).IsRequired().HasMaxLength(32);
        builder.Property(x => x.StorageKey).IsRequired().HasMaxLength(512);
        builder.Property(x => x.ContentBase64).HasColumnType("text");
        builder.Property(x => x.HashSha256).HasMaxLength(128);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.FiscalDocumentId })
            .HasDatabaseName("ix_fiscal_files_tenant_branch_document_id");

        builder.HasIndex(x => new { x.TenantId, x.StorageKey })
            .HasDatabaseName("ix_fiscal_files_tenant_storage_key");
    }
}
