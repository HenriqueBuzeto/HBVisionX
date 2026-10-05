using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class FiscalTransmissionLogConfiguration : IEntityTypeConfiguration<FiscalTransmissionLog>
{
    public void Configure(EntityTypeBuilder<FiscalTransmissionLog> builder)
    {
        builder.ToTable("fiscal_transmission_logs");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.StatusBefore).IsRequired().HasMaxLength(32);
        builder.Property(x => x.StatusAfter).IsRequired().HasMaxLength(32);
        builder.Property(x => x.RequestPayload).HasColumnType("text");
        builder.Property(x => x.ResponsePayload).HasColumnType("text");
        builder.Property(x => x.ErrorMessage).HasColumnType("text");
        builder.Property(x => x.ProviderName).IsRequired().HasMaxLength(64);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_fiscal_transmission_logs_tenant_id");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.FiscalDocumentId })
            .HasDatabaseName("ix_fiscal_transmission_logs_tenant_branch_doc");

        builder.HasOne(x => x.FiscalDocument)
            .WithMany()
            .HasForeignKey(x => x.FiscalDocumentId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_fiscal_transmission_logs_fiscal_documents_doc_id");
    }
}
