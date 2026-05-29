using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class FiscalEventConfiguration : IEntityTypeConfiguration<FiscalEvent>
{
    public void Configure(EntityTypeBuilder<FiscalEvent> builder)
    {
        builder.ToTable("fiscal_events");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.EventType).IsRequired().HasMaxLength(32);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(32).HasDefaultValue("pending");
        builder.Property(x => x.Protocol).HasMaxLength(64);
        builder.Property(x => x.SefazStatusCode).HasMaxLength(16);
        builder.Property(x => x.SefazMessage).HasMaxLength(1024);
        builder.Property(x => x.XmlStorageKey).HasMaxLength(512);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.FiscalDocumentId })
            .HasDatabaseName("ix_fiscal_events_tenant_branch_document_id");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.EventType, x.Status })
            .HasDatabaseName("ix_fiscal_events_tenant_branch_type_status");
    }
}
