using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class PurchaseOrderSequenceConfiguration : IEntityTypeConfiguration<PurchaseOrderSequence>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderSequence> builder)
    {
        builder.ToTable("purchase_order_sequences");

        builder.HasKey(x => new { x.TenantId, x.BranchId, x.Year });
    }
}
