using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCrmConversationsAndMessages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS crm_messages CASCADE;
DROP TABLE IF EXISTS crm_conversations CASCADE;
");

            migrationBuilder.CreateTable(
                name: "crm_conversations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    channel = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    phone_number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    priority = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    assigned_to_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    last_message_id = table.Column<Guid>(type: "uuid", nullable: true),
                    message_count = table.Column<int>(type: "integer", nullable: false),
                    last_message_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_activity_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    classification = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    estimated_value = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    closed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_conversations", x => x.id);
                    table.ForeignKey(
                        name: "FK_crm_conversations_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_crm_conversations_users_assigned_to_user_id",
                        column: x => x.assigned_to_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "crm_messages",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    conversation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    direction = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    channel = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    content = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: false),
                    external_message_id = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    error_message = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    classification = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    classification_confidence = table.Column<decimal>(type: "numeric(5,4)", nullable: true),
                    is_automated = table.Column<bool>(type: "boolean", nullable: false),
                    automation_id = table.Column<Guid>(type: "uuid", nullable: true),
                    sent_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    sent_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    delivered_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    read_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_messages", x => x.id);
                    table.ForeignKey(
                        name: "FK_crm_messages_crm_conversations_conversation_id",
                        column: x => x.conversation_id,
                        principalTable: "crm_conversations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_crm_messages_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_crm_messages_users_sent_by_user_id",
                        column: x => x.sent_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_crm_conversations_assigned_to_user_id",
                table: "crm_conversations",
                column: "assigned_to_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_crm_conversations_customer_id",
                table: "crm_conversations",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_crm_conversations_tenant_customer",
                table: "crm_conversations",
                columns: new[] { "tenant_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_conversations_tenant_last_activity",
                table: "crm_conversations",
                columns: new[] { "tenant_id", "last_activity_at" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_conversations_tenant_phone",
                table: "crm_conversations",
                columns: new[] { "tenant_id", "phone_number" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_conversations_tenant_status",
                table: "crm_conversations",
                columns: new[] { "tenant_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_crm_messages_conversation_id",
                table: "crm_messages",
                column: "conversation_id");

            migrationBuilder.CreateIndex(
                name: "IX_crm_messages_customer_id",
                table: "crm_messages",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_crm_messages_sent_by_user_id",
                table: "crm_messages",
                column: "sent_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_crm_messages_tenant_conversation",
                table: "crm_messages",
                columns: new[] { "tenant_id", "conversation_id" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_messages_tenant_customer",
                table: "crm_messages",
                columns: new[] { "tenant_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_messages_tenant_external_id",
                table: "crm_messages",
                columns: new[] { "tenant_id", "external_message_id" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_messages_tenant_sent_at",
                table: "crm_messages",
                columns: new[] { "tenant_id", "sent_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "crm_messages");

            migrationBuilder.DropTable(
                name: "crm_conversations");
        }
    }
}
