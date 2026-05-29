using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCashSessionMetadataFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CashId",
                table: "cash_sessions",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CashLabel",
                table: "cash_sessions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Dictionary<string, long>>(
                name: "InitialByMethodCents",
                table: "cash_sessions",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OperatorName",
                table: "cash_sessions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OperatorUserId",
                table: "cash_sessions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Shift",
                table: "cash_sessions",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CashId",
                table: "cash_sessions");

            migrationBuilder.DropColumn(
                name: "CashLabel",
                table: "cash_sessions");

            migrationBuilder.DropColumn(
                name: "InitialByMethodCents",
                table: "cash_sessions");

            migrationBuilder.DropColumn(
                name: "OperatorName",
                table: "cash_sessions");

            migrationBuilder.DropColumn(
                name: "OperatorUserId",
                table: "cash_sessions");

            migrationBuilder.DropColumn(
                name: "Shift",
                table: "cash_sessions");
        }
    }
}
