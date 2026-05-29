using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CrmMessageTemplateConfiguration : IEntityTypeConfiguration<CrmMessageTemplate>
{
    public void Configure(EntityTypeBuilder<CrmMessageTemplate> builder)
    {
        builder.ToTable("crm_message_templates");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Description)
            .HasMaxLength(500);

        builder.Property(x => x.Channel)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Subject)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Body)
            .IsRequired();

        builder.Property(x => x.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(x => x.Tags)
            .HasMaxLength(500);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false);

        builder.Property(x => x.DeletedAt)
            .IsRequired(false);

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.Channel, x.IsActive })
            .HasDatabaseName("ix_crm_message_templates_tenant_channel_active");

        builder.HasIndex(x => new { x.TenantId, x.Tags })
            .HasDatabaseName("ix_crm_message_templates_tenant_tags");

        builder.HasIndex(x => x.DeletedAt)
            .HasDatabaseName("ix_crm_message_templates_deleted_at");
    }
}
