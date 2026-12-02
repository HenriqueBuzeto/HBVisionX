using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261130132000_P0RefreshCredentialHash")]
public sealed class P0RefreshCredentialHash : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // The legacy staff session table stored the credential itself. Hash it in
        // place without changing identifiers, validity dates or session history.
        migrationBuilder.Sql("""
            UPDATE refresh_tokens
            SET token_hash = 'sha256:' || encode(sha256(convert_to(token_hash, 'UTF8')), 'hex')
            WHERE token_hash NOT LIKE 'sha256:%';
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Intentional irreversible credential hardening. Never recover cleartext.
        // A rollback to old authentication code requires a fresh sign-in.
    }
}
