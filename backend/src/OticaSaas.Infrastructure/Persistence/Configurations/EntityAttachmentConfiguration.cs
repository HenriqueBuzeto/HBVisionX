using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class EntityAttachmentConfiguration : IEntityTypeConfiguration<EntityAttachment>
{
    public void Configure(EntityTypeBuilder<EntityAttachment> builder)
    {
        builder.ToTable("entity_attachments");

        builder.HasKey(x => new { x.TenantId, x.AttachmentId, x.EntityType, x.EntityId });

        builder.Property(x => x.EntityType)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.HasOne(x => x.Attachment)
            .WithMany()
            .HasForeignKey(x => x.AttachmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.EntityType, x.EntityId })
            .HasDatabaseName("ix_entity_attachments_entity");

        builder.HasIndex(x => new { x.TenantId, x.AttachmentId })
            .HasDatabaseName("ix_entity_attachments_attachment");
    }
}
