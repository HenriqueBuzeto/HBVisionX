using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class FiscalProviderLogConfiguration : IEntityTypeConfiguration<FiscalProviderLog>
{
    public void Configure(EntityTypeBuilder<FiscalProviderLog> builder)
    {
        builder.ToTable("fiscal_provider_logs");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Provider).IsRequired().HasMaxLength(32);
        builder.Property(x => x.Environment).IsRequired().HasMaxLength(32);
        builder.Property(x => x.Operation).IsRequired().HasMaxLength(64);

        builder.Property(x => x.RequestJson).HasColumnType("text");
        builder.Property(x => x.ResponseJson).HasColumnType("text");
        builder.Property(x => x.ErrorMessage).HasMaxLength(2048);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.CreatedAt })
            .HasDatabaseName("ix_fiscal_provider_logs_tenant_branch_created_at_desc");

        builder.HasIndex(x => new { x.TenantId, x.FiscalDocumentId, x.CreatedAt })
            .HasDatabaseName("ix_fiscal_provider_logs_tenant_document_created_at_desc");
    }
}
