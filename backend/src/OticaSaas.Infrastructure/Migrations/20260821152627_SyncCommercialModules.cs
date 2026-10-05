using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SyncCommercialModules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            migrationBuilder.Sql("ALTER TABLE sales ADD COLUMN IF NOT EXISTS cash_session_id uuid NULL;");

            migrationBuilder.Sql("ALTER TABLE tenant_features ADD COLUMN IF NOT EXISTS allow_negative_stock boolean NOT NULL DEFAULT false;");
            migrationBuilder.Sql("ALTER TABLE tenant_features ADD COLUMN IF NOT EXISTS has_multi_branch_inventory boolean NOT NULL DEFAULT false;");
            migrationBuilder.Sql("ALTER TABLE tenant_features ADD COLUMN IF NOT EXISTS has_optical_production boolean NOT NULL DEFAULT false;");
            migrationBuilder.Sql("ALTER TABLE tenant_features ADD COLUMN IF NOT EXISTS has_telemedicine boolean NOT NULL DEFAULT false;");

            migrationBuilder.AlterColumn<Guid>(
                name: "warehouse_id",
                table: "stock_movements",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "warehouse_id",
                table: "stock_balances",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.Sql("ALTER TABLE purchase_orders ADD COLUMN IF NOT EXISTS supplier_id1 uuid NULL;");
            migrationBuilder.Sql("ALTER TABLE products ADD COLUMN IF NOT EXISTS supplier_id uuid NULL;");

            migrationBuilder.Sql("ALTER TABLE product_barcodes ADD COLUMN IF NOT EXISTS product_variant_id1 uuid NULL;");

            migrationBuilder.Sql("ALTER TABLE migration_table_mappings ADD COLUMN IF NOT EXISTS migration_source_table_id uuid;");

            migrationBuilder.AlterColumn<Guid>(
                name: "migration_source_table_id",
                table: "migration_table_mappings",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.Sql("ALTER TABLE migration_table_mappings ADD COLUMN IF NOT EXISTS created_by_user_id uuid;");

            migrationBuilder.AlterColumn<Guid>(
                name: "created_by_user_id",
                table: "migration_table_mappings",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            /*
            migrationBuilder.AddColumn<JsonDocument>(
                name: "normalized",
                table: "migration_staging_rows",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "migration_staging_rows",
                type: "text",
                nullable: false,
                defaultValue: "staged");
            */

            migrationBuilder.AlterColumn<string>(
                name: "imported_hash",
                table: "migration_imported_entities",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.Sql("ALTER TABLE migration_column_mappings ADD COLUMN IF NOT EXISTS migration_source_column_id uuid;");

            migrationBuilder.AlterColumn<Guid>(
                name: "migration_source_column_id",
                table: "migration_column_mappings",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.Sql("ALTER TABLE laboratories ADD COLUMN IF NOT EXISTS branch_id uuid;");

            migrationBuilder.AlterColumn<Guid>(
                name: "branch_id",
                table: "laboratories",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.Sql("ALTER TABLE frames ADD COLUMN IF NOT EXISTS supplier_id uuid NULL;");

            migrationBuilder.Sql("ALTER TABLE fiscal_documents ADD COLUMN IF NOT EXISTS reason text NULL;");

            migrationBuilder.Sql("ALTER TABLE financial_receivables ADD COLUMN IF NOT EXISTS discount_amount numeric NULL;");
            migrationBuilder.Sql("ALTER TABLE financial_receivables ADD COLUMN IF NOT EXISTS interest_amount numeric NULL;");
            migrationBuilder.Sql("ALTER TABLE financial_receivables ADD COLUMN IF NOT EXISTS penalty_amount numeric NULL;");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "updated_at",
                table: "customer_groups",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "created_by",
                table: "customer_groups",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.Sql("ALTER TABLE customer_consent ADD COLUMN IF NOT EXISTS accepts_email boolean NOT NULL DEFAULT false;");
            migrationBuilder.Sql("ALTER TABLE customer_consent ADD COLUMN IF NOT EXISTS accepts_marketing boolean NOT NULL DEFAULT false;");
            migrationBuilder.Sql("ALTER TABLE customer_consent ADD COLUMN IF NOT EXISTS accepts_post_sale_transactional boolean NOT NULL DEFAULT false;");
            migrationBuilder.Sql("ALTER TABLE customer_consent ADD COLUMN IF NOT EXISTS accepts_sms boolean NOT NULL DEFAULT false;");
            migrationBuilder.Sql("ALTER TABLE customer_consent ADD COLUMN IF NOT EXISTS accepts_whatsapp boolean NOT NULL DEFAULT false;");
            migrationBuilder.Sql("ALTER TABLE customer_consent ADD COLUMN IF NOT EXISTS opt_out_general boolean NOT NULL DEFAULT false;");
            migrationBuilder.Sql("ALTER TABLE customer_consent ADD COLUMN IF NOT EXISTS updated_by uuid NULL;");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "updated_at",
                table: "conventions",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "created_by",
                table: "conventions",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "code",
                table: "conventions",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.Sql("ALTER TABLE conventions ADD COLUMN IF NOT EXISTS company_entity text NOT NULL DEFAULT '';");
            migrationBuilder.Sql("ALTER TABLE conventions ADD COLUMN IF NOT EXISTS valid_from timestamp with time zone NULL;");
            migrationBuilder.Sql("ALTER TABLE conventions ADD COLUMN IF NOT EXISTS valid_until timestamp with time zone NULL;");
            migrationBuilder.Sql("ALTER TABLE conventions ADD COLUMN IF NOT EXISTS version bigint NOT NULL DEFAULT 0;");

            migrationBuilder.Sql("ALTER TABLE cash_sessions ADD COLUMN IF NOT EXISTS branch_id1 uuid NULL;");

            migrationBuilder.Sql("DROP TABLE IF EXISTS commission_rules CASCADE;");
            migrationBuilder.CreateTable(
                name: "commission_rules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    rule_type = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    seller_id = table.Column<Guid>(type: "uuid", nullable: true),
                    product_id = table.Column<Guid>(type: "uuid", nullable: true),
                    product_category_id = table.Column<Guid>(type: "uuid", nullable: true),
                    product_brand_id = table.Column<Guid>(type: "uuid", nullable: true),
                    percentage = table.Column<decimal>(type: "numeric", nullable: false),
                    fixed_amount = table.Column<decimal>(type: "numeric", nullable: true),
                    valid_from = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    valid_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    priority = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("PK_commission_rules", x => x.id);
                    table.ForeignKey(
                        name: "FK_commission_rules_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_commission_rules_users_seller_id",
                        column: x => x.seller_id,
                        principalTable: "users",
                        principalColumn: "id");
                });

            migrationBuilder.Sql("DROP TABLE IF EXISTS commission_settlements CASCADE;");
            migrationBuilder.CreateTable(
                name: "commission_settlements",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    seller_id = table.Column<Guid>(type: "uuid", nullable: false),
                    competency_period = table.Column<string>(type: "text", nullable: false),
                    total_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    paid_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    payment_reference = table.Column<string>(type: "text", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commission_settlements", x => x.id);
                    table.ForeignKey(
                        name: "FK_commission_settlements_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_commission_settlements_users_seller_id",
                        column: x => x.seller_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("DROP TABLE IF EXISTS convention_event_logs CASCADE;");
            migrationBuilder.CreateTable(
                name: "convention_event_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    convention_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_type = table.Column<string>(type: "text", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: true),
                    related_member_id = table.Column<Guid>(type: "uuid", nullable: true),
                    related_sale_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_convention_event_logs", x => x.id);
                    table.ForeignKey(
                        name: "FK_convention_event_logs_conventions_convention_id",
                        column: x => x.convention_id,
                        principalTable: "conventions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("DROP TABLE IF EXISTS convention_members CASCADE;");
            migrationBuilder.CreateTable(
                name: "convention_members",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    convention_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    registration_code = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    valid_from = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    valid_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_convention_members", x => x.id);
                    table.ForeignKey(
                        name: "FK_convention_members_conventions_convention_id",
                        column: x => x.convention_id,
                        principalTable: "conventions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_convention_members_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("DROP TABLE IF EXISTS convention_rules CASCADE;");
            migrationBuilder.CreateTable(
                name: "convention_rules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    convention_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    rule_name = table.Column<string>(type: "text", nullable: false),
                    discount_percentage = table.Column<decimal>(type: "numeric", nullable: true),
                    discount_fixed_amount = table.Column<decimal>(type: "numeric", nullable: true),
                    max_discount_limit_amount = table.Column<decimal>(type: "numeric", nullable: true),
                    product_category_id = table.Column<Guid>(type: "uuid", nullable: true),
                    product_id = table.Column<Guid>(type: "uuid", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_convention_rules", x => x.id);
                    table.ForeignKey(
                        name: "FK_convention_rules_conventions_convention_id",
                        column: x => x.convention_id,
                        principalTable: "conventions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("DROP TABLE IF EXISTS gift_cards CASCADE;");
            migrationBuilder.CreateTable(
                name: "gift_cards",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    issued_branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    redeem_scope = table.Column<string>(type: "text", nullable: false),
                    code = table.Column<string>(type: "text", nullable: false),
                    original_balance = table.Column<decimal>(type: "numeric", nullable: false),
                    available_balance = table.Column<decimal>(type: "numeric", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    valid_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    buyer_customer_id = table.Column<Guid>(type: "uuid", nullable: true),
                    beneficiary_customer_id = table.Column<Guid>(type: "uuid", nullable: true),
                    message = table.Column<string>(type: "text", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_gift_cards", x => x.id);
                });

            migrationBuilder.Sql("DROP TABLE IF EXISTS return_sequences CASCADE;");
            migrationBuilder.CreateTable(
                name: "return_sequences",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    next_number = table.Column<int>(type: "integer", nullable: false),
                    prefix = table.Column<string>(type: "text", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_return_sequences", x => x.id);
                    table.ForeignKey(
                        name: "FK_return_sequences_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("DROP TABLE IF EXISTS returns CASCADE;");
            migrationBuilder.CreateTable(
                name: "returns",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    seller_id = table.Column<Guid>(type: "uuid", nullable: false),
                    original_sale_id = table.Column<Guid>(type: "uuid", nullable: false),
                    return_number = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    refund_status = table.Column<string>(type: "text", nullable: false),
                    total_refund_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    replacement_sales_order_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_returns", x => x.id);
                    table.ForeignKey(
                        name: "FK_returns_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_returns_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_returns_sales_original_sale_id",
                        column: x => x.original_sale_id,
                        principalTable: "sales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_returns_users_seller_id",
                        column: x => x.seller_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("DROP TABLE IF EXISTS sales_goals CASCADE;");
            migrationBuilder.CreateTable(
                name: "sales_goals",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    seller_id = table.Column<Guid>(type: "uuid", nullable: true),
                    competency_period = table.Column<string>(type: "text", nullable: false),
                    target_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    realized_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    valid_from = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    valid_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_goals", x => x.id);
                });

            migrationBuilder.Sql("DROP TABLE IF EXISTS sales_order_sequences CASCADE;");
            migrationBuilder.CreateTable(
                name: "sales_order_sequences",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    next_number = table.Column<int>(type: "integer", nullable: false),
                    prefix = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_order_sequences", x => x.id);
                    table.ForeignKey(
                        name: "FK_sales_order_sequences_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("DROP TABLE IF EXISTS sales_orders CASCADE;");
            migrationBuilder.CreateTable(
                name: "sales_orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: true),
                    seller_id = table.Column<Guid>(type: "uuid", nullable: true),
                    seller_profile_id = table.Column<Guid>(type: "uuid", nullable: true),
                    source_quote_id = table.Column<Guid>(type: "uuid", nullable: true),
                    order_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    valid_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    converted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    idempotency_key = table.Column<string>(type: "text", nullable: true),
                    payment_terms_snapshot = table.Column<string>(type: "text", nullable: true),
                    convention_snapshot = table.Column<string>(type: "text", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    global_discount_type = table.Column<int>(type: "integer", nullable: false),
                    global_discount_value = table.Column<decimal>(type: "numeric", nullable: false),
                    subtotal_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    global_discount_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    total_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_orders", x => x.id);
                    table.ForeignKey(
                        name: "FK_sales_orders_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sales_orders_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sales_orders_quotes_source_quote_id",
                        column: x => x.source_quote_id,
                        principalTable: "quotes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_sales_orders_seller_profiles_seller_profile_id",
                        column: x => x.seller_profile_id,
                        principalTable: "seller_profiles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sales_orders_users_seller_id",
                        column: x => x.seller_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql("DROP TABLE IF EXISTS commission_entries CASCADE;");
            migrationBuilder.CreateTable(
                name: "commission_entries",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    seller_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sale_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sale_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    applied_rule_id = table.Column<Guid>(type: "uuid", nullable: true),
                    idempotency_key = table.Column<string>(type: "text", nullable: false),
                    eligible_net_value = table.Column<decimal>(type: "numeric", nullable: false),
                    applied_percentage = table.Column<decimal>(type: "numeric", nullable: false),
                    original_commission_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    adjusted_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    net_commission_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    paid_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    competency_period = table.Column<string>(type: "text", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commission_entries", x => x.id);
                    table.ForeignKey(
                        name: "FK_commission_entries_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_commission_entries_commission_rules_applied_rule_id",
                        column: x => x.applied_rule_id,
                        principalTable: "commission_rules",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_commission_entries_sale_items_sale_item_id",
                        column: x => x.sale_item_id,
                        principalTable: "sale_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_commission_entries_sales_sale_id",
                        column: x => x.sale_id,
                        principalTable: "sales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_commission_entries_users_seller_id",
                        column: x => x.seller_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("DROP TABLE IF EXISTS convention_usages CASCADE;");
            migrationBuilder.CreateTable(
                name: "convention_usages",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    convention_id = table.Column<Guid>(type: "uuid", nullable: false),
                    convention_rule_id = table.Column<Guid>(type: "uuid", nullable: false),
                    convention_member_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sale_id = table.Column<Guid>(type: "uuid", nullable: false),
                    discount_applied = table.Column<decimal>(type: "numeric", nullable: false),
                    eligible_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    snapshot_rule_percentage = table.Column<decimal>(type: "numeric", nullable: false),
                    snapshot_rule_fixed_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    idempotency_key = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_convention_usages", x => x.id);
                    table.ForeignKey(
                        name: "FK_convention_usages_convention_members_convention_member_id",
                        column: x => x.convention_member_id,
                        principalTable: "convention_members",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_convention_usages_conventions_convention_id",
                        column: x => x.convention_id,
                        principalTable: "conventions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_convention_usages_sales_sale_id",
                        column: x => x.sale_id,
                        principalTable: "sales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("DROP TABLE IF EXISTS gift_card_transactions CASCADE;");
            migrationBuilder.CreateTable(
                name: "gift_card_transactions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    gift_card_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    transaction_type = table.Column<string>(type: "text", nullable: false),
                    amount = table.Column<decimal>(type: "numeric", nullable: false),
                    balance_after = table.Column<decimal>(type: "numeric", nullable: false),
                    sale_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reason = table.Column<string>(type: "text", nullable: true),
                    idempotency_key = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_gift_card_transactions", x => x.id);
                    table.ForeignKey(
                        name: "FK_gift_card_transactions_gift_cards_gift_card_id",
                        column: x => x.gift_card_id,
                        principalTable: "gift_cards",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("DROP TABLE IF EXISTS return_event_logs CASCADE;");
            migrationBuilder.CreateTable(
                name: "return_event_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    return_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_type = table.Column<string>(type: "text", nullable: false),
                    from_status = table.Column<string>(type: "text", nullable: true),
                    to_status = table.Column<string>(type: "text", nullable: true),
                    reason = table.Column<string>(type: "text", nullable: true),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_return_event_logs", x => x.id);
                    table.ForeignKey(
                        name: "FK_return_event_logs_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_return_event_logs_returns_return_id",
                        column: x => x.return_id,
                        principalTable: "returns",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_return_event_logs_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("DROP TABLE IF EXISTS return_items CASCADE;");
            migrationBuilder.CreateTable(
                name: "return_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    return_id = table.Column<Guid>(type: "uuid", nullable: false),
                    original_sale_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_variant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    product_name_snapshot = table.Column<string>(type: "text", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric", nullable: false),
                    unit_price_snapshot = table.Column<decimal>(type: "numeric", nullable: false),
                    refund_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    inventory_disposition = table.Column<string>(type: "text", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_return_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_return_items_returns_return_id",
                        column: x => x.return_id,
                        principalTable: "returns",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_return_items_sale_items_original_sale_item_id",
                        column: x => x.original_sale_item_id,
                        principalTable: "sale_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("DROP TABLE IF EXISTS sales_goal_event_logs CASCADE;");
            migrationBuilder.CreateTable(
                name: "sales_goal_event_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    sales_goal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_type = table.Column<string>(type: "text", nullable: false),
                    previous_realized = table.Column<decimal>(type: "numeric", nullable: false),
                    new_realized = table.Column<decimal>(type: "numeric", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: true),
                    source_sale_id = table.Column<Guid>(type: "uuid", nullable: true),
                    source_return_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_goal_event_logs", x => x.id);
                    table.ForeignKey(
                        name: "FK_sales_goal_event_logs_sales_goals_sales_goal_id",
                        column: x => x.sales_goal_id,
                        principalTable: "sales_goals",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("DROP TABLE IF EXISTS sales_order_event_logs CASCADE;");
            migrationBuilder.CreateTable(
                name: "sales_order_event_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    sales_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    old_value = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    new_value = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_order_event_logs", x => x.id);
                    table.ForeignKey(
                        name: "FK_sales_order_event_logs_sales_orders_sales_order_id",
                        column: x => x.sales_order_id,
                        principalTable: "sales_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_sales_order_event_logs_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.Sql("DROP TABLE IF EXISTS sales_order_items CASCADE;");
            migrationBuilder.CreateTable(
                name: "sales_order_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    sales_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    item_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: true),
                    product_variant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    quantity = table.Column<decimal>(type: "numeric", nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric", nullable: false),
                    discount_type = table.Column<int>(type: "integer", nullable: false),
                    discount_value = table.Column<decimal>(type: "numeric", nullable: false),
                    discount_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    line_total = table.Column<decimal>(type: "numeric", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_order_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_sales_order_items_product_variants_product_variant_id",
                        column: x => x.product_variant_id,
                        principalTable: "product_variants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sales_order_items_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sales_order_items_sales_orders_sales_order_id",
                        column: x => x.sales_order_id,
                        principalTable: "sales_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("DROP TABLE IF EXISTS commission_adjustments CASCADE;");
            migrationBuilder.CreateTable(
                name: "commission_adjustments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    commission_entry_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    adjustment_type = table.Column<string>(type: "text", nullable: false),
                    amount = table.Column<decimal>(type: "numeric", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: true),
                    source_return_id = table.Column<Guid>(type: "uuid", nullable: true),
                    idempotency_key = table.Column<string>(type: "text", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commission_adjustments", x => x.id);
                    table.ForeignKey(
                        name: "FK_commission_adjustments_commission_entries_commission_entry_~",
                        column: x => x.commission_entry_id,
                        principalTable: "commission_entries",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("ALTER TABLE stock_movements ADD COLUMN IF NOT EXISTS branch_id1 uuid;");

            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_stock_movements_branch_id1\" ON stock_movements (branch_id1);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_purchase_orders_supplier_id1\" ON purchase_orders (supplier_id1);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_products_supplier_id\" ON products (supplier_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_frames_supplier_id\" ON frames (supplier_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_cash_sessions_branch_id1\" ON cash_sessions (branch_id1);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_commission_adjustments_commission_entry_id\" ON commission_adjustments (commission_entry_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_commission_entries_applied_rule_id\" ON commission_entries (applied_rule_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_commission_entries_branch_id\" ON commission_entries (branch_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_commission_entries_sale_id\" ON commission_entries (sale_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_commission_entries_sale_item_id\" ON commission_entries (sale_item_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_commission_entries_seller_id\" ON commission_entries (seller_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_commission_rules_branch_id\" ON commission_rules (branch_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_commission_rules_seller_id\" ON commission_rules (seller_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_commission_settlements_branch_id\" ON commission_settlements (branch_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_commission_settlements_seller_id\" ON commission_settlements (seller_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_convention_event_logs_convention_id\" ON convention_event_logs (convention_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_convention_members_convention_id\" ON convention_members (convention_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_convention_members_customer_id\" ON convention_members (customer_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_convention_rules_convention_id\" ON convention_rules (convention_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_convention_usages_convention_id\" ON convention_usages (convention_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_convention_usages_convention_member_id\" ON convention_usages (convention_member_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_convention_usages_sale_id\" ON convention_usages (sale_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_gift_card_transactions_gift_card_id\" ON gift_card_transactions (gift_card_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_return_event_logs_branch_id\" ON return_event_logs (branch_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_return_event_logs_return_id\" ON return_event_logs (return_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_return_event_logs_user_id\" ON return_event_logs (user_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_return_items_original_sale_item_id\" ON return_items (original_sale_item_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_return_items_return_id\" ON return_items (return_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_return_sequences_branch_id\" ON return_sequences (branch_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_returns_branch_id\" ON returns (branch_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_returns_customer_id\" ON returns (customer_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_returns_original_sale_id\" ON returns (original_sale_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_returns_seller_id\" ON returns (seller_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_sales_goal_event_logs_sales_goal_id\" ON sales_goal_event_logs (sales_goal_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_sales_order_event_logs_sales_order_id\" ON sales_order_event_logs (sales_order_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_sales_order_event_logs_user_id\" ON sales_order_event_logs (user_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_sales_order_items_product_id\" ON sales_order_items (product_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_sales_order_items_product_variant_id\" ON sales_order_items (product_variant_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_sales_order_items_sales_order_id\" ON sales_order_items (sales_order_id);");
            migrationBuilder.Sql("CREATE UNIQUE INDEX IF NOT EXISTS \"IX_sales_order_sequences_branch_id_prefix\" ON sales_order_sequences (branch_id, prefix);");
            migrationBuilder.Sql("CREATE UNIQUE INDEX IF NOT EXISTS \"IX_sales_orders_branch_id_order_number\" ON sales_orders (branch_id, order_number);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_sales_orders_customer_id\" ON sales_orders (customer_id);");
            migrationBuilder.Sql("CREATE UNIQUE INDEX IF NOT EXISTS \"IX_sales_orders_idempotency_key\" ON sales_orders (idempotency_key) WHERE \"idempotency_key\" IS NOT NULL;");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_sales_orders_seller_id\" ON sales_orders (seller_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_sales_orders_seller_profile_id\" ON sales_orders (seller_profile_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_sales_orders_source_quote_id\" ON sales_orders (source_quote_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_sales_orders_status\" ON sales_orders (status);");

            migrationBuilder.Sql("ALTER TABLE cash_sessions DROP CONSTRAINT IF EXISTS \"FK_cash_sessions_branches_branch_id1\";");
            migrationBuilder.AddForeignKey(
                name: "FK_cash_sessions_branches_branch_id1",
                table: "cash_sessions",
                column: "branch_id1",
                principalTable: "branches",
                principalColumn: "id");

            migrationBuilder.Sql("ALTER TABLE frames DROP CONSTRAINT IF EXISTS \"FK_frames_suppliers_supplier_id\";");
            migrationBuilder.AddForeignKey(
                name: "FK_frames_suppliers_supplier_id",
                table: "frames",
                column: "supplier_id",
                principalTable: "suppliers",
                principalColumn: "id");

            migrationBuilder.Sql("ALTER TABLE migration_column_mappings DROP CONSTRAINT IF EXISTS \"FK_migration_column_mappings_migration_source_columns_migratio~\";");
            migrationBuilder.AddForeignKey(
                name: "FK_migration_column_mappings_migration_source_columns_migratio~",
                table: "migration_column_mappings",
                column: "migration_source_column_id",
                principalTable: "migration_source_columns",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            /*
            migrationBuilder.AddForeignKey(
                name: "FK_migration_table_mappings_migration_source_tables_migration_~",
                table: "migration_table_mappings",
                column: "migration_source_table_id",
                principalTable: "migration_source_tables",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
            */

            /*
            migrationBuilder.AddForeignKey(
                name: "FK_product_barcodes_product_variants_product_variant_id1",
                table: "product_barcodes",
                column: "product_variant_id1",
                principalTable: "product_variants",
                principalColumn: "id");
            */

            migrationBuilder.Sql("ALTER TABLE products DROP CONSTRAINT IF EXISTS \"FK_products_suppliers_supplier_id\";");
            migrationBuilder.AddForeignKey(
                name: "FK_products_suppliers_supplier_id",
                table: "products",
                column: "supplier_id",
                principalTable: "suppliers",
                principalColumn: "id");

            migrationBuilder.Sql("ALTER TABLE purchase_orders DROP CONSTRAINT IF EXISTS \"FK_purchase_orders_suppliers_supplier_id1\";");
            migrationBuilder.AddForeignKey(
                name: "FK_purchase_orders_suppliers_supplier_id1",
                table: "purchase_orders",
                column: "supplier_id1",
                principalTable: "suppliers",
                principalColumn: "id");

            migrationBuilder.Sql("ALTER TABLE stock_movements DROP CONSTRAINT IF EXISTS \"FK_stock_movements_branches_branch_id1\";");
            migrationBuilder.AddForeignKey(
                name: "FK_stock_movements_branches_branch_id1",
                table: "stock_movements",
                column: "branch_id1",
                principalTable: "branches",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            

            migrationBuilder.Sql("ALTER TABLE users ADD COLUMN IF NOT EXISTS last_failed_login_at timestamp with time zone NULL;");

            migrationBuilder.Sql("ALTER TABLE users ADD COLUMN IF NOT EXISTS locked_until timestamp with time zone NULL;");
            migrationBuilder.Sql("ALTER TABLE users ADD COLUMN IF NOT EXISTS mfa_secret_encrypted text NULL;");
            migrationBuilder.Sql("ALTER TABLE users ADD COLUMN IF NOT EXISTS recovery_codes text NULL;");

            migrationBuilder.Sql("ALTER TABLE tenants ADD COLUMN IF NOT EXISTS access_restriction_mode text NOT NULL DEFAULT '';");
            migrationBuilder.Sql("ALTER TABLE tenants ADD COLUMN IF NOT EXISTS grace_period_days integer NOT NULL DEFAULT 0;");
            migrationBuilder.Sql("ALTER TABLE tenants ADD COLUMN IF NOT EXISTS pilot_tenant_status text NOT NULL DEFAULT '';");

            migrationBuilder.Sql("ALTER TABLE tenant_features ADD COLUMN IF NOT EXISTS fiscal_mode text NULL;");
            migrationBuilder.Sql("ALTER TABLE tenant_features ADD COLUMN IF NOT EXISTS fiscal_provider text NULL;");
            migrationBuilder.Sql("ALTER TABLE suppliers ADD COLUMN IF NOT EXISTS active boolean NOT NULL DEFAULT false;");

            migrationBuilder.Sql("ALTER TABLE subscription_invoices ADD COLUMN IF NOT EXISTS billing_cycle character varying(50) NOT NULL DEFAULT '';");
            migrationBuilder.Sql("ALTER TABLE subscription_invoices ADD COLUMN IF NOT EXISTS cancelled_at timestamp with time zone NULL;");
            migrationBuilder.Sql("ALTER TABLE subscription_invoices ADD COLUMN IF NOT EXISTS external_invoice_id character varying(100) NULL;");
            migrationBuilder.Sql("ALTER TABLE subscription_invoices ADD COLUMN IF NOT EXISTS grace_period_end timestamp with time zone NULL;");
            migrationBuilder.Sql("ALTER TABLE subscription_invoices ADD COLUMN IF NOT EXISTS invoice_number character varying(50) NOT NULL DEFAULT '';");
            migrationBuilder.Sql("ALTER TABLE subscription_invoices ADD COLUMN IF NOT EXISTS last_notification_sent_at timestamp with time zone NULL;");
            migrationBuilder.Sql("ALTER TABLE subscription_invoices ADD COLUMN IF NOT EXISTS payment_link text NULL;");

            migrationBuilder.Sql("ALTER TABLE subscription_invoices ADD COLUMN IF NOT EXISTS payment_provider character varying(50) NULL;");
            migrationBuilder.Sql("ALTER TABLE subscription_invoices ADD COLUMN IF NOT EXISTS pix_qr_code text NULL;");

            migrationBuilder.AlterColumn<Guid>(
                name: "warehouse_id",
                table: "stock_movements",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.Sql("ALTER TABLE stock_movements ADD COLUMN IF NOT EXISTS source_module text NULL;");

            migrationBuilder.AlterColumn<Guid>(
                name: "warehouse_id",
                table: "stock_balances",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.Sql("ALTER TABLE sales ADD COLUMN IF NOT EXISTS cancel_reason text NULL;");
            migrationBuilder.Sql("ALTER TABLE sales ADD COLUMN IF NOT EXISTS cancelled_at timestamp with time zone NULL;");
            migrationBuilder.Sql("ALTER TABLE sales ADD COLUMN IF NOT EXISTS cancelled_by uuid NULL;");
            migrationBuilder.Sql("ALTER TABLE sales ADD COLUMN IF NOT EXISTS fiscal_status text NOT NULL DEFAULT '';");
            migrationBuilder.Sql("ALTER TABLE products ADD COLUMN IF NOT EXISTS product_type text NOT NULL DEFAULT 'frame';");

            migrationBuilder.AlterColumn<Guid>(
                name: "migration_source_table_id",
                table: "migration_table_mappings",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "created_by_user_id",
                table: "migration_table_mappings",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.Sql("ALTER TABLE migration_table_mappings ADD COLUMN IF NOT EXISTS tenant_id uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';");
            migrationBuilder.Sql("ALTER TABLE migration_staging_rows ADD COLUMN IF NOT EXISTS error_message text NULL;");
            migrationBuilder.Sql("ALTER TABLE migration_staging_rows ADD COLUMN IF NOT EXISTS migration_job_id uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';");
            migrationBuilder.Sql("ALTER TABLE migration_staging_rows ADD COLUMN IF NOT EXISTS payload_hash character varying(250) NOT NULL DEFAULT '';");
            migrationBuilder.Sql("ALTER TABLE migration_staging_rows ADD COLUMN IF NOT EXISTS processed_at timestamp with time zone NULL;");
            migrationBuilder.Sql("ALTER TABLE migration_staging_rows ADD COLUMN IF NOT EXISTS retry_count integer NOT NULL DEFAULT 0;");
            migrationBuilder.Sql("ALTER TABLE migration_staging_rows ADD COLUMN IF NOT EXISTS source_primary_key character varying(250) NOT NULL DEFAULT '';");
            migrationBuilder.Sql("ALTER TABLE migration_staging_rows ADD COLUMN IF NOT EXISTS source_table character varying(250) NOT NULL DEFAULT '';");
            migrationBuilder.Sql("ALTER TABLE migration_staging_rows ADD COLUMN IF NOT EXISTS target_branch_id uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';");
            migrationBuilder.Sql("ALTER TABLE migration_staging_rows ADD COLUMN IF NOT EXISTS tenant_id uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';");
            migrationBuilder.Sql("ALTER TABLE migration_staging_rows ADD COLUMN IF NOT EXISTS validation_status text NOT NULL DEFAULT 'Pending';");

            migrationBuilder.Sql("ALTER TABLE migration_staging_batches ADD COLUMN IF NOT EXISTS target_branch_id uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';");
            migrationBuilder.Sql("ALTER TABLE migration_staging_batches ADD COLUMN IF NOT EXISTS tenant_id uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';");

            migrationBuilder.Sql("ALTER TABLE migration_sources ADD COLUMN IF NOT EXISTS tenant_id uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';");
            migrationBuilder.Sql("ALTER TABLE migration_source_tables ADD COLUMN IF NOT EXISTS tenant_id uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';");
            migrationBuilder.Sql("ALTER TABLE migration_source_columns ADD COLUMN IF NOT EXISTS tenant_id uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';");

            migrationBuilder.AlterColumn<string>(
                name: "imported_hash",
                table: "migration_imported_entities",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.Sql("ALTER TABLE migration_imported_entities ADD COLUMN IF NOT EXISTS source_primary_key text NOT NULL DEFAULT '';");
            migrationBuilder.Sql("ALTER TABLE migration_imported_entities ADD COLUMN IF NOT EXISTS source_table_name text NOT NULL DEFAULT '';");
            migrationBuilder.Sql("ALTER TABLE migration_imported_entities ADD COLUMN IF NOT EXISTS target_record_id text NOT NULL DEFAULT '';");
            migrationBuilder.Sql("ALTER TABLE migration_imported_entities ADD COLUMN IF NOT EXISTS target_table_name text NOT NULL DEFAULT '';");
            migrationBuilder.Sql("ALTER TABLE migration_imported_entities ADD COLUMN IF NOT EXISTS tenant_id uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';");

            migrationBuilder.AlterColumn<Guid>(
                name: "migration_source_column_id",
                table: "migration_column_mappings",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.Sql("ALTER TABLE migration_column_mappings ADD COLUMN IF NOT EXISTS tenant_id uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';");
            migrationBuilder.Sql("ALTER TABLE migration_column_mappings ADD COLUMN IF NOT EXISTS transformation_rule text NOT NULL DEFAULT '';");

            migrationBuilder.AlterColumn<Guid>(
                name: "branch_id",
                table: "laboratories",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.Sql("ALTER TABLE laboratories ADD COLUMN IF NOT EXISTS active boolean NOT NULL DEFAULT false;");
            migrationBuilder.Sql("ALTER TABLE laboratories ADD COLUMN IF NOT EXISTS city text NULL;");
            migrationBuilder.Sql("ALTER TABLE laboratories ADD COLUMN IF NOT EXISTS contact_name text NULL;");
            migrationBuilder.Sql("ALTER TABLE laboratories ADD COLUMN IF NOT EXISTS default_deadline_days integer NOT NULL DEFAULT 0;");
            migrationBuilder.Sql("ALTER TABLE laboratories ADD COLUMN IF NOT EXISTS document text NULL;");
            migrationBuilder.Sql("ALTER TABLE laboratories ADD COLUMN IF NOT EXISTS email text NULL;");
            migrationBuilder.Sql("ALTER TABLE laboratories ADD COLUMN IF NOT EXISTS phone text NULL;");
            migrationBuilder.Sql("ALTER TABLE laboratories ADD COLUMN IF NOT EXISTS state text NULL;");

            migrationBuilder.Sql("ALTER TABLE fiscal_documents ADD COLUMN IF NOT EXISTS authorized_by_id uuid NULL;");
            migrationBuilder.Sql("ALTER TABLE fiscal_documents ADD COLUMN IF NOT EXISTS correlation_id uuid NULL;");
            migrationBuilder.Sql("ALTER TABLE fiscal_documents ADD COLUMN IF NOT EXISTS last_transmission_attempt_at timestamp with time zone NULL;");
            migrationBuilder.Sql("ALTER TABLE fiscal_documents ADD COLUMN IF NOT EXISTS max_retries integer NOT NULL DEFAULT 0;");
            migrationBuilder.Sql("ALTER TABLE fiscal_documents ADD COLUMN IF NOT EXISTS next_retry_at timestamp with time zone NULL;");
            migrationBuilder.Sql("ALTER TABLE fiscal_documents ADD COLUMN IF NOT EXISTS terminal_id uuid NULL;");
            migrationBuilder.Sql("ALTER TABLE fiscal_documents ADD COLUMN IF NOT EXISTS transmission_attempts integer NOT NULL DEFAULT 0;");

            migrationBuilder.Sql("ALTER TABLE financial_receivables ADD COLUMN IF NOT EXISTS installment_number integer NULL;");
            migrationBuilder.Sql("ALTER TABLE financial_receivables ADD COLUMN IF NOT EXISTS total_installments integer NULL;");

            migrationBuilder.Sql("ALTER TABLE customers ADD COLUMN IF NOT EXISTS anonymized_at timestamp with time zone NULL;");
            migrationBuilder.Sql("ALTER TABLE customers ADD COLUMN IF NOT EXISTS anonymized_by uuid NULL;");
            migrationBuilder.Sql("ALTER TABLE customers ADD COLUMN IF NOT EXISTS is_anonymized boolean NOT NULL DEFAULT false;");

            migrationBuilder.AlterColumn<DateTime>(
                name: "updated_at",
                table: "customer_groups",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "created_by",
                table: "customer_groups",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.Sql("ALTER TABLE customer_groups ADD COLUMN IF NOT EXISTS deleted_by uuid NULL;");
            migrationBuilder.Sql("ALTER TABLE customer_groups ADD COLUMN IF NOT EXISTS is_active boolean NOT NULL DEFAULT false;");

            migrationBuilder.Sql("ALTER TABLE customer_consent ADD COLUMN IF NOT EXISTS consent_type integer NOT NULL DEFAULT 0;");

            migrationBuilder.AlterColumn<DateTime>(
                name: "updated_at",
                table: "conventions",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "created_by",
                table: "conventions",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "code",
                table: "conventions",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.Sql("ALTER TABLE conventions ADD COLUMN IF NOT EXISTS is_deleted boolean NOT NULL DEFAULT false;");

            migrationBuilder.Sql("ALTER TABLE branches ADD COLUMN IF NOT EXISTS appointment_slot_minutes integer NOT NULL DEFAULT 0;");
            migrationBuilder.Sql("ALTER TABLE branches ADD COLUMN IF NOT EXISTS max_appointments_per_slot integer NOT NULL DEFAULT 0;");
            migrationBuilder.Sql("ALTER TABLE branches ADD COLUMN IF NOT EXISTS min_reschedule_hours integer NOT NULL DEFAULT 0;");

            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_migration_staging_rows_migration_job_id\" ON migration_staging_rows (migration_job_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS ix_migration_staging_rows_tenant_job_batch ON migration_staging_rows (tenant_id, migration_job_id, migration_staging_batch_id);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS ix_migration_staging_rows_tenant_job_status ON migration_staging_rows (tenant_id, migration_job_id, validation_status);");

            migrationBuilder.Sql("ALTER TABLE migration_staging_rows DROP CONSTRAINT IF EXISTS ck_migration_staging_rows_val_status;");
            migrationBuilder.Sql("ALTER TABLE migration_staging_rows ADD CONSTRAINT ck_migration_staging_rows_val_status CHECK (\"validation_status\" IN ('Pending', 'Valid', 'Warning', 'Error'));");

            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS ix_migration_staging_batches_tenant_job ON migration_staging_batches (tenant_id, migration_job_id);");

            migrationBuilder.Sql("ALTER TABLE migration_staging_batches DROP CONSTRAINT IF EXISTS ck_migration_staging_batches_status;");
            migrationBuilder.Sql("ALTER TABLE migration_staging_batches ADD CONSTRAINT ck_migration_staging_batches_status CHECK (\"status\" IN ('created', 'running', 'completed', 'failed'));");

            /*
            migrationBuilder.CreateIndex(
                name: "ix_customer_groups_tenant_name_deleted",
                table: "customer_groups",
                columns: new[] { "tenant_id", "name", "is_deleted" });
            */

            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_customer_consent_tenant_id_consent_type\" ON customer_consent (tenant_id, consent_type);");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS ix_conventions_tenant_name_deleted ON conventions (tenant_id, name, is_deleted);");

            migrationBuilder.Sql("ALTER TABLE migration_column_mappings DROP CONSTRAINT IF EXISTS \"FK_migration_column_mappings_migration_source_columns_migratio~\";");
            migrationBuilder.AddForeignKey(
                name: "FK_migration_column_mappings_migration_source_columns_migratio~",
                table: "migration_column_mappings",
                column: "migration_source_column_id",
                principalTable: "migration_source_columns",
                principalColumn: "id");

            migrationBuilder.Sql("ALTER TABLE migration_staging_rows DROP CONSTRAINT IF EXISTS \"FK_migration_staging_rows_migration_jobs_migration_job_id\";");
            migrationBuilder.AddForeignKey(
                name: "FK_migration_staging_rows_migration_jobs_migration_job_id",
                table: "migration_staging_rows",
                column: "migration_job_id",
                principalTable: "migration_jobs",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            /*
            migrationBuilder.AddForeignKey(
                name: "FK_migration_table_mappings_migration_source_tables_migration_~",
                table: "migration_table_mappings",
                column: "migration_source_table_id",
                principalTable: "migration_source_tables",
                principalColumn: "id");
            */

            migrationBuilder.Sql("ALTER TABLE product_barcodes DROP CONSTRAINT IF EXISTS \"FK_product_barcodes_product_variants_product_variant_id\";");
            migrationBuilder.AddForeignKey(
                name: "FK_product_barcodes_product_variants_product_variant_id",
                table: "product_barcodes",
                column: "product_variant_id",
                principalTable: "product_variants",
                principalColumn: "id");
        }
    }
}


