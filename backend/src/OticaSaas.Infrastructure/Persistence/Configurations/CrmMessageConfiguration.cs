using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CrmMessageConfiguration : IEntityTypeConfiguration<CrmMessage>
{
    public void Configure(EntityTypeBuilder<CrmMessage> builder)
    {
        builder.ToTable("crm_messages");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.ConversationId)
            .IsRequired();

        builder.Property(x => x.CustomerId)
            .IsRequired();

        builder.Property(x => x.Direction)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Channel)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Content)
            .IsRequired()
            .HasMaxLength(5000);

        builder.Property(x => x.ExternalMessageId)
            .HasMaxLength(255);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.ErrorMessage)
            .HasMaxLength(500);

        builder.Property(x => x.Classification)
            .HasMaxLength(50);

        builder.Property(x => x.ClassificationConfidence)
            .HasColumnType("decimal(5,4)");

        builder.Property(x => x.SentAt)
            .IsRequired();

        builder.Property(x => x.DeliveredAt);

        builder.Property(x => x.ReadAt);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.ConversationId })
            .HasDatabaseName("ix_crm_messages_tenant_conversation");

        builder.HasIndex(x => new { x.TenantId, x.CustomerId })
            .HasDatabaseName("ix_crm_messages_tenant_customer");

        builder.HasIndex(x => new { x.TenantId, x.ExternalMessageId })
            .HasDatabaseName("ix_crm_messages_tenant_external_id");

        builder.HasIndex(x => new { x.TenantId, x.SentAt })
            .HasDatabaseName("ix_crm_messages_tenant_sent_at");

        // Relationships
        builder.HasOne(x => x.Conversation)
            .WithMany(x => x.Messages)
            .HasForeignKey(x => x.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SentByUser)
            .WithMany()
            .HasForeignKey(x => x.SentByUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
