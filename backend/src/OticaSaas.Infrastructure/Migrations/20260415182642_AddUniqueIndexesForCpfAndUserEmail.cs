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
            migrationBuilder.Sql(@"
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'customers' AND column_name = 'TenantId'
    ) THEN
        CREATE UNIQUE INDEX IF NOT EXISTS ux_customers_tenant_cpf ON customers (""TenantId"", ""Cpf"") WHERE ""Cpf"" IS NOT NULL;
    ELSE
        CREATE UNIQUE INDEX IF NOT EXISTS ux_customers_tenant_cpf ON customers (tenant_id, cpf) WHERE cpf IS NOT NULL;
    END IF;

    IF EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'users' AND column_name = 'TenantId'
    ) THEN
        CREATE UNIQUE INDEX IF NOT EXISTS ux_users_tenant_email_lower ON users (""TenantId"", lower(""Email"")) WHERE ""DeletedAt"" IS NULL;
    ELSE
        CREATE UNIQUE INDEX IF NOT EXISTS ux_users_tenant_email_lower ON users (tenant_id, lower(email)) WHERE deleted_at IS NULL;
    END IF;
END $$;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS ux_users_tenant_email_lower;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS ux_customers_tenant_cpf;");
        }
    }
}
