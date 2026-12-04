using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums.OS;

namespace OticaSaas.Infrastructure.Persistence.Configurations.OS;

public class OpticalServiceOrderConfiguration : IEntityTypeConfiguration<OpticalServiceOrder>
{
    public void Configure(EntityTypeBuilder<OpticalServiceOrder> builder)
    {
        builder.HasKey(x => x.Id);
        
        builder.HasIndex(x => new { x.TenantId, x.BranchId });
        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.OrderNumber }).IsUnique();
        
        builder.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Quote).WithMany().HasForeignKey(x => x.QuoteId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.Sale).WithMany().HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.ClientSetNull);

        builder.Property(x => x.Status).HasConversion<string>();
        builder.Property(x => x.HoldPreviousStatus).HasConversion<string>();

        builder.OwnsOne(x => x.PrescriptionSnapshot, p =>
        {
            p.OwnsOne(r => r.RightEye, e =>
            {
                e.Property(v => v.Sphere).HasPrecision(6, 2);
                e.Property(v => v.Cylinder).HasPrecision(6, 2);
                e.Property(v => v.Addition).HasPrecision(6, 2);
                e.Property(v => v.PrismHorizontal).HasPrecision(6, 2);
                e.Property(v => v.PrismVertical).HasPrecision(6, 2);
                e.Property(v => v.PrismHorizontalBase).HasConversion<string>();
                e.Property(v => v.PrismVerticalBase).HasConversion<string>();
            });
            p.OwnsOne(r => r.LeftEye, e =>
            {
                e.Property(v => v.Sphere).HasPrecision(6, 2);
                e.Property(v => v.Cylinder).HasPrecision(6, 2);
                e.Property(v => v.Addition).HasPrecision(6, 2);
                e.Property(v => v.PrismHorizontal).HasPrecision(6, 2);
                e.Property(v => v.PrismVertical).HasPrecision(6, 2);
                e.Property(v => v.PrismHorizontalBase).HasConversion<string>();
                e.Property(v => v.PrismVerticalBase).HasConversion<string>();
            });
        });

        builder.OwnsOne(x => x.Measurements, m =>
        {
            m.Property(v => v.DnpRight).HasPrecision(6, 2);
            m.Property(v => v.DnpLeft).HasPrecision(6, 2);
            m.Property(v => v.PrescriptionBinocularPd).HasColumnName("measurements_binocular_pd").HasPrecision(6, 2);
            m.Ignore(v => v.CalculatedBinocularPd);
            m.Property(v => v.RightHeight).HasPrecision(6, 2);
            m.Property(v => v.LeftHeight).HasPrecision(6, 2);
            m.Property(v => v.NearPd).HasPrecision(6, 2);
        });
        
        builder.OwnsOne(x => x.Frame, f =>
        {
            f.Property(v => v.Source).HasConversion<string>();
            f.Property(v => v.MeasureA).HasPrecision(6, 2);
            f.Property(v => v.MeasureB).HasPrecision(6, 2);
            f.Property(v => v.Dbl).HasPrecision(6, 2);
            f.Property(v => v.Ed).HasPrecision(6, 2);
            f.Property(v => v.TempleLength).HasPrecision(6, 2);

            f.HasOne(v => v.Product).WithMany().HasForeignKey(v => v.ProductId).OnDelete(DeleteBehavior.SetNull);
            f.HasOne(v => v.ProductVariant).WithMany().HasForeignKey(v => v.ProductVariantId).OnDelete(DeleteBehavior.SetNull);
        });
        
        builder.OwnsOne(x => x.LabTracking, l =>
        {
            l.ToTable("service_order_lab_trackings");
            l.WithOwner().HasForeignKey("OpticalServiceOrderId");
            l.Property<Guid>("OpticalServiceOrderId").HasColumnName("id");
            l.HasOne(x => x.LabSupplier).WithMany().HasForeignKey(x => x.LabSupplierId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Property(x => x.GrossAmount).HasPrecision(12, 2);
        builder.Property(x => x.DiscountAmount).HasPrecision(12, 2);
        builder.Property(x => x.NetAmount).HasPrecision(12, 2);

        builder.Property(x => x.Version).IsConcurrencyToken();

        builder.HasMany(x => x.Items).WithOne(x => x.OpticalServiceOrder).HasForeignKey(x => x.OpticalServiceOrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Lenses).WithOne().HasForeignKey(x => x.OpticalServiceOrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Inspections).WithOne().HasForeignKey(x => x.OpticalServiceOrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Remakes).WithOne().HasForeignKey(x => x.OpticalServiceOrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.EventLogs).WithOne().HasForeignKey(x => x.OpticalServiceOrderId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class ServiceOrderItemConfiguration : IEntityTypeConfiguration<ServiceOrderItem>
{
    public void Configure(EntityTypeBuilder<ServiceOrderItem> builder)
    {
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.TenantId, x.OpticalServiceOrderId });
        builder.Property(x => x.DescriptionSnapshot).HasColumnName("description");
        builder.Property(x => x.ItemType).HasConversion<string>();
        builder.Property(x => x.EyeSide).HasConversion<string>();

        builder.Property(x => x.Quantity).HasPrecision(12, 4);
        builder.Property(x => x.GrossUnitPrice).HasPrecision(12, 2);
        builder.Property(x => x.ItemDiscountAmount).HasPrecision(12, 2);
        builder.Property(x => x.AllocatedOrderDiscountAmount).HasPrecision(12, 2);
        builder.Property(x => x.NetUnitPrice).HasPrecision(12, 2);
        builder.Property(x => x.NetLineTotal).HasPrecision(12, 2);
        builder.Property(x => x.AgreementDiscountAmount).HasPrecision(12, 2);

        builder.Property(x => x.Version).IsConcurrencyToken();

        builder.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.VariantId).OnDelete(DeleteBehavior.SetNull);
    }
}

public class OpticalServiceOrderSequenceConfiguration : IEntityTypeConfiguration<OpticalServiceOrderSequence>
{
    public void Configure(EntityTypeBuilder<OpticalServiceOrderSequence> builder)
    {
        builder.HasKey(x => new { x.TenantId, x.BranchId, x.Year });
    }
}

public class ServiceOrderLensSpecificationConfiguration : IEntityTypeConfiguration<ServiceOrderLensSpecification>
{
    public void Configure(EntityTypeBuilder<ServiceOrderLensSpecification> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Eye).HasConversion<string>();
        builder.Property(x => x.Diameter).HasPrecision(6, 2);
        
        builder.HasIndex(x => new { x.OpticalServiceOrderId, x.Eye }).IsUnique();
        
        builder.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.ProductVariant).WithMany().HasForeignKey(x => x.ProductVariantId).OnDelete(DeleteBehavior.SetNull);
    }
}

