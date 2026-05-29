using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class PaymentWebhookEventConfiguration : IEntityTypeConfiguration<PaymentWebhookEvent>
{
    public void Configure(EntityTypeBuilder<PaymentWebhookEvent> builder)
    {
        builder.ToTable("payment_webhook_events");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Provider)
            .IsRequired()
            .HasDefaultValue("asaas")
            .HasMaxLength(30);

        builder.Property(x => x.EventId)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(x => x.Payload)
            .IsRequired()
            .HasColumnType("jsonb");

        builder.Property(x => x.ReceivedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.ProcessingError)
            .HasMaxLength(500);

        builder.HasIndex(x => new { x.Provider, x.EventId })
            .HasDatabaseName("ux_payment_webhook_events_provider_event_id")
            .IsUnique();

        builder.HasIndex(x => new { x.Provider, x.ReceivedAt })
            .HasDatabaseName("ix_payment_webhook_events_provider_received_at_desc");
    }
}
