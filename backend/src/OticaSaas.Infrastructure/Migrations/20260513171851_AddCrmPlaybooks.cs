using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCrmPlaybooks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS crm_playbook_step_executions CASCADE;
DROP TABLE IF EXISTS crm_playbook_steps CASCADE;
DROP TABLE IF EXISTS crm_playbook_enrollments CASCADE;
DROP TABLE IF EXISTS crm_playbooks CASCADE;
");

            migrationBuilder.CreateTable(
                name: "crm_playbooks",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    trigger_condition = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    priority = table.Column<int>(type: "integer", nullable: false),
                    cooldown_days_per_customer = table.Column<int>(type: "integer", nullable: false),
                    requires_human_approval = table.Column<bool>(type: "boolean", nullable: false),
                    quiet_hour_start = table.Column<int>(type: "integer", nullable: true),
                    quiet_hour_end = table.Column<int>(type: "integer", nullable: true),
                    pause_on_customer_response = table.Column<bool>(type: "boolean", nullable: false),
                    total_enrollments = table.Column<int>(type: "integer", nullable: false),
                    completed_enrollments = table.Column<int>(type: "integer", nullable: false),
                    generated_revenue = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_playbooks", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "crm_playbook_enrollments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    playbook_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    current_step_index = table.Column<int>(type: "integer", nullable: false),
                    enrolled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    paused_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    pause_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    failure_reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    customer_responded = table.Column<bool>(type: "boolean", nullable: false),
                    first_response_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    conversion_sale_id = table.Column<Guid>(type: "uuid", nullable: true),
                    generated_revenue = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_playbook_enrollments", x => x.id);
                    table.ForeignKey(
                        name: "FK_crm_playbook_enrollments_crm_playbooks_playbook_id",
                        column: x => x.playbook_id,
                        principalTable: "crm_playbooks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_crm_playbook_enrollments_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "crm_playbook_steps",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    playbook_id = table.Column<Guid>(type: "uuid", nullable: false),
                    order = table.Column<int>(type: "integer", nullable: false),
                    day_offset = table.Column<int>(type: "integer", nullable: false),
                    type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    message_template = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    use_nba_message = table.Column<bool>(type: "boolean", nullable: false),
                    channel = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    requires_human_action = table.Column<bool>(type: "boolean", nullable: false),
                    assignment_instruction = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    condition_expression = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_playbook_steps", x => x.id);
                    table.ForeignKey(
                        name: "FK_crm_playbook_steps_crm_playbooks_playbook_id",
                        column: x => x.playbook_id,
                        principalTable: "crm_playbooks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "crm_playbook_step_executions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    enrollment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    step_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    message = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    phone_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    external_message_id = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    scheduled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    sent_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    delivered_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    read_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    requires_human_action = table.Column<bool>(type: "boolean", nullable: false),
                    assigned_to_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    assigned_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    conversion_sale_id = table.Column<Guid>(type: "uuid", nullable: true),
                    generated_revenue = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_playbook_step_executions", x => x.id);
                    table.ForeignKey(
                        name: "FK_crm_playbook_step_executions_crm_playbook_enrollments_enrol~",
                        column: x => x.enrollment_id,
                        principalTable: "crm_playbook_enrollments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_crm_playbook_step_executions_crm_playbook_steps_step_id",
                        column: x => x.step_id,
                        principalTable: "crm_playbook_steps",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_crm_playbook_step_executions_users_assigned_to_user_id",
                        column: x => x.assigned_to_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_crm_playbook_enrollments_customer_id",
                table: "crm_playbook_enrollments",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_crm_playbook_enrollments_playbook_id",
                table: "crm_playbook_enrollments",
                column: "playbook_id");

            migrationBuilder.CreateIndex(
                name: "ix_crm_playbook_enrollments_tenant_customer",
                table: "crm_playbook_enrollments",
                columns: new[] { "tenant_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_playbook_enrollments_tenant_playbook",
                table: "crm_playbook_enrollments",
                columns: new[] { "tenant_id", "playbook_id" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_playbook_enrollments_tenant_status",
                table: "crm_playbook_enrollments",
                columns: new[] { "tenant_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ux_crm_playbook_enrollments_tenant_customer_playbook",
                table: "crm_playbook_enrollments",
                columns: new[] { "tenant_id", "customer_id", "playbook_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_crm_playbook_step_executions_assigned_to_user_id",
                table: "crm_playbook_step_executions",
                column: "assigned_to_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_crm_playbook_step_executions_enrollment_id",
                table: "crm_playbook_step_executions",
                column: "enrollment_id");

            migrationBuilder.CreateIndex(
                name: "IX_crm_playbook_step_executions_step_id",
                table: "crm_playbook_step_executions",
                column: "step_id");

            migrationBuilder.CreateIndex(
                name: "ix_crm_playbook_step_executions_tenant_enrollment",
                table: "crm_playbook_step_executions",
                columns: new[] { "tenant_id", "enrollment_id" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_playbook_step_executions_tenant_status",
                table: "crm_playbook_step_executions",
                columns: new[] { "tenant_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_playbook_step_executions_tenant_step",
                table: "crm_playbook_step_executions",
                columns: new[] { "tenant_id", "step_id" });

            migrationBuilder.CreateIndex(
                name: "ux_crm_playbook_step_executions_tenant_enrollment_step",
                table: "crm_playbook_step_executions",
                columns: new[] { "tenant_id", "enrollment_id", "step_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_crm_playbook_steps_playbook_id",
                table: "crm_playbook_steps",
                column: "playbook_id");

            migrationBuilder.CreateIndex(
                name: "ix_crm_playbook_steps_tenant_playbook",
                table: "crm_playbook_steps",
                columns: new[] { "tenant_id", "playbook_id" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_playbook_steps_tenant_playbook_order",
                table: "crm_playbook_steps",
                columns: new[] { "tenant_id", "playbook_id", "order" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_playbooks_tenant_active",
                table: "crm_playbooks",
                columns: new[] { "tenant_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_playbooks_trigger_condition",
                table: "crm_playbooks",
                column: "trigger_condition");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "crm_playbook_step_executions");

            migrationBuilder.DropTable(
                name: "crm_playbook_enrollments");

            migrationBuilder.DropTable(
                name: "crm_playbook_steps");

            migrationBuilder.DropTable(
                name: "crm_playbooks");
        }
    }
}
