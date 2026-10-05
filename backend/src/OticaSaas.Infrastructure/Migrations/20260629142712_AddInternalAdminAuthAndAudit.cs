using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddInternalAdminAuthAndAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_customer_consent_tenant_id_accepts_marketing",
                table: "customer_consent");

            migrationBuilder.DropIndex(
                name: "IX_customer_consent_tenant_id_accepts_post_sale_transactional",
                table: "customer_consent");

            migrationBuilder.DropIndex(
                name: "IX_customer_consent_tenant_id_customer_id",
                table: "customer_consent");

            migrationBuilder.DropIndex(
                name: "IX_customer_consent_tenant_id_opt_out_general",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "accepts_email",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "accepts_marketing",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "accepts_post_sale_transactional",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "accepts_sms",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "accepts_whatsapp",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "change_reason",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "changed_by_user_id",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "consent_version",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "ip_address",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "opt_out_general",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "source_channel",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "updated_by",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "user_agent",
                table: "customer_consent");

            migrationBuilder.RenameColumn(
                name: "consent_date",
                table: "customer_consent",
                newName: "accepted_at");

            migrationBuilder.AddColumn<string>(
                name: "pilot_tenant_status",
                table: "tenants",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "allow_delivery_with_debt",
                table: "tenant_features",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "billing_cycle",
                table: "subscription_invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "cancelled_at",
                table: "subscription_invoices",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "external_invoice_id",
                table: "subscription_invoices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "grace_period_end",
                table: "subscription_invoices",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "invoice_number",
                table: "subscription_invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_notification_sent_at",
                table: "subscription_invoices",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "payment_link",
                table: "subscription_invoices",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "payment_provider",
                table: "subscription_invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pix_qr_code",
                table: "subscription_invoices",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "branch_id",
                table: "optical_work_orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "customer_signature_url",
                table: "optical_work_orders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "delivered_at",
                table: "optical_work_orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "delivered_by",
                table: "optical_work_orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "delivery_document",
                table: "optical_work_orders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "delivery_notes",
                table: "optical_work_orders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "delivery_recipient_name",
                table: "optical_work_orders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "quality_checked_at",
                table: "optical_work_orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "quality_checked_by",
                table: "optical_work_orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "quality_notes",
                table: "optical_work_orders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "quality_status",
                table: "optical_work_orders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tracking_code",
                table: "optical_work_orders",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "created_by",
                table: "optical_work_order_timelines",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "optical_work_order_timelines",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "updated_at",
                table: "optical_work_order_timelines",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<Guid>(
                name: "updated_by",
                table: "optical_work_order_timelines",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "consent_type",
                table: "customer_consent",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "appointment_slot_minutes",
                table: "branches",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "max_appointments_per_slot",
                table: "branches",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "min_reschedule_hours",
                table: "branches",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS webhook_subscriptions CASCADE;
DROP TABLE IF EXISTS tenant_subscriptions CASCADE;
DROP TABLE IF EXISTS subscription_add_ons CASCADE;
DROP TABLE IF EXISTS partner_representatives CASCADE;
DROP TABLE IF EXISTS customer_portal_accounts CASCADE;
DROP TABLE IF EXISTS communication_messages CASCADE;
DROP TABLE IF EXISTS internal_admin_users CASCADE;
DROP TABLE IF EXISTS marketplace_apps CASCADE;
DROP TABLE IF EXISTS customer_support_conversations CASCADE;
DROP TABLE IF EXISTS webhook_delivery_logs CASCADE;
DROP TABLE IF EXISTS warranty_certificates CASCADE;
DROP TABLE IF EXISTS tenant_subscription_add_ons CASCADE;
DROP TABLE IF EXISTS tenant_communication_settings CASCADE;
DROP TABLE IF EXISTS system_metric_logs CASCADE;
DROP TABLE IF EXISTS security_settings CASCADE;
DROP TABLE IF EXISTS security_audit_events CASCADE;
DROP TABLE IF EXISTS representative_commission_logs CASCADE;
DROP TABLE IF EXISTS push_subscriptions CASCADE;
DROP TABLE IF EXISTS provider_health_statuses CASCADE;
DROP TABLE IF EXISTS pilot_feature_flags CASCADE;
DROP TABLE IF EXISTS observability_settings CASCADE;
DROP TABLE IF EXISTS message_analytics CASCADE;
DROP TABLE IF EXISTS marketplace_catalog_items CASCADE;
DROP TABLE IF EXISTS link_trackings CASCADE;
DROP TABLE IF EXISTS internal_admin_user_permissions CASCADE;
DROP TABLE IF EXISTS internal_admin_roles CASCADE;
DROP TABLE IF EXISTS internal_admin_permissions CASCADE;
DROP TABLE IF EXISTS internal_admin_audit_logs CASCADE;
DROP TABLE IF EXISTS installed_marketplace_apps CASCADE;
DROP TABLE IF EXISTS download_audit_logs CASCADE;
DROP TABLE IF EXISTS customer_support_messages CASCADE;
DROP TABLE IF EXISTS customer_portal_refresh_tokens CASCADE;
DROP TABLE IF EXISTS customer_dependents CASCADE;
DROP TABLE IF EXISTS customer_appointments CASCADE;
DROP TABLE IF EXISTS communication_templates CASCADE;
DROP TABLE IF EXISTS communication_preferences CASCADE;
DROP TABLE IF EXISTS communication_outbox_events CASCADE;
DROP TABLE IF EXISTS communication_dead_letters CASCADE;
DROP TABLE IF EXISTS chaos_simulation_logs CASCADE;
DROP TABLE IF EXISTS campaign_approvals CASCADE;
DROP TABLE IF EXISTS api_keys CASCADE;
DROP TABLE IF EXISTS system_audit_logs CASCADE;
DROP TABLE IF EXISTS partner_commissions CASCADE;
DROP TABLE IF EXISTS partner_optins CASCADE;
DROP TABLE IF EXISTS trust_account_transactions CASCADE;
DROP TABLE IF EXISTS system_alerts CASCADE;
DROP TABLE IF EXISTS tenant_lifecycle_events CASCADE;
DROP TABLE IF EXISTS billing_plans CASCADE;
DROP TABLE IF EXISTS webhook_delivery_attempts CASCADE;
DROP TABLE IF EXISTS system_incidents CASCADE;
DROP TABLE IF EXISTS support_tickets CASCADE;
DROP TABLE IF EXISTS platform_security_events CASCADE;
DROP TABLE IF EXISTS platform_health_metrics CASCADE;
DROP TABLE IF EXISTS onboarding_funnel_steps CASCADE;
DROP TABLE IF EXISTS feature_flag_audit_logs CASCADE;
DROP TABLE IF EXISTS feature_flags CASCADE;
DROP TABLE IF EXISTS developer_apps CASCADE;
DROP TABLE IF EXISTS developer_accounts CASCADE;
DROP TABLE IF EXISTS internal_admins CASCADE;
DROP TABLE IF EXISTS optin_history CASCADE;
DROP TABLE IF EXISTS message_templates CASCADE;
DROP TABLE IF EXISTS communication_consents CASCADE;
DROP TABLE IF EXISTS subscription_plans CASCADE;
");

            migrationBuilder.CreateTable(
                name: "api_keys",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    key_hash = table.Column<string>(type: "text", nullable: false),
                    scopes = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_used_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_used_ip = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_api_keys", x => x.id);
                    table.ForeignKey(
                        name: "FK_api_keys_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "campaign_approvals",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    campaign_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    approved_by = table.Column<Guid>(type: "uuid", nullable: true),
                    approved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    rejection_reason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_campaign_approvals", x => x.id);
                    table.ForeignKey(
                        name: "FK_campaign_approvals_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "chaos_simulation_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    simulated_component = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    duration_ms = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_chaos_simulation_logs", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "communication_messages",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    channel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    recipient = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    event_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    provider_message_id = table.Column<string>(type: "text", nullable: true),
                    scheduled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    sent_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    delivered_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    failed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    error_message = table.Column<string>(type: "text", nullable: true),
                    retries = table.Column<int>(type: "integer", nullable: false),
                    payload_json = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    correlation_id = table.Column<Guid>(type: "uuid", nullable: true),
                    parent_message_id = table.Column<Guid>(type: "uuid", nullable: true),
                    priority = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    next_retry_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_attempt_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    provider_response_json = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_communication_messages", x => x.id);
                    table.ForeignKey(
                        name: "FK_communication_messages_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_communication_messages_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "communication_outbox_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    payload_json = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    attempts = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    processed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_error = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_communication_outbox_events", x => x.id);
                    table.ForeignKey(
                        name: "FK_communication_outbox_events_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "communication_preferences",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    allow_whatsapp = table.Column<bool>(type: "boolean", nullable: false),
                    allow_email = table.Column<bool>(type: "boolean", nullable: false),
                    allow_sms = table.Column<bool>(type: "boolean", nullable: false),
                    allow_push = table.Column<bool>(type: "boolean", nullable: false),
                    quiet_hours_start = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    quiet_hours_end = table.Column<TimeOnly>(type: "time without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_communication_preferences", x => x.id);
                    table.ForeignKey(
                        name: "FK_communication_preferences_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_communication_preferences_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "communication_templates",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    channel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    event_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    subject = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    body = table.Column<string>(type: "text", nullable: false),
                    variables_json = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    is_approved = table.Column<bool>(type: "boolean", nullable: false),
                    variant = table.Column<string>(type: "text", nullable: false),
                    abtest_active = table.Column<bool>(type: "boolean", nullable: false),
                    traffic_split_ratio = table.Column<double>(type: "double precision", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_communication_templates", x => x.id);
                    table.ForeignKey(
                        name: "FK_communication_templates_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "customer_appointments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    doctor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    work_order_id = table.Column<Guid>(type: "uuid", nullable: true),
                    appointment_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    scheduled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    duration_minutes = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cancelled_by_customer_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cancellation_reason = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_appointments", x => x.id);
                    table.ForeignKey(
                        name: "FK_customer_appointments_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_customer_appointments_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_customer_appointments_doctors_doctor_id",
                        column: x => x.doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_customer_appointments_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "customer_dependents",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    responsible_customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dependent_customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    relationship = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_dependents", x => x.id);
                    table.ForeignKey(
                        name: "FK_customer_dependents_customers_dependent_customer_id",
                        column: x => x.dependent_customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_customer_dependents_customers_responsible_customer_id",
                        column: x => x.responsible_customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_customer_dependents_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "customer_portal_accounts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    email = table.Column<string>(type: "text", nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    last_login_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    email_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                    password_reset_token_hash = table.Column<string>(type: "text", nullable: true),
                    password_reset_requested_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    password_reset_expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    personal_qr_code = table.Column<string>(type: "text", nullable: true),
                    failed_login_attempts = table.Column<int>(type: "integer", nullable: false),
                    lockout_end = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_failed_login_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_successful_login_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_portal_accounts", x => x.id);
                    table.ForeignKey(
                        name: "FK_customer_portal_accounts_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_customer_portal_accounts_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "customer_support_conversations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    assigned_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    last_message_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    closed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_support_conversations", x => x.id);
                    table.ForeignKey(
                        name: "FK_customer_support_conversations_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_customer_support_conversations_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_customer_support_conversations_users_assigned_user_id",
                        column: x => x.assigned_user_id,
                        principalTable: "users",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "download_audit_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: true),
                    document_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ip_address = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: false),
                    user_agent = table.Column<string>(type: "text", nullable: false),
                    downloaded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_download_audit_logs", x => x.id);
                    table.ForeignKey(
                        name: "FK_download_audit_logs_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_download_audit_logs_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "internal_admin_audit_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    internal_admin_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    action = table.Column<string>(type: "text", nullable: false),
                    target_entity = table.Column<string>(type: "text", nullable: false),
                    target_id = table.Column<string>(type: "text", nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    ip_address = table.Column<string>(type: "text", nullable: false),
                    user_agent = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    old_values = table.Column<string>(type: "text", nullable: false),
                    new_values = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_internal_admin_audit_logs", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "internal_admin_permissions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    key = table.Column<string>(type: "text", nullable: false),
                    description = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_internal_admin_permissions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "internal_admin_roles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    description = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_internal_admin_roles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "internal_admin_users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    email = table.Column<string>(type: "text", nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    mfa_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    mfa_secret = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_login_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_internal_admin_users", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "marketplace_apps",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    publisher = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    version = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    icon_url = table.Column<string>(type: "text", nullable: true),
                    website_url = table.Column<string>(type: "text", nullable: true),
                    support_url = table.Column<string>(type: "text", nullable: true),
                    category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    is_verified = table.Column<bool>(type: "boolean", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    client_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    client_secret_hash = table.Column<string>(type: "text", nullable: false),
                    redirect_uris = table.Column<string>(type: "text", nullable: true),
                    grant_types = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_marketplace_apps", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "marketplace_catalog_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric", nullable: false),
                    feature_key = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_marketplace_catalog_items", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "message_analytics",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    channel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    opened_count = table.Column<int>(type: "integer", nullable: false),
                    clicked_count = table.Column<int>(type: "integer", nullable: false),
                    delivered_count = table.Column<int>(type: "integer", nullable: false),
                    conversion_count = table.Column<int>(type: "integer", nullable: false),
                    event_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    recorded_date = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_message_analytics", x => x.id);
                    table.ForeignKey(
                        name: "FK_message_analytics_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "observability_settings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    max_queue_latency_ms = table.Column<int>(type: "integer", nullable: false),
                    max_dlq_count = table.Column<int>(type: "integer", nullable: false),
                    max_error_rate_percent = table.Column<double>(type: "double precision", nullable: false),
                    max_database_latency_ms = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_observability_settings", x => x.id);
                    table.ForeignKey(
                        name: "FK_observability_settings_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "partner_representatives",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    commission_rate = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_partner_representatives", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "pilot_feature_flags",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    feature_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    enabled_for_tenant = table.Column<Guid>(type: "uuid", nullable: true),
                    enabled_for_branch = table.Column<Guid>(type: "uuid", nullable: true),
                    enabled_by = table.Column<Guid>(type: "uuid", nullable: true),
                    enabled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expiration_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    rollout_percentage = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pilot_feature_flags", x => x.id);
                    table.ForeignKey(
                        name: "FK_pilot_feature_flags_tenants_enabled_for_tenant",
                        column: x => x.enabled_for_tenant,
                        principalTable: "tenants",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "provider_health_statuses",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    provider_name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    is_available = table.Column<bool>(type: "boolean", nullable: false),
                    latency_ms = table.Column<long>(type: "bigint", nullable: false),
                    last_checked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    error_message = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_provider_health_statuses", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "security_audit_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    event_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ip_address = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: false),
                    user_agent = table.Column<string>(type: "text", nullable: false),
                    details = table.Column<string>(type: "text", nullable: true),
                    severity = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    correlation_id = table.Column<Guid>(type: "uuid", nullable: true),
                    resolved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    resolved_by = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_security_audit_events", x => x.id);
                    table.ForeignKey(
                        name: "FK_security_audit_events_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "security_settings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    max_failed_login_attempts = table.Column<int>(type: "integer", nullable: false),
                    lockout_duration_minutes = table.Column<int>(type: "integer", nullable: false),
                    max_requests_per_minute = table.Column<int>(type: "integer", nullable: false),
                    enable_device_fingerprinting = table.Column<bool>(type: "boolean", nullable: false),
                    enable_session_anomaly_detection = table.Column<bool>(type: "boolean", nullable: false),
                    enable_ip_reputation = table.Column<bool>(type: "boolean", nullable: false),
                    enable_geo_detection = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_security_settings", x => x.id);
                    table.ForeignKey(
                        name: "FK_security_settings_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "subscription_add_ons",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    price = table.Column<decimal>(type: "numeric", nullable: false),
                    feature_key = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_subscription_add_ons", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "subscription_plans",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    monthly_price = table.Column<decimal>(type: "numeric", nullable: false),
                    yearly_price = table.Column<decimal>(type: "numeric", nullable: false),
                    user_limit = table.Column<int>(type: "integer", nullable: false),
                    branch_limit = table.Column<int>(type: "integer", nullable: false),
                    storage_limit_gb = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    supports_ai_agents = table.Column<bool>(type: "boolean", nullable: false),
                    supports_whatsapp = table.Column<bool>(type: "boolean", nullable: false),
                    supports_fiscal = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_subscription_plans", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "system_metric_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    metric_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    value = table.Column<double>(type: "double precision", nullable: false),
                    timestamp = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    is_alert = table.Column<bool>(type: "boolean", nullable: false),
                    alert_message = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_system_metric_logs", x => x.id);
                    table.ForeignKey(
                        name: "FK_system_metric_logs_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "tenant_communication_settings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    default_quiet_hours_start = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    default_quiet_hours_end = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    enable_whatsapp = table.Column<bool>(type: "boolean", nullable: false),
                    enable_email = table.Column<bool>(type: "boolean", nullable: false),
                    enable_sms = table.Column<bool>(type: "boolean", nullable: false),
                    enable_fallback = table.Column<bool>(type: "boolean", nullable: false),
                    max_retries = table.Column<int>(type: "integer", nullable: false),
                    retry_interval_minutes = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenant_communication_settings", x => x.id);
                    table.ForeignKey(
                        name: "FK_tenant_communication_settings_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "warranty_certificates",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sale_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    warranty_start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    warranty_end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    terms = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    warranty_claimed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    warranty_claim_reason = table.Column<string>(type: "text", nullable: true),
                    claim_status = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_warranty_certificates", x => x.id);
                    table.ForeignKey(
                        name: "FK_warranty_certificates_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_warranty_certificates_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_warranty_certificates_sales_sale_id",
                        column: x => x.sale_id,
                        principalTable: "sales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_warranty_certificates_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "webhook_subscriptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    target_url = table.Column<string>(type: "text", nullable: false),
                    secret = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    subscribed_events = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    max_retry_attempts = table.Column<int>(type: "integer", nullable: false),
                    last_delivery_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    failure_count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_webhook_subscriptions", x => x.id);
                    table.ForeignKey(
                        name: "FK_webhook_subscriptions_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "communication_dead_letters",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    communication_message_id = table.Column<Guid>(type: "uuid", nullable: false),
                    channel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    event_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    recipient = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    payload_json = table.Column<string>(type: "text", nullable: false),
                    failure_reason = table.Column<string>(type: "text", nullable: true),
                    provider_name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    retry_count = table.Column<int>(type: "integer", nullable: false),
                    last_error = table.Column<string>(type: "text", nullable: true),
                    moved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    reprocessed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    repprocessed_by = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ignore_reason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_communication_dead_letters", x => x.id);
                    table.ForeignKey(
                        name: "FK_communication_dead_letters_communication_messages_communica~",
                        column: x => x.communication_message_id,
                        principalTable: "communication_messages",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_communication_dead_letters_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "link_trackings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    communication_message_id = table.Column<Guid>(type: "uuid", nullable: false),
                    original_url = table.Column<string>(type: "text", nullable: false),
                    tracking_token = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    click_count = table.Column<int>(type: "integer", nullable: false),
                    first_clicked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_clicked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_link_trackings", x => x.id);
                    table.ForeignKey(
                        name: "FK_link_trackings_communication_messages_communication_message~",
                        column: x => x.communication_message_id,
                        principalTable: "communication_messages",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_link_trackings_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "customer_portal_refresh_tokens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_portal_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "text", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    replaced_by_token_id = table.Column<Guid>(type: "uuid", nullable: true),
                    device_info = table.Column<string>(type: "text", nullable: true),
                    ip_address = table.Column<string>(type: "text", nullable: true),
                    device_fingerprint = table.Column<string>(type: "text", nullable: true),
                    last_seen_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_portal_refresh_tokens", x => x.id);
                    table.ForeignKey(
                        name: "FK_customer_portal_refresh_tokens_customer_portal_accounts_cus~",
                        column: x => x.customer_portal_account_id,
                        principalTable: "customer_portal_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_customer_portal_refresh_tokens_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "push_subscriptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_portal_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    endpoint = table.Column<string>(type: "text", nullable: false),
                    p256dh = table.Column<string>(type: "text", nullable: false),
                    auth = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    last_used_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    user_agent = table.Column<string>(type: "text", nullable: false),
                    device_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_push_subscriptions", x => x.id);
                    table.ForeignKey(
                        name: "FK_push_subscriptions_customer_portal_accounts_customer_portal~",
                        column: x => x.customer_portal_account_id,
                        principalTable: "customer_portal_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_push_subscriptions_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "customer_support_messages",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    conversation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sender = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    message_text = table.Column<string>(type: "text", nullable: false),
                    read_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_support_messages", x => x.id);
                    table.ForeignKey(
                        name: "FK_customer_support_messages_customer_support_conversations_co~",
                        column: x => x.conversation_id,
                        principalTable: "customer_support_conversations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_customer_support_messages_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "internal_admin_user_permissions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    internal_admin_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    permission_key = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_internal_admin_user_permissions", x => x.id);
                    table.ForeignKey(
                        name: "FK_internal_admin_user_permissions_internal_admin_users_intern~",
                        column: x => x.internal_admin_user_id,
                        principalTable: "internal_admin_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "installed_marketplace_apps",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    marketplace_app_id = table.Column<Guid>(type: "uuid", nullable: false),
                    installed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    installed_by = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    scopes_granted = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_installed_marketplace_apps", x => x.id);
                    table.ForeignKey(
                        name: "FK_installed_marketplace_apps_marketplace_apps_marketplace_app~",
                        column: x => x.marketplace_app_id,
                        principalTable: "marketplace_apps",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_installed_marketplace_apps_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "representative_commission_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    partner_representative_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subscription_invoice_id = table.Column<Guid>(type: "uuid", nullable: false),
                    commission_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    paid_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_representative_commission_logs", x => x.id);
                    table.ForeignKey(
                        name: "FK_representative_commission_logs_partner_representatives_part~",
                        column: x => x.partner_representative_id,
                        principalTable: "partner_representatives",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_representative_commission_logs_subscription_invoices_subscr~",
                        column: x => x.subscription_invoice_id,
                        principalTable: "subscription_invoices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tenant_subscriptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subscription_plan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    period_start = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    period_end = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_billed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenant_subscriptions", x => x.id);
                    table.ForeignKey(
                        name: "FK_tenant_subscriptions_subscription_plans_subscription_plan_id",
                        column: x => x.subscription_plan_id,
                        principalTable: "subscription_plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_tenant_subscriptions_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "webhook_delivery_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    webhook_subscription_id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    payload_json = table.Column<string>(type: "text", nullable: false),
                    status_code = table.Column<int>(type: "integer", nullable: true),
                    is_success = table.Column<bool>(type: "boolean", nullable: false),
                    attempt_count = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    correlation_id = table.Column<Guid>(type: "uuid", nullable: true),
                    duration_ms = table.Column<long>(type: "bigint", nullable: false),
                    response_body = table.Column<string>(type: "text", nullable: true),
                    next_retry_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_webhook_delivery_logs", x => x.id);
                    table.ForeignKey(
                        name: "FK_webhook_delivery_logs_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_webhook_delivery_logs_webhook_subscriptions_webhook_subscri~",
                        column: x => x.webhook_subscription_id,
                        principalTable: "webhook_subscriptions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tenant_subscription_add_ons",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_subscription_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subscription_add_on_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric", nullable: false),
                    activated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenant_subscription_add_ons", x => x.id);
                    table.ForeignKey(
                        name: "FK_tenant_subscription_add_ons_subscription_add_ons_subscripti~",
                        column: x => x.subscription_add_on_id,
                        principalTable: "subscription_add_ons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_tenant_subscription_add_ons_tenant_subscriptions_tenant_sub~",
                        column: x => x.tenant_subscription_id,
                        principalTable: "tenant_subscriptions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_subscription_invoices_tenant_id_status",
                table: "subscription_invoices",
                columns: new[] { "tenant_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_optical_work_orders_branch_id",
                table: "optical_work_orders",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_optical_work_orders_tracking_code",
                table: "optical_work_orders",
                column: "tracking_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_consent_tenant_id_consent_type",
                table: "customer_consent",
                columns: new[] { "tenant_id", "consent_type" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_consent_tenant_id_customer_id",
                table: "customer_consent",
                columns: new[] { "tenant_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "IX_api_keys_key_hash",
                table: "api_keys",
                column: "key_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_api_keys_tenant_id",
                table: "api_keys",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "IX_campaign_approvals_tenant_id_status",
                table: "campaign_approvals",
                columns: new[] { "tenant_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_chaos_simulation_logs_simulated_component",
                table: "chaos_simulation_logs",
                column: "simulated_component");

            migrationBuilder.CreateIndex(
                name: "IX_communication_dead_letters_communication_message_id",
                table: "communication_dead_letters",
                column: "communication_message_id");

            migrationBuilder.CreateIndex(
                name: "IX_communication_dead_letters_tenant_id_status",
                table: "communication_dead_letters",
                columns: new[] { "tenant_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_communication_messages_correlation_id",
                table: "communication_messages",
                column: "correlation_id");

            migrationBuilder.CreateIndex(
                name: "IX_communication_messages_customer_id",
                table: "communication_messages",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_communication_messages_tenant_id_status",
                table: "communication_messages",
                columns: new[] { "tenant_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_communication_outbox_events_tenant_id_status",
                table: "communication_outbox_events",
                columns: new[] { "tenant_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_communication_preferences_customer_id",
                table: "communication_preferences",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_communication_preferences_tenant_id_customer_id",
                table: "communication_preferences",
                columns: new[] { "tenant_id", "customer_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_communication_templates_tenant_id_event_type",
                table: "communication_templates",
                columns: new[] { "tenant_id", "event_type" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_appointments_branch_id",
                table: "customer_appointments",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_customer_appointments_customer_id",
                table: "customer_appointments",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_customer_appointments_doctor_id",
                table: "customer_appointments",
                column: "doctor_id");

            migrationBuilder.CreateIndex(
                name: "IX_customer_appointments_tenant_id_branch_id_scheduled_at",
                table: "customer_appointments",
                columns: new[] { "tenant_id", "branch_id", "scheduled_at" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_dependents_dependent_customer_id",
                table: "customer_dependents",
                column: "dependent_customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_customer_dependents_responsible_customer_id",
                table: "customer_dependents",
                column: "responsible_customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_customer_dependents_tenant_id_dependent_customer_id",
                table: "customer_dependents",
                columns: new[] { "tenant_id", "dependent_customer_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_portal_accounts_customer_id",
                table: "customer_portal_accounts",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_customer_portal_accounts_personal_qr_code",
                table: "customer_portal_accounts",
                column: "personal_qr_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_portal_accounts_tenant_id_email",
                table: "customer_portal_accounts",
                columns: new[] { "tenant_id", "email" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_portal_refresh_tokens_customer_portal_account_id",
                table: "customer_portal_refresh_tokens",
                column: "customer_portal_account_id");

            migrationBuilder.CreateIndex(
                name: "IX_customer_portal_refresh_tokens_tenant_id",
                table: "customer_portal_refresh_tokens",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "IX_customer_portal_refresh_tokens_token_hash",
                table: "customer_portal_refresh_tokens",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_support_conversations_assigned_user_id",
                table: "customer_support_conversations",
                column: "assigned_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_customer_support_conversations_customer_id",
                table: "customer_support_conversations",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_customer_support_conversations_tenant_id_customer_id",
                table: "customer_support_conversations",
                columns: new[] { "tenant_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_support_messages_conversation_id",
                table: "customer_support_messages",
                column: "conversation_id");

            migrationBuilder.CreateIndex(
                name: "IX_customer_support_messages_tenant_id",
                table: "customer_support_messages",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "IX_download_audit_logs_customer_id",
                table: "download_audit_logs",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_download_audit_logs_tenant_id",
                table: "download_audit_logs",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "IX_installed_marketplace_apps_marketplace_app_id",
                table: "installed_marketplace_apps",
                column: "marketplace_app_id");

            migrationBuilder.CreateIndex(
                name: "IX_installed_marketplace_apps_tenant_id",
                table: "installed_marketplace_apps",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "IX_internal_admin_user_permissions_internal_admin_user_id_perm~",
                table: "internal_admin_user_permissions",
                columns: new[] { "internal_admin_user_id", "permission_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_link_trackings_communication_message_id",
                table: "link_trackings",
                column: "communication_message_id");

            migrationBuilder.CreateIndex(
                name: "IX_link_trackings_tenant_id",
                table: "link_trackings",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "IX_link_trackings_tracking_token",
                table: "link_trackings",
                column: "tracking_token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_message_analytics_tenant_id_recorded_date",
                table: "message_analytics",
                columns: new[] { "tenant_id", "recorded_date" });

            migrationBuilder.CreateIndex(
                name: "IX_observability_settings_tenant_id",
                table: "observability_settings",
                column: "tenant_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pilot_feature_flags_enabled_for_tenant_feature_key",
                table: "pilot_feature_flags",
                columns: new[] { "enabled_for_tenant", "feature_key" });

            migrationBuilder.CreateIndex(
                name: "IX_provider_health_statuses_provider_name",
                table: "provider_health_statuses",
                column: "provider_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_push_subscriptions_customer_portal_account_id",
                table: "push_subscriptions",
                column: "customer_portal_account_id");

            migrationBuilder.CreateIndex(
                name: "IX_push_subscriptions_tenant_id_endpoint",
                table: "push_subscriptions",
                columns: new[] { "tenant_id", "endpoint" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_representative_commission_logs_partner_representative_id",
                table: "representative_commission_logs",
                column: "partner_representative_id");

            migrationBuilder.CreateIndex(
                name: "IX_representative_commission_logs_subscription_invoice_id",
                table: "representative_commission_logs",
                column: "subscription_invoice_id");

            migrationBuilder.CreateIndex(
                name: "IX_security_audit_events_tenant_id_event_name",
                table: "security_audit_events",
                columns: new[] { "tenant_id", "event_name" });

            migrationBuilder.CreateIndex(
                name: "IX_security_settings_tenant_id",
                table: "security_settings",
                column: "tenant_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_system_metric_logs_tenant_id_metric_name",
                table: "system_metric_logs",
                columns: new[] { "tenant_id", "metric_name" });

            migrationBuilder.CreateIndex(
                name: "IX_tenant_communication_settings_tenant_id",
                table: "tenant_communication_settings",
                column: "tenant_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tenant_subscription_add_ons_subscription_add_on_id",
                table: "tenant_subscription_add_ons",
                column: "subscription_add_on_id");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_subscription_add_ons_tenant_subscription_id",
                table: "tenant_subscription_add_ons",
                column: "tenant_subscription_id");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_subscriptions_subscription_plan_id",
                table: "tenant_subscriptions",
                column: "subscription_plan_id");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_subscriptions_tenant_id",
                table: "tenant_subscriptions",
                column: "tenant_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_warranty_certificates_customer_id",
                table: "warranty_certificates",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_warranty_certificates_product_id",
                table: "warranty_certificates",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_warranty_certificates_sale_id",
                table: "warranty_certificates",
                column: "sale_id");

            migrationBuilder.CreateIndex(
                name: "IX_warranty_certificates_tenant_id",
                table: "warranty_certificates",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "IX_webhook_delivery_logs_tenant_id_is_success",
                table: "webhook_delivery_logs",
                columns: new[] { "tenant_id", "is_success" });

            migrationBuilder.CreateIndex(
                name: "IX_webhook_delivery_logs_webhook_subscription_id",
                table: "webhook_delivery_logs",
                column: "webhook_subscription_id");

            migrationBuilder.CreateIndex(
                name: "IX_webhook_subscriptions_tenant_id",
                table: "webhook_subscriptions",
                column: "tenant_id");

            migrationBuilder.AddForeignKey(
                name: "FK_optical_work_orders_branches_branch_id",
                table: "optical_work_orders",
                column: "branch_id",
                principalTable: "branches",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_subscription_invoices_tenants_tenant_id",
                table: "subscription_invoices",
                column: "tenant_id",
                principalTable: "tenants",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_optical_work_orders_branches_branch_id",
                table: "optical_work_orders");

            migrationBuilder.DropForeignKey(
                name: "FK_subscription_invoices_tenants_tenant_id",
                table: "subscription_invoices");

            migrationBuilder.DropTable(
                name: "api_keys");

            migrationBuilder.DropTable(
                name: "campaign_approvals");

            migrationBuilder.DropTable(
                name: "chaos_simulation_logs");

            migrationBuilder.DropTable(
                name: "communication_dead_letters");

            migrationBuilder.DropTable(
                name: "communication_outbox_events");

            migrationBuilder.DropTable(
                name: "communication_preferences");

            migrationBuilder.DropTable(
                name: "communication_templates");

            migrationBuilder.DropTable(
                name: "customer_appointments");

            migrationBuilder.DropTable(
                name: "customer_dependents");

            migrationBuilder.DropTable(
                name: "customer_portal_refresh_tokens");

            migrationBuilder.DropTable(
                name: "customer_support_messages");

            migrationBuilder.DropTable(
                name: "download_audit_logs");

            migrationBuilder.DropTable(
                name: "installed_marketplace_apps");

            migrationBuilder.DropTable(
                name: "internal_admin_audit_logs");

            migrationBuilder.DropTable(
                name: "internal_admin_permissions");

            migrationBuilder.DropTable(
                name: "internal_admin_roles");

            migrationBuilder.DropTable(
                name: "internal_admin_user_permissions");

            migrationBuilder.DropTable(
                name: "link_trackings");

            migrationBuilder.DropTable(
                name: "marketplace_catalog_items");

            migrationBuilder.DropTable(
                name: "message_analytics");

            migrationBuilder.DropTable(
                name: "observability_settings");

            migrationBuilder.DropTable(
                name: "pilot_feature_flags");

            migrationBuilder.DropTable(
                name: "provider_health_statuses");

            migrationBuilder.DropTable(
                name: "push_subscriptions");

            migrationBuilder.DropTable(
                name: "representative_commission_logs");

            migrationBuilder.DropTable(
                name: "security_audit_events");

            migrationBuilder.DropTable(
                name: "security_settings");

            migrationBuilder.DropTable(
                name: "system_metric_logs");

            migrationBuilder.DropTable(
                name: "tenant_communication_settings");

            migrationBuilder.DropTable(
                name: "tenant_subscription_add_ons");

            migrationBuilder.DropTable(
                name: "warranty_certificates");

            migrationBuilder.DropTable(
                name: "webhook_delivery_logs");

            migrationBuilder.DropTable(
                name: "customer_support_conversations");

            migrationBuilder.DropTable(
                name: "marketplace_apps");

            migrationBuilder.DropTable(
                name: "internal_admin_users");

            migrationBuilder.DropTable(
                name: "communication_messages");

            migrationBuilder.DropTable(
                name: "customer_portal_accounts");

            migrationBuilder.DropTable(
                name: "partner_representatives");

            migrationBuilder.DropTable(
                name: "subscription_add_ons");

            migrationBuilder.DropTable(
                name: "tenant_subscriptions");

            migrationBuilder.DropTable(
                name: "webhook_subscriptions");

            migrationBuilder.DropTable(
                name: "subscription_plans");

            migrationBuilder.DropIndex(
                name: "IX_subscription_invoices_tenant_id_status",
                table: "subscription_invoices");

            migrationBuilder.DropIndex(
                name: "IX_optical_work_orders_branch_id",
                table: "optical_work_orders");

            migrationBuilder.DropIndex(
                name: "IX_optical_work_orders_tracking_code",
                table: "optical_work_orders");

            migrationBuilder.DropIndex(
                name: "IX_customer_consent_tenant_id_consent_type",
                table: "customer_consent");

            migrationBuilder.DropIndex(
                name: "IX_customer_consent_tenant_id_customer_id",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "pilot_tenant_status",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "allow_delivery_with_debt",
                table: "tenant_features");

            migrationBuilder.DropColumn(
                name: "billing_cycle",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "cancelled_at",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "external_invoice_id",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "grace_period_end",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "invoice_number",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "last_notification_sent_at",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "payment_link",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "payment_provider",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "pix_qr_code",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "branch_id",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "customer_signature_url",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "delivered_at",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "delivered_by",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "delivery_document",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "delivery_notes",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "delivery_recipient_name",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "quality_checked_at",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "quality_checked_by",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "quality_notes",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "quality_status",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "tracking_code",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "created_by",
                table: "optical_work_order_timelines");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "optical_work_order_timelines");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "optical_work_order_timelines");

            migrationBuilder.DropColumn(
                name: "updated_by",
                table: "optical_work_order_timelines");

            migrationBuilder.DropColumn(
                name: "consent_type",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "appointment_slot_minutes",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "max_appointments_per_slot",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "min_reschedule_hours",
                table: "branches");

            migrationBuilder.RenameColumn(
                name: "accepted_at",
                table: "customer_consent",
                newName: "consent_date");

            migrationBuilder.AddColumn<bool>(
                name: "accepts_email",
                table: "customer_consent",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "accepts_marketing",
                table: "customer_consent",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "accepts_post_sale_transactional",
                table: "customer_consent",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "accepts_sms",
                table: "customer_consent",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "accepts_whatsapp",
                table: "customer_consent",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "change_reason",
                table: "customer_consent",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "changed_by_user_id",
                table: "customer_consent",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "consent_version",
                table: "customer_consent",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ip_address",
                table: "customer_consent",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "opt_out_general",
                table: "customer_consent",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "source_channel",
                table: "customer_consent",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "updated_at",
                table: "customer_consent",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "updated_by",
                table: "customer_consent",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "user_agent",
                table: "customer_consent",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_customer_consent_tenant_id_accepts_marketing",
                table: "customer_consent",
                columns: new[] { "tenant_id", "accepts_marketing" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_consent_tenant_id_accepts_post_sale_transactional",
                table: "customer_consent",
                columns: new[] { "tenant_id", "accepts_post_sale_transactional" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_consent_tenant_id_customer_id",
                table: "customer_consent",
                columns: new[] { "tenant_id", "customer_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_consent_tenant_id_opt_out_general",
                table: "customer_consent",
                columns: new[] { "tenant_id", "opt_out_general" });
        }
    }
}
