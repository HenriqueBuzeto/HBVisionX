using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEnterpriseSaaSPlatformDomain : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {

            migrationBuilder.AddColumn<Guid>(
                name: "branch_id",
                table: "subscription_invoices",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "legal_entity_id",
                table: "subscription_invoices",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "branch_subscription_id",
                table: "subscription_invoices",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "base_amount",
                table: "subscription_invoices",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0.00m);

            migrationBuilder.AddColumn<decimal>(
                name: "discount_percentage",
                table: "subscription_invoices",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0.00m);

            migrationBuilder.AddColumn<decimal>(
                name: "discount_amount",
                table: "subscription_invoices",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0.00m);

            migrationBuilder.AddColumn<decimal>(
                name: "final_amount",
                table: "subscription_invoices",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0.00m);

            migrationBuilder.AddColumn<string>(
                name: "plan_code_snapshot",
                table: "subscription_invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "legal_entity_cnpj_snapshot",
                table: "subscription_invoices",
                type: "character varying(14)",
                maxLength: 14,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "legal_entity_razao_social_snapshot",
                table: "subscription_invoices",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "branch_name_snapshot",
                table: "subscription_invoices",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "competence",
                table: "subscription_invoices",
                type: "character varying(7)",
                maxLength: 7,
                nullable: false,
                defaultValue: "2026-10");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "overdue_at",
                table: "subscription_invoices",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "provider_status",
                table: "subscription_invoices",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "payment_link_url",
                table: "subscription_invoices",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "boleto_url",
                table: "subscription_invoices",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pix_copy_paste",
                table: "subscription_invoices",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "past_due_at",
                table: "subscriptions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "suspended_at",
                table: "subscriptions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "reactivated_at",
                table: "subscriptions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "platform_customer_groups",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    contact_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    contact_email = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    contact_phone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "active"),
                    notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_platform_customer_groups", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "replenishment_policies",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    warehouse_id = table.Column<Guid>(type: "uuid", nullable: true),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_variant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    preferred_supplier_id = table.Column<Guid>(type: "uuid", nullable: true),
                    method = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "MIN_MAX"),
                    minimum_stock = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false, defaultValue: 0m),
                    maximum_stock = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false, defaultValue: 0m),
                    safety_stock = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false, defaultValue: 0m),
                    reorder_point = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false, defaultValue: 0m),
                    lead_time_days = table.Column<int>(type: "integer", nullable: false),
                    review_period_days = table.Column<int>(type: "integer", nullable: false),
                    min_lot_size = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false, defaultValue: 1m),
                    multiple_lot_size = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false, defaultValue: 1m),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_replenishment_policies", x => x.id);
                    table.ForeignKey(
                        name: "FK_replenishment_policies_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_replenishment_policies_product_variants_product_variant_id",
                        column: x => x.product_variant_id,
                        principalTable: "product_variants",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_replenishment_policies_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_replenishment_policies_suppliers_preferred_supplier_id",
                        column: x => x.preferred_supplier_id,
                        principalTable: "suppliers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_replenishment_policies_warehouses_warehouse_id",
                        column: x => x.warehouse_id,
                        principalTable: "warehouses",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "platform_legal_entities",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    customer_group_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cnpj = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: false),
                    razao_social = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    nome_fantasia = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    establishment_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "matriz"),
                    inscricao_estadual = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    inscricao_municipal = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    email_fiscal = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    email_financeiro = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    telefone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    logradouro = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    numero = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    complemento = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    bairro = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    cidade = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    estado = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                    cep = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_platform_legal_entities", x => x.id);
                    table.ForeignKey(
                        name: "FK_platform_legal_entities_platform_customer_groups_customer_g~",
                        column: x => x.customer_group_id,
                        principalTable: "platform_customer_groups",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "replenishment_decisions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_variant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    policy_id = table.Column<Guid>(type: "uuid", nullable: true),
                    suggestion_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    suggested_quantity = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    approved_quantity = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "PENDING"),
                    source_branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    supplier_id = table.Column<Guid>(type: "uuid", nullable: true),
                    generated_purchase_order_id = table.Column<Guid>(type: "uuid", nullable: true),
                    generated_stock_transfer_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    rejection_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    decided_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    decided_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    calculation_snapshot_json = table.Column<string>(type: "text", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_replenishment_decisions", x => x.id);
                    table.ForeignKey(
                        name: "FK_replenishment_decisions_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_replenishment_decisions_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_replenishment_decisions_replenishment_policies_policy_id",
                        column: x => x.policy_id,
                        principalTable: "replenishment_policies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_replenishment_decisions_suppliers_supplier_id",
                        column: x => x.supplier_id,
                        principalTable: "suppliers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "saas_contracts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    contract_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_group_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "draft"),
                    version = table.Column<int>(type: "integer", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: true),
                    billing_day = table.Column<int>(type: "integer", nullable: false),
                    terms_content = table.Column<string>(type: "text", nullable: false),
                    terms_hash_sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    accepted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    accepted_by_ip = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    accepted_by_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    accepted_by_cpf = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: true),
                    concurrency_token = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_saas_contracts", x => x.id);
                    table.ForeignKey(
                        name: "FK_saas_contracts_platform_customer_groups_customer_group_id",
                        column: x => x.customer_group_id,
                        principalTable: "platform_customer_groups",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_saas_contracts_platform_legal_entities_legal_entity_id",
                        column: x => x.legal_entity_id,
                        principalTable: "platform_legal_entities",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "branch_subscriptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    legal_entity_id = table.Column<Guid>(type: "uuid", nullable: true),
                    contract_id = table.Column<Guid>(type: "uuid", nullable: true),
                    plan_code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "BASIC"),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "active"),
                    base_monthly_price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    discount_percentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false, defaultValue: 0.00m),
                    final_monthly_price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    network_store_position = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    current_period_start = table.Column<DateOnly>(type: "date", nullable: false),
                    current_period_end = table.Column<DateOnly>(type: "date", nullable: false),
                    next_billing_date = table.Column<DateOnly>(type: "date", nullable: false),
                    concurrency_token = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branch_subscriptions", x => x.id);
                    table.ForeignKey(
                        name: "FK_branch_subscriptions_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_branch_subscriptions_platform_legal_entities_legal_entity_id",
                        column: x => x.legal_entity_id,
                        principalTable: "platform_legal_entities",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_branch_subscriptions_saas_contracts_contract_id",
                        column: x => x.contract_id,
                        principalTable: "saas_contracts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "subscription_scheduled_changes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_subscription_id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_plan_code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    to_plan_code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    new_base_price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    requested_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    effective_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "pending"),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    requested_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    applied_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_subscription_scheduled_changes", x => x.id);
                    table.ForeignKey(
                        name: "FK_subscription_scheduled_changes_branch_subscriptions_branch_~",
                        column: x => x.branch_subscription_id,
                        principalTable: "branch_subscriptions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_subscription_invoices_branch_id",
                table: "subscription_invoices",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_subscription_invoices_legal_entity_id",
                table: "subscription_invoices",
                column: "legal_entity_id");

            migrationBuilder.CreateIndex(
                name: "IX_branch_subscriptions_branch_id",
                table: "branch_subscriptions",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_branch_subscriptions_contract_id",
                table: "branch_subscriptions",
                column: "contract_id");

            migrationBuilder.CreateIndex(
                name: "IX_branch_subscriptions_legal_entity_id",
                table: "branch_subscriptions",
                column: "legal_entity_id");

            migrationBuilder.CreateIndex(
                name: "ix_branch_subscriptions_tenant_id",
                table: "branch_subscriptions",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ux_branch_subscriptions_tenant_branch",
                table: "branch_subscriptions",
                columns: new[] { "tenant_id", "branch_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_platform_customer_groups_tenant_id",
                table: "platform_customer_groups",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ux_platform_customer_groups_code",
                table: "platform_customer_groups",
                columns: new[] { "tenant_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_platform_legal_entities_customer_group_id",
                table: "platform_legal_entities",
                column: "customer_group_id");

            migrationBuilder.CreateIndex(
                name: "ix_platform_legal_entities_tenant_id",
                table: "platform_legal_entities",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ux_platform_legal_entities_cnpj",
                table: "platform_legal_entities",
                columns: new[] { "tenant_id", "cnpj" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_replenishment_decisions_branch_id",
                table: "replenishment_decisions",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_replenishment_decisions_policy_id",
                table: "replenishment_decisions",
                column: "policy_id");

            migrationBuilder.CreateIndex(
                name: "IX_replenishment_decisions_product_id",
                table: "replenishment_decisions",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_replenishment_decisions_supplier_id",
                table: "replenishment_decisions",
                column: "supplier_id");

            migrationBuilder.CreateIndex(
                name: "ix_replenishment_decisions_tenant_branch_status",
                table: "replenishment_decisions",
                columns: new[] { "tenant_id", "branch_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_replenishment_policies_branch_id",
                table: "replenishment_policies",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_replenishment_policies_preferred_supplier_id",
                table: "replenishment_policies",
                column: "preferred_supplier_id");

            migrationBuilder.CreateIndex(
                name: "IX_replenishment_policies_product_id",
                table: "replenishment_policies",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_replenishment_policies_product_variant_id",
                table: "replenishment_policies",
                column: "product_variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_replenishment_policies_scope_unique",
                table: "replenishment_policies",
                columns: new[] { "tenant_id", "branch_id", "product_id", "product_variant_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_replenishment_policies_warehouse_id",
                table: "replenishment_policies",
                column: "warehouse_id");

            migrationBuilder.CreateIndex(
                name: "IX_saas_contracts_customer_group_id",
                table: "saas_contracts",
                column: "customer_group_id");

            migrationBuilder.CreateIndex(
                name: "IX_saas_contracts_legal_entity_id",
                table: "saas_contracts",
                column: "legal_entity_id");

            migrationBuilder.CreateIndex(
                name: "ix_saas_contracts_tenant_id",
                table: "saas_contracts",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ux_saas_contracts_contract_number",
                table: "saas_contracts",
                columns: new[] { "tenant_id", "contract_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_subscription_scheduled_changes_sub_status",
                table: "subscription_scheduled_changes",
                columns: new[] { "branch_subscription_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_subscription_scheduled_changes_tenant_id",
                table: "subscription_scheduled_changes",
                column: "tenant_id");

            migrationBuilder.AddForeignKey(
                name: "FK_subscription_invoices_branches_branch_id",
                table: "subscription_invoices",
                column: "branch_id",
                principalTable: "branches",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_subscription_invoices_platform_legal_entities_legal_entity_~",
                table: "subscription_invoices",
                column: "legal_entity_id",
                principalTable: "platform_legal_entities",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_subscription_invoices_branches_branch_id",
                table: "subscription_invoices");

            migrationBuilder.DropForeignKey(
                name: "FK_subscription_invoices_platform_legal_entities_legal_entity_~",
                table: "subscription_invoices");

            migrationBuilder.DropTable(
                name: "replenishment_decisions");

            migrationBuilder.DropTable(
                name: "subscription_scheduled_changes");

            migrationBuilder.DropTable(
                name: "replenishment_policies");

            migrationBuilder.DropTable(
                name: "branch_subscriptions");

            migrationBuilder.DropTable(
                name: "saas_contracts");

            migrationBuilder.DropTable(
                name: "platform_legal_entities");

            migrationBuilder.DropTable(
                name: "platform_customer_groups");

            migrationBuilder.DropIndex(
                name: "IX_subscription_invoices_branch_id",
                table: "subscription_invoices");

            migrationBuilder.DropIndex(
                name: "IX_subscription_invoices_legal_entity_id",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "branch_id",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "legal_entity_id",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "branch_subscription_id",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "base_amount",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "discount_percentage",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "discount_amount",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "final_amount",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "plan_code_snapshot",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "legal_entity_cnpj_snapshot",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "legal_entity_razao_social_snapshot",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "branch_name_snapshot",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "competence",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "overdue_at",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "provider_status",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "payment_link_url",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "boleto_url",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "pix_copy_paste",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "past_due_at",
                table: "subscriptions");

            migrationBuilder.DropColumn(
                name: "suspended_at",
                table: "subscriptions");

            migrationBuilder.DropColumn(
                name: "reactivated_at",
                table: "subscriptions");
        }
    }
}
