using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class PurchaseApprovalPolicyConfiguration : IEntityTypeConfiguration<PurchaseApprovalPolicy>
{
    public void Configure(EntityTypeBuilder<PurchaseApprovalPolicy> builder)
    {
        builder.ToTable("purchase_approval_policies");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.MinimumAmount).HasPrecision(18, 2);
        builder.Property(x => x.MaximumAmount).HasPrecision(18, 2);

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_purchase_approval_policies_tenant_id");
    }
}
