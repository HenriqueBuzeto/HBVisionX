using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CrmPlaybookStepConfiguration : IEntityTypeConfiguration<CrmPlaybookStep>
{
    public void Configure(EntityTypeBuilder<CrmPlaybookStep> builder)
    {
        builder.ToTable("crm_playbook_steps");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.PlaybookId)
            .IsRequired();

        builder.Property(x => x.Order)
            .IsRequired();

        builder.Property(x => x.DayOffset)
            .IsRequired();

        builder.Property(x => x.Type)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Description)
            .HasMaxLength(1000);

        builder.Property(x => x.MessageTemplate)
            .HasMaxLength(2000);

        builder.Property(x => x.UseNbaMessage)
            .IsRequired();

        builder.Property(x => x.Channel)
            .HasMaxLength(50);

        builder.Property(x => x.RequiresHumanAction)
            .IsRequired();

        builder.Property(x => x.AssignmentInstruction)
            .HasMaxLength(1000);

        builder.Property(x => x.ConditionExpression)
            .HasMaxLength(2000);

        builder.Property(x => x.IsActive)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt);

        builder.Property(x => x.CreatedBy);

        builder.Property(x => x.UpdatedBy);

        builder.Property(x => x.DeletedAt);

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.PlaybookId })
            .HasDatabaseName("ix_crm_playbook_steps_tenant_playbook");

        builder.HasIndex(x => new { x.TenantId, x.PlaybookId, x.Order })
            .HasDatabaseName("ix_crm_playbook_steps_tenant_playbook_order");

        // Relationships
        builder.HasOne(x => x.Playbook)
            .WithMany(x => x.Steps)
            .HasForeignKey(x => x.PlaybookId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
