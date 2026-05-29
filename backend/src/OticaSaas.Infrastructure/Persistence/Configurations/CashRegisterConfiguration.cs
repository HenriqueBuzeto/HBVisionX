using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class CashRegisterConfiguration : IEntityTypeConfiguration<CashRegister>
{
    public void Configure(EntityTypeBuilder<CashRegister> b)
    {
        b.ToTable("cash_registers");

        b.HasKey(x => x.Id).HasName("pk_cash_registers");
        b.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        b.Property(x => x.Code).HasColumnType("text").IsRequired();
        b.Property(x => x.Name).HasColumnType("text").IsRequired();
        b.Property(x => x.Status).HasColumnType("text").IsRequired().HasDefaultValue("active");

        b.HasIndex(x => new { x.TenantId, x.BranchId }).HasDatabaseName("ix_cash_registers_tenant_id_branch_id");

        b.HasIndex(x => new { x.TenantId, x.BranchId, x.Code })
            .IsUnique()
            .HasDatabaseName("ux_cash_registers_tenant_id_branch_id_code_active")
            .HasFilter("deleted_at IS NULL");

        b.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .HasConstraintName("fk_cash_registers_branches_branch_id")
            .OnDelete(DeleteBehavior.Restrict);

        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_cash_registers_status_valid", "status IN ('active','inactive')");
        });
    }
}
