using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueIndexesForCpfAndUserEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX IF NOT EXISTS ux_customers_tenant_cpf ON customers (\"TenantId\", \"Cpf\") WHERE \"Cpf\" IS NOT NULL;");

            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX IF NOT EXISTS ux_users_tenant_email_lower ON users (\"TenantId\", lower(\"Email\")) WHERE \"DeletedAt\" IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS ux_users_tenant_email_lower;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS ux_customers_tenant_cpf;");
        }
    }
}
