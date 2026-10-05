using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanyProfileOnboardingPhase1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS company_legal_responsibles CASCADE;
DROP TABLE IF EXISTS company_addresses CASCADE;
DROP TABLE IF EXISTS company_profiles CASCADE;
");

            migrationBuilder.CreateTable(
                name: "company_profiles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    cnpj = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: false),
                    cnpj_root = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    razao_social = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    nome_fantasia = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    inscricao_estadual = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    inscricao_municipal = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    regime_tributario = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    cnae_principal = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    email_fiscal = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    email_financeiro = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    telefone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    whatsapp = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_company_profiles", x => x.id);
                    table.CheckConstraint("ck_company_profiles_cnpj_digits", "\"cnpj\" ~ '^[0-9]{14}$'");
                    table.CheckConstraint("ck_company_profiles_cnpj_root_digits", "\"cnpj_root\" ~ '^[0-9]{8}$'");
                    table.CheckConstraint("ck_company_profiles_cnpj_root_matches", "\"cnpj_root\" = substring(\"cnpj\" from 1 for 8)");
                    table.ForeignKey(
                        name: "FK_company_profiles_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "company_addresses",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    company_profile_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cep = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    rua = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    numero = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    complemento = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    bairro = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    cidade = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    estado = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                    pais = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_company_addresses", x => x.id);
                    table.ForeignKey(
                        name: "FK_company_addresses_company_profiles_company_profile_id",
                        column: x => x.company_profile_id,
                        principalTable: "company_profiles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "company_legal_responsibles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    company_profile_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    cpf = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    email = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    telefone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    cargo = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_company_legal_responsibles", x => x.id);
                    table.CheckConstraint("ck_company_legal_responsibles_cpf_digits", "\"cpf\" IS NULL OR \"cpf\" ~ '^[0-9]{11}$'");
                    table.ForeignKey(
                        name: "FK_company_legal_responsibles_company_profiles_company_profile~",
                        column: x => x.company_profile_id,
                        principalTable: "company_profiles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ux_company_addresses_company_profile_id",
                table: "company_addresses",
                column: "company_profile_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_company_legal_responsibles_company_profile_id",
                table: "company_legal_responsibles",
                column: "company_profile_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_company_profiles_cnpj",
                table: "company_profiles",
                column: "cnpj",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_company_profiles_cnpj_root",
                table: "company_profiles",
                column: "cnpj_root",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_company_profiles_tenant_id",
                table: "company_profiles",
                column: "tenant_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "company_addresses");

            migrationBuilder.DropTable(
                name: "company_legal_responsibles");

            migrationBuilder.DropTable(
                name: "company_profiles");
        }
    }
}
