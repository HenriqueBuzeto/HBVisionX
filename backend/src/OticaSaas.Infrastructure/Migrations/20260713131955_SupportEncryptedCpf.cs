using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SupportEncryptedCpf : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE customers DROP CONSTRAINT IF EXISTS ck_customers_cpf_cnpj_digits;");
            migrationBuilder.Sql("ALTER TABLE customers DROP CONSTRAINT IF EXISTS ck_customers_cpf_11_digits;");

            migrationBuilder.AlterColumn<string>(
                name: "cpf",
                table: "customers",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(14)",
                oldMaxLength: 14,
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_customers_cpf_cnpj_digits",
                table: "customers",
                sql: "\"cpf\" IS NULL OR \"cpf\" ~ '^\\\\d{11}$' OR \"cpf\" ~ '^\\\\d{14}$' OR \"cpf\" LIKE 'v1:%'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE customers DROP CONSTRAINT IF EXISTS ck_customers_cpf_cnpj_digits;");

            migrationBuilder.AlterColumn<string>(
                name: "cpf",
                table: "customers",
                type: "character varying(14)",
                maxLength: 14,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_customers_cpf_cnpj_digits",
                table: "customers",
                sql: "\"cpf\" IS NULL OR \"cpf\" ~ '^\\\\d{11}$' OR \"cpf\" ~ '^\\\\d{14}$'");
        }
    }
}
