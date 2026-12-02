using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261130134000_P0StaffMfa")]
public sealed class P0StaffMfa : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        CREATE TABLE staff_mfa_credentials (
            tenant_id uuid NOT NULL, user_id uuid NOT NULL,
            encrypted_secret text NOT NULL, enrolled_at timestamptz NOT NULL,
            confirmed_at timestamptz NULL, challenge_hash text NULL UNIQUE,
            challenge_expires_at timestamptz NULL, failed_attempts integer NOT NULL DEFAULT 0,
            locked_until timestamptz NULL, last_used_step bigint NOT NULL DEFAULT -1,
            PRIMARY KEY (tenant_id, user_id),
            FOREIGN KEY (tenant_id, user_id) REFERENCES users (tenant_id, id) ON DELETE RESTRICT
        );
        CREATE UNIQUE INDEX ux_staff_refresh_identity ON refresh_tokens (tenant_id, user_id, id);
        CREATE TABLE staff_mfa_sessions (
            tenant_id uuid NOT NULL, user_id uuid NOT NULL, refresh_token_id uuid NOT NULL,
            PRIMARY KEY (tenant_id, user_id, refresh_token_id),
            FOREIGN KEY (tenant_id, user_id) REFERENCES staff_mfa_credentials (tenant_id, user_id) ON DELETE RESTRICT,
            FOREIGN KEY (tenant_id, user_id, refresh_token_id) REFERENCES refresh_tokens (tenant_id, user_id, id) ON DELETE CASCADE
        );
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        DO $$ BEGIN
            IF EXISTS (SELECT 1 FROM staff_mfa_credentials WHERE confirmed_at IS NOT NULL) THEN
                RAISE EXCEPTION 'Cannot remove confirmed MFA credentials. Secure recovery migration required.';
            END IF;
        END $$;
        DROP TABLE staff_mfa_sessions;
        DROP INDEX ux_staff_refresh_identity;
        DROP TABLE staff_mfa_credentials;
        """);
}
