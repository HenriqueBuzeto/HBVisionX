using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class DiscountApprovalLogConfiguration : IEntityTypeConfiguration<DiscountApprovalLog>
{
    public void Configure(EntityTypeBuilder<DiscountApprovalLog> builder)
    {
        builder.ToTable("discount_approval_logs");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.BranchId)
            .IsRequired(false);

        builder.Property(x => x.SaleId)
            .IsRequired(false);

        builder.Property(x => x.DiscountTableRuleId)
            .IsRequired(false);

        builder.Property(x => x.DiscountTableId)
            .IsRequired(false);

        builder.Property(x => x.ApprovedByUserId)
            .IsRequired(false);

        builder.Property(x => x.ApprovalReason)
            .HasMaxLength(500)
            .IsRequired(false);

        builder.Property(x => x.Approved)
            .IsRequired();

        builder.Property(x => x.ApprovedAt)
            .IsRequired();

        builder.Property(x => x.RejectionReason)
            .HasMaxLength(500)
            .IsRequired(false);

        builder.Property(x => x.DiscountAmount)
            .IsRequired(false);

        builder.Property(x => x.DiscountType)
            .HasMaxLength(50)
            .IsRequired(false);

        builder.Property(x => x.RequestedByUserId)
            .IsRequired(false);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false);

        builder.Property(x => x.CreatedBy)
            .IsRequired(false);

        builder.Property(x => x.UpdatedBy)
            .IsRequired(false);

        builder.Property(x => x.DeletedAt)
            .IsRequired(false);

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.CreatedAt })
            .HasDatabaseName("ix_discount_approval_logs_tenant_created");

        builder.HasIndex(x => x.SaleId)
            .HasDatabaseName("ix_discount_approval_logs_sale_id");

        builder.HasIndex(x => x.ApprovedByUserId)
            .HasDatabaseName("ix_discount_approval_logs_approved_by");

        builder.HasIndex(x => x.RequestedByUserId)
            .HasDatabaseName("ix_discount_approval_logs_requested_by");

        builder.HasIndex(x => new { x.TenantId, x.DeletedAt })
            .HasDatabaseName("ix_discount_approval_logs_tenant_deleted");

        // Navigation properties
        builder.HasOne(x => x.ApprovedByUser)
            .WithMany()
            .HasForeignKey(x => x.ApprovedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.RequestedByUser)
            .WithMany()
            .HasForeignKey(x => x.RequestedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.Sale)
            .WithMany()
            .HasForeignKey(x => x.SaleId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.DiscountTableRule)
            .WithMany()
            .HasForeignKey(x => x.DiscountTableRuleId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.DiscountTable)
            .WithMany()
            .HasForeignKey(x => x.DiscountTableId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
