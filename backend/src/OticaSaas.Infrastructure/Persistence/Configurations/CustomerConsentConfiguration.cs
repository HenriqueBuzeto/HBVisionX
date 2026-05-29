using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CustomerConsentConfiguration : IEntityTypeConfiguration<CustomerConsent>
{
    public void Configure(EntityTypeBuilder<CustomerConsent> builder)
    {
        builder.ToTable("customer_consent");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId).IsRequired();
        builder.Property(x => x.CustomerId).IsRequired();

        // Consent flags
        builder.Property(x => x.AcceptsWhatsapp).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.AcceptsEmail).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.AcceptsSms).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.AcceptsMarketing).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.AcceptsPostSaleTransactional).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.OptOutGeneral).IsRequired().HasDefaultValue(false);

        // Consent metadata
        builder.Property(x => x.ConsentSource).IsRequired().HasMaxLength(50);
        builder.Property(x => x.ConsentDate).IsRequired();
        builder.Property(x => x.ConsentIpAddress).HasMaxLength(45);
        builder.Property(x => x.ConsentUserAgent).HasMaxLength(500);

        // Timestamps
        builder.Property(x => x.CreatedAt).IsRequired().HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt);
        builder.Property(x => x.UpdatedBy);

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.CustomerId }).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.OptOutGeneral });
        builder.HasIndex(x => new { x.TenantId, x.AcceptsMarketing });
        builder.HasIndex(x => new { x.TenantId, x.AcceptsPostSaleTransactional });

        // Relationships
        builder.HasOne(x => x.Tenant)
            .WithMany()
            .HasForeignKey(x => x.TenantId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
