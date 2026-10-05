using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class QuoteEventLogConfiguration : IEntityTypeConfiguration<QuoteEventLog>
{
    public void Configure(EntityTypeBuilder<QuoteEventLog> builder)
    {
        builder.ToTable("quote_event_logs");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.EventType).HasConversion<string>().IsRequired().HasMaxLength(50);
        builder.Property(x => x.FromStatus).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.ToStatus).HasConversion<string>().HasMaxLength(50);

        builder.Property(x => x.Metadata).HasColumnType("jsonb");

        // Immutable append-only pattern indices
        builder.HasIndex(x => new { x.QuoteId, x.OccurredAt }).HasDatabaseName("ix_quote_event_logs_quote_occurred");
    }
}