public class ServiceOrderInspectionConfiguration : IEntityTypeConfiguration<ServiceOrderInspection>
{
    public void Configure(EntityTypeBuilder<ServiceOrderInspection> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Outcome).HasConversion<string>();

        builder.HasIndex(x => new { x.OpticalServiceOrderId, x.AttemptNumber }).IsUnique();
        
        builder.OwnsOne(x => x.RightEye, e =>
        {
            e.Property(v => v.Sphere).HasPrecision(6, 2);
            e.Property(v => v.Cylinder).HasPrecision(6, 2);
            e.Property(v => v.Addition).HasPrecision(6, 2);
        });
        builder.OwnsOne(x => x.LeftEye, e =>
        {
            e.Property(v => v.Sphere).HasPrecision(6, 2);
            e.Property(v => v.Cylinder).HasPrecision(6, 2);
            e.Property(v => v.Addition).HasPrecision(6, 2);
        });
        
        builder.Property(x => x.RightDnp).HasPrecision(6, 2);
        builder.Property(x => x.LeftDnp).HasPrecision(6, 2);
        builder.Property(x => x.RightHeight).HasPrecision(6, 2);
        builder.Property(x => x.LeftHeight).HasPrecision(6, 2);
        builder.Ignore(x => x.Notes);
    }
}

public class ServiceOrderRemakeConfiguration : IEntityTypeConfiguration<ServiceOrderRemake>
{
    private static RemakeResponsibleParty ParseResponsibleParty(string v)
    {
        if (string.Equals(v, "STORE_OPTICAL", StringComparison.OrdinalIgnoreCase)) return RemakeResponsibleParty.STORE;
        return Enum.TryParse<RemakeResponsibleParty>(v, true, out var parsed) ? parsed : RemakeResponsibleParty.STORE;
    }

    public void Configure(EntityTypeBuilder<ServiceOrderRemake> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ResponsibleParty)
            .HasConversion(
                v => v.ToString(),
                v => ParseResponsibleParty(v)
            );
        builder.Property(x => x.AdditionalCost).HasPrecision(12, 2);
        builder.Ignore(x => x.Sequence);
        builder.Ignore(x => x.InspectionId);
        builder.Ignore(x => x.CostAssignedTo);
        builder.Ignore(x => x.Notes);
    }
}

public class ServiceOrderEventLogConfiguration : IEntityTypeConfiguration<ServiceOrderEventLog>
{
    private static ServiceOrderStatus ParseStatus(string v)
    {
        return Enum.TryParse<ServiceOrderStatus>(v, true, out var parsed) ? parsed : ServiceOrderStatus.DRAFT;
    }

    public void Configure(EntityTypeBuilder<ServiceOrderEventLog> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.EventType)
            .HasColumnName("event_type")
            .IsRequired();
        builder.Ignore(x => x.FromStatus);
        builder.Ignore(x => x.ToStatus);
        builder.Property(x => x.Reason).HasColumnName("details");
        builder.HasIndex(x => new { x.OpticalServiceOrderId, x.OccurredAt });
        builder.Property(x => x.MetadataJson).HasColumnType("jsonb");
    }
}
