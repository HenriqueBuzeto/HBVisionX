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

        builder.Property(x => x.ConsentDate).IsRequired();

        builder.Property(x => x.ConsentSource).IsRequired().HasMaxLength(50);
        builder.Property(x => x.ConsentIpAddress).HasMaxLength(45);
        builder.Property(x => x.ConsentUserAgent).HasMaxLength(500);

        builder.Property(x => x.CreatedAt).IsRequired().HasDefaultValueSql("now()");

        // Indexes (removed unique index on CustomerId)
        builder.HasIndex(x => new { x.TenantId, x.CustomerId });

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
