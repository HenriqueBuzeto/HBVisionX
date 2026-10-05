using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class CashSessionConfiguration : IEntityTypeConfiguration<CashSession>
{
    public void Configure(EntityTypeBuilder<CashSession> builder)
    {
        builder.ToTable("cash_sessions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Status)
            .IsRequired();

        builder.Property(x => x.CashId)
            .IsRequired();

        builder.Property(x => x.CashLabel);

        builder.Property(x => x.OperatorUserId);

        builder.Property(x => x.OperatorName);

        builder.Property(x => x.Shift);

        builder.Property(x => x.InitialByMethodCents)
            .HasColumnType("jsonb")
            .HasConversion(
                v => v == null ? null : System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                v => v == null ? null : System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, long>>(v, (System.Text.Json.JsonSerializerOptions?)null));

        builder.Property(x => x.OpenedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.OpeningAmount)
            .HasPrecision(12, 2)
            .HasDefaultValue(0m);

        builder.Property(x => x.ClosingAmount)
            .HasPrecision(12, 2);

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.Status })
            .HasDatabaseName("ix_cash_sessions_tenant_branch_status");

        builder.HasIndex(x => new { x.TenantId, x.OpenedAt })
            .HasDatabaseName("ix_cash_sessions_tenant_opened_at_desc");

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
