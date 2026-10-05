using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAgreementColumnsToOpticalServiceOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS agreement_id uuid NULL;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS agreement_name_snapshot text NULL;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS agreement_rule_snapshot text NULL;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS pricing_decision_snapshot_id uuid NULL;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS commercial_snapshot_version integer NOT NULL DEFAULT 1;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS commercial_frozen_at timestamp with time zone NULL;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS seller_profile_id uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS origin_draft_id uuid NULL;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS gross_amount numeric(12,2) NOT NULL DEFAULT 0.00;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS discount_amount numeric(12,2) NOT NULL DEFAULT 0.00;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS net_amount numeric(12,2) NOT NULL DEFAULT 0.00;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE optical_service_orders DROP COLUMN IF EXISTS agreement_id;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders DROP COLUMN IF EXISTS agreement_name_snapshot;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders DROP COLUMN IF EXISTS agreement_rule_snapshot;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders DROP COLUMN IF EXISTS pricing_decision_snapshot_id;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders DROP COLUMN IF EXISTS commercial_snapshot_version;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders DROP COLUMN IF EXISTS commercial_frozen_at;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders DROP COLUMN IF EXISTS seller_profile_id;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders DROP COLUMN IF EXISTS origin_draft_id;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders DROP COLUMN IF EXISTS gross_amount;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders DROP COLUMN IF EXISTS discount_amount;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders DROP COLUMN IF EXISTS net_amount;");
        }
    }
}
