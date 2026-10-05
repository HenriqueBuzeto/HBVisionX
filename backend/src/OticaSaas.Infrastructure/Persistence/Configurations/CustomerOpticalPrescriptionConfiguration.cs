using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class CustomerOpticalPrescriptionConfiguration : IEntityTypeConfiguration<CustomerOpticalPrescription>
{
    public void Configure(EntityTypeBuilder<CustomerOpticalPrescription> builder)
    {
        builder.ToTable("customer_optical_prescriptions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.TenantId).IsRequired();
        builder.Property(x => x.CustomerId).IsRequired();
        builder.Property(x => x.PrescriberName).HasMaxLength(255);
        builder.Property(x => x.PrescriberRegistration).HasMaxLength(100);
        builder.Property(x => x.Notes).HasColumnType("text");

        builder.OwnsOne(x => x.RightEye, e =>
        {
            e.Property(p => p.Sphere).HasColumnName("right_sphere").HasPrecision(5, 2);
            e.Property(p => p.Cylinder).HasColumnName("right_cylinder").HasPrecision(5, 2);
            e.Property(p => p.Axis).HasColumnName("right_axis");
            e.Property(p => p.Addition).HasColumnName("right_addition").HasPrecision(5, 2);
            e.Property(p => p.PrismHorizontal).HasColumnName("right_prism_horizontal").HasPrecision(5, 2);
            e.Property(p => p.PrismHorizontalBase).HasColumnName("right_prism_horizontal_base").HasMaxLength(20).HasConversion<string>();
            e.Property(p => p.PrismVertical).HasColumnName("right_prism_vertical").HasPrecision(5, 2);
            e.Property(p => p.PrismVerticalBase).HasColumnName("right_prism_vertical_base").HasMaxLength(20).HasConversion<string>();
        });

        builder.OwnsOne(x => x.LeftEye, e =>
        {
            e.Property(p => p.Sphere).HasColumnName("left_sphere").HasPrecision(5, 2);
            e.Property(p => p.Cylinder).HasColumnName("left_cylinder").HasPrecision(5, 2);
            e.Property(p => p.Axis).HasColumnName("left_axis");
            e.Property(p => p.Addition).HasColumnName("left_addition").HasPrecision(5, 2);
            e.Property(p => p.PrismHorizontal).HasColumnName("left_prism_horizontal").HasPrecision(5, 2);
            e.Property(p => p.PrismHorizontalBase).HasColumnName("left_prism_horizontal_base").HasMaxLength(20).HasConversion<string>();
            e.Property(p => p.PrismVertical).HasColumnName("left_prism_vertical").HasPrecision(5, 2);
            e.Property(p => p.PrismVerticalBase).HasColumnName("left_prism_vertical_base").HasMaxLength(20).HasConversion<string>();
        });

        builder.HasQueryFilter(x => x.DeletedAt == null);

        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
