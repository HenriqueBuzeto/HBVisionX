using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("tenants");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Name)
            .IsRequired();

        builder.Property(x => x.Status)
            .IsRequired()
            .HasDefaultValue("active");

        builder.Property(x => x.CnpjRoot)
            .HasMaxLength(8);

        builder.Property(x => x.BillingEmail)
            .HasMaxLength(250);

        builder.Property(x => x.DomainSlug)
            .HasMaxLength(80);

        builder.Property(x => x.InternalEmailDomain)
            .HasMaxLength(160);

        builder.Property(x => x.PlanCode)
            .HasMaxLength(30);

        builder.Property(x => x.SubscriptionStatus)
            .IsRequired()
            .HasMaxLength(30)
            .HasDefaultValue("trialing");

        builder.HasIndex(x => x.CnpjRoot)
            .HasDatabaseName("ux_tenants_cnpj_root")
            .IsUnique()
            .HasFilter("\"cnpj_root\" IS NOT NULL");

        builder.HasIndex(x => x.DomainSlug)
            .HasDatabaseName("ux_tenants_domain_slug")
            .IsUnique()
            .HasFilter("\"domain_slug\" IS NOT NULL");

        builder.Property(x => x.GracePeriodDays)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.PilotTenantStatus)
            .IsRequired()
            .HasMaxLength(50)
            .HasDefaultValue("PendingConfiguration");

        builder.Property(x => x.AccessRestrictionMode)
            .HasMaxLength(50);

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .HasDefaultValueSql("now()");
    }
}
