using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class ProfilePermissionConfiguration : IEntityTypeConfiguration<ProfilePermission>
{
    public void Configure(EntityTypeBuilder<ProfilePermission> builder)
    {
        builder.ToTable("profile_permissions");

        builder.HasKey(x => new { x.TenantId, x.ProfileId, x.PermissionId });

        builder.Property(x => x.AccessMode)
            .IsRequired()
            .HasDefaultValue("allow");

        builder.Property(x => x.LimitPayload)
            .HasColumnType("jsonb");

        builder.HasOne(x => x.Profile)
            .WithMany(x => x.ProfilePermissions)
            .HasForeignKey(x => x.ProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Permission)
            .WithMany(x => x.ProfilePermissions)
            .HasForeignKey(x => x.PermissionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.ProfileId })
            .HasDatabaseName("ix_profile_permissions_profile");

        builder.HasIndex(x => new { x.TenantId, x.PermissionId })
            .HasDatabaseName("ix_profile_permissions_permission");
    }
}
