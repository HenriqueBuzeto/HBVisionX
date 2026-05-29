using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CrmConversationConfiguration : IEntityTypeConfiguration<CrmConversation>
{
    public void Configure(EntityTypeBuilder<CrmConversation> builder)
    {
        builder.ToTable("crm_conversations");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.CustomerId)
            .IsRequired();

        builder.Property(x => x.Channel)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.PhoneNumber)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Priority)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Classification)
            .HasMaxLength(50);

        builder.Property(x => x.EstimatedValue)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt);

        builder.Property(x => x.ClosedAt);

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.CustomerId })
            .HasDatabaseName("ix_crm_conversations_tenant_customer");

        builder.HasIndex(x => new { x.TenantId, x.Status })
            .HasDatabaseName("ix_crm_conversations_tenant_status");

        builder.HasIndex(x => new { x.TenantId, x.PhoneNumber })
            .HasDatabaseName("ix_crm_conversations_tenant_phone");

        builder.HasIndex(x => new { x.TenantId, x.LastActivityAt })
            .HasDatabaseName("ix_crm_conversations_tenant_last_activity");

        builder.HasIndex(x => new { x.TenantId, x.CreatedAt })
            .HasDatabaseName("ix_crm_conversations_tenant_created_at");

        // Relationships
        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.AssignedToUser)
            .WithMany()
            .HasForeignKey(x => x.AssignedToUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
