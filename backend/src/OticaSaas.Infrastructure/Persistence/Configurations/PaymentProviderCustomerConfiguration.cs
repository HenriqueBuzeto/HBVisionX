using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class PaymentProviderCustomerConfiguration : IEntityTypeConfiguration<PaymentProviderCustomer>
{
    public void Configure(EntityTypeBuilder<PaymentProviderCustomer> builder)
    {
        builder.ToTable("payment_provider_customers");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Provider)
            .IsRequired()
            .HasDefaultValue("asaas")
            .HasMaxLength(30);

        builder.Property(x => x.CustomerId)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ux_payment_provider_customers_tenant_id")
            .IsUnique();

        builder.HasIndex(x => new { x.Provider, x.CustomerId })
            .HasDatabaseName("ux_payment_provider_customers_provider_customer_id")
            .IsUnique();
    }
}
