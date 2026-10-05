using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class AcquirerStatementImportConfiguration : IEntityTypeConfiguration<AcquirerStatementImport>
{
    public void Configure(EntityTypeBuilder<AcquirerStatementImport> builder)
    {
        builder.ToTable("acquirer_statement_imports");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.AcquirerName)
            .IsRequired()
            .HasMaxLength(60);

        builder.Property(x => x.MerchantId)
            .IsRequired()
            .HasMaxLength(60);

        builder.Property(x => x.FileName)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.FileHash)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(x => x.PayloadRaw)
            .IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.AcquirerName, x.MerchantId, x.FileHash })
            .IsUnique()
            .HasDatabaseName("ux_acquirer_statement_imports_unique_hash");

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
