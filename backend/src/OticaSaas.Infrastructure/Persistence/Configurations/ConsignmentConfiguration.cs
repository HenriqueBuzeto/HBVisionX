using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class ConsignmentAgreementConfiguration : IEntityTypeConfiguration<ConsignmentAgreement>
{
    public void Configure(EntityTypeBuilder<ConsignmentAgreement> builder)
    {
        builder.ToTable("consignment_agreements");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.TenantId).IsRequired();
        builder.Property(c => c.AgreementNumber).HasMaxLength(50).IsRequired();
        builder.Property(c => c.Modality).HasMaxLength(40).IsRequired().HasDefaultValue("INBOUND_CONSIGNMENT");

        builder.Property(c => c.BranchId).IsRequired();
        builder.Property(c => c.WarehouseId).IsRequired();

        builder.Property(c => c.Status).HasMaxLength(50).IsRequired().HasDefaultValue("DRAFT");
        builder.Property(c => c.FiscalStatus).HasMaxLength(50).IsRequired().HasDefaultValue("NOT_REQUIRED");
        builder.Property(c => c.FiscalDocumentKey).HasMaxLength(60);

        builder.Property(c => c.CommissionPercentage).HasPrecision(5, 2).HasDefaultValue(0);
        builder.Property(c => c.SettlementTerms).HasMaxLength(500);
        builder.Property(c => c.Notes).HasMaxLength(1000);

        builder.Property(c => c.Version).IsConcurrencyToken();

        builder.HasOne(c => c.Branch)
               .WithMany()
               .HasForeignKey(c => c.BranchId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Warehouse)
               .WithMany()
               .HasForeignKey(c => c.WarehouseId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Supplier)
               .WithMany()
               .HasForeignKey(c => c.SupplierId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.PartnerBranch)
               .WithMany()
               .HasForeignKey(c => c.PartnerBranchId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.FiscalDocument)
               .WithMany()
               .HasForeignKey(c => c.FiscalDocumentId)
               .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(c => c.Items)
               .WithOne(i => i.ConsignmentAgreement)
               .HasForeignKey(i => i.ConsignmentAgreementId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(c => c.Events)
               .WithOne(e => e.ConsignmentAgreement)
               .HasForeignKey(e => e.ConsignmentAgreementId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(c => new { c.TenantId, c.AgreementNumber }).IsUnique();
        builder.HasIndex(c => new { c.TenantId, c.Modality });
        builder.HasIndex(c => new { c.TenantId, c.Status });
    }
}

public class ConsignmentAgreementItemConfiguration : IEntityTypeConfiguration<ConsignmentAgreementItem>
{
    public void Configure(EntityTypeBuilder<ConsignmentAgreementItem> builder)
    {
        builder.ToTable("consignment_agreement_items");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.TenantId).IsRequired();
        builder.Property(i => i.ConsignmentAgreementId).IsRequired();
        builder.Property(i => i.ProductId).IsRequired();

        builder.Property(i => i.AgreedQuantity).HasPrecision(18, 4).IsRequired();
        builder.Property(i => i.ReceivedOrShippedQuantity).HasPrecision(18, 4).IsRequired().HasDefaultValue(0);
        builder.Property(i => i.SoldQuantity).HasPrecision(18, 4).IsRequired().HasDefaultValue(0);
        builder.Property(i => i.ReturnedQuantity).HasPrecision(18, 4).IsRequired().HasDefaultValue(0);

        builder.Property(i => i.UnitAgreedPrice).HasPrecision(18, 4).IsRequired();
        builder.Property(i => i.UnitCost).HasPrecision(18, 4);

        builder.HasOne(i => i.Product)
               .WithMany()
               .HasForeignKey(i => i.ProductId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.ProductVariant)
               .WithMany()
               .HasForeignKey(i => i.ProductVariantId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(i => new { i.TenantId, i.ConsignmentAgreementId });
    }
}

public class ConsignmentEventConfiguration : IEntityTypeConfiguration<ConsignmentEvent>
{
    public void Configure(EntityTypeBuilder<ConsignmentEvent> builder)
    {
        builder.ToTable("consignment_events");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.ConsignmentAgreementId).IsRequired();
        builder.Property(e => e.EventType).HasMaxLength(50).IsRequired();
        builder.Property(e => e.Description).HasMaxLength(500).IsRequired();
        builder.Property(e => e.MetadataJson).HasMaxLength(2000);

        builder.HasIndex(e => new { e.TenantId, e.ConsignmentAgreementId });
    }
}
