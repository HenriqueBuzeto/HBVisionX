using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users", t =>
        {
            t.HasCheckConstraint("ck_users_email_trimmed", "\"email\" = btrim(\"email\")");
            t.HasCheckConstraint("ck_users_secondary_email_trimmed", "\"secondary_email\" IS NULL OR \"secondary_email\" = btrim(\"secondary_email\")");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Email).IsRequired();
        builder.Property(x => x.Name).IsRequired();
        builder.Property(x => x.FirstName).HasMaxLength(80);
        builder.Property(x => x.LastName).HasMaxLength(160);
        builder.Property(x => x.SecondaryEmail).HasMaxLength(250);
        builder.Property(x => x.PasswordHash).IsRequired();
        builder.Property(x => x.MustChangePassword)
            .HasColumnName("must_change_password")
            .HasDefaultValue(false);
        builder.Property(x => x.Status).IsRequired().HasDefaultValue("active");

        builder.Property(x => x.IsPdvUser)
            .HasDefaultValue(true);

        builder.Property(x => x.IsBackofficeUser)
            .HasDefaultValue(true);

        builder.Property(x => x.IsLocked)
            .HasDefaultValue(false);

        builder.Property(x => x.InvalidLoginAttempts)
            .HasDefaultValue(0);

        builder.Property(x => x.MfaEnabled)
            .HasDefaultValue(false);

        builder.Property(x => x.IsTenantDirector)
            .HasDefaultValue(false);

        builder.Property(x => x.AuthRevision)
            .HasDefaultValue(1);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_users_tenant_id");

        builder.HasIndex(x => new { x.TenantId, x.IsTenantDirector })
            .HasDatabaseName("ix_users_tenant_director");

        builder.HasIndex(x => new { x.TenantId, x.Status })
            .HasDatabaseName("ix_users_tenant_status");


        builder.HasIndex(x => new { x.TenantId, x.IsLocked })
            .HasDatabaseName("ix_users_tenant_locked");

        // IMPORTANT:
        // EF Core does not model expression indexes like lower(email) cleanly via Fluent API.
        // Keep this model constraint in migration manually:
        // CREATE UNIQUE INDEX ux_users_tenant_email_lower ON users (tenant_id, lower(email));
        // CREATE UNIQUE INDEX ux_users_tenant_username_lower ON users (tenant_id, lower(username)) WHERE username IS NOT NULL;
    }
}
