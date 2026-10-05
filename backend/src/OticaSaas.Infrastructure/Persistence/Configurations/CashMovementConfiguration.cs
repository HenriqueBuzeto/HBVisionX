using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class CashMovementConfiguration : IEntityTypeConfiguration<CashMovement>
{
    public void Configure(EntityTypeBuilder<CashMovement> builder)
    {
        builder.ToTable("cash_movements", t =>
        {
            t.HasCheckConstraint(
                "ck_cash_movements_type",
                "\"type\" IN ('in', 'out', 'adjustment', 'opening', 'closing')");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Type)
            .IsRequired();

        builder.Property(x => x.Amount)
            .HasPrecision(12, 2);

        builder.Property(x => x.Category)
            .IsRequired()
            .HasMaxLength(20)
            .HasDefaultValue("cash");

        builder.Property(x => x.TerminalId)
            .IsRequired(false);

        builder.Property(x => x.CorrelationId)
            .IsRequired(false);

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.CashSessionId, x.CreatedAt })
            .HasDatabaseName("ix_cash_movements_tenant_session_created_at");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.CreatedAt })
            .HasDatabaseName("ix_cash_movements_tenant_branch_created_at");

        builder.HasOne(x => x.CashSession)
            .WithMany(x => x.Movements)
            .HasForeignKey(x => x.CashSessionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
