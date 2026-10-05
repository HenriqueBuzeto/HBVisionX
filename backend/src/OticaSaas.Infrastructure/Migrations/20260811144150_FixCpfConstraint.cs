using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixCpfConstraint : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_customers_cpf_cnpj_digits",
                table: "customers");

            migrationBuilder.AddCheckConstraint(
                name: "ck_customers_cpf_cnpj_digits",
                table: "customers",
                sql: "\"cpf\" IS NULL OR \"cpf\" ~ '^[0-9]{11}$' OR \"cpf\" ~ '^[0-9]{14}$' OR \"cpf\" LIKE 'v1:%'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_customers_cpf_cnpj_digits",
                table: "customers");

            migrationBuilder.AddCheckConstraint(
                name: "ck_customers_cpf_cnpj_digits",
                table: "customers",
                sql: "\"cpf\" IS NULL OR \"cpf\" ~ '^\\\\d{11}$' OR \"cpf\" ~ '^\\\\d{14}$' OR \"cpf\" LIKE 'v1:%'");
        }
    }
}
