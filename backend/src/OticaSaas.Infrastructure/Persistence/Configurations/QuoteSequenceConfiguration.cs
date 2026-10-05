using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class QuoteSequenceConfiguration : IEntityTypeConfiguration<QuoteSequence>
{
    public void Configure(EntityTypeBuilder<QuoteSequence> builder)
    {
        builder.ToTable("quote_sequences");

        builder.HasKey(x => new { x.TenantId, x.BranchId, x.Year });

        builder.Property(x => x.CurrentValue).IsRequired();
    }
}
