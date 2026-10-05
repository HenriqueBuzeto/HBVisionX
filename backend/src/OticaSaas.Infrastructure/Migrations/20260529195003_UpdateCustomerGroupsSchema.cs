using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateCustomerGroupsSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Drop indexes if they exist
            migrationBuilder.Sql(@"
                DROP INDEX IF EXISTS ix_customer_groups_tenant_active;
                DROP INDEX IF EXISTS ux_customer_groups_tenant_name_not_deleted;
            ");

            // Drop foreign key constraints that depend on customer_groups primary key (if tables exist)
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'customer_group_discount_table_links') THEN
                        ALTER TABLE customer_group_discount_table_links DROP CONSTRAINT IF EXISTS fk_customer_group_discount_table_links_customer_groups_customer_group_id;
                    END IF;
                    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'customer_group_members') THEN
                        ALTER TABLE customer_group_members DROP CONSTRAINT IF EXISTS fk_customer_group_members_customer_groups_group_id;
                    END IF;
                END $$;
            ");

            // Drop primary key if it exists
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1 FROM information_schema.table_constraints 
                        WHERE table_name = 'customer_groups' 
                        AND constraint_type = 'PRIMARY KEY'
                    ) THEN
                        ALTER TABLE customer_groups DROP CONSTRAINT customer_groups_pkey CASCADE;
                    END IF;
                END $$;
            ");

            // Rename active to is_active if active exists and is_active doesn't
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1 FROM information_schema.columns 
                        WHERE table_name = 'customer_groups' AND column_name = 'active'
                    ) AND NOT EXISTS (
                        SELECT 1 FROM information_schema.columns 
                        WHERE table_name = 'customer_groups' AND column_name = 'is_active'
                    ) THEN
                        ALTER TABLE customer_groups RENAME COLUMN active TO is_active;
                    END IF;
                END $$;
            ");

            // Add is_deleted column if it doesn't exist
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1 FROM information_schema.columns 
                        WHERE table_name = 'customer_groups' AND column_name = 'is_deleted'
                    ) THEN
                        ALTER TABLE customer_groups ADD COLUMN is_deleted boolean NOT NULL DEFAULT false;
                    END IF;
                END $$;
            ");

            // Add deleted_by column if it doesn't exist
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1 FROM information_schema.columns 
                        WHERE table_name = 'customer_groups' AND column_name = 'deleted_by'
                    ) THEN
                        ALTER TABLE customer_groups ADD COLUMN deleted_by uuid;
                    END IF;
                END $$;
            ");

            migrationBuilder.AlterColumn<DateTime>(
                name: "updated_at",
                table: "customer_groups",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone",
                oldDefaultValueSql: "now()");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "customer_groups",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "description",
                table: "customer_groups",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "created_by",
                table: "customer_groups",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "created_at",
                table: "customer_groups",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone",
                oldDefaultValueSql: "now()");

            migrationBuilder.AlterColumn<Guid>(
                name: "id",
                table: "customer_groups",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldDefaultValueSql: "gen_random_uuid()");

            migrationBuilder.AddPrimaryKey(
                name: "PK_customer_groups",
                table: "customer_groups",
                column: "id");

            // Recreate foreign key constraints (if tables exist)
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF to_regclass('public.customer_group_discount_table_links') IS NOT NULL THEN
                        IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conrelid = to_regclass('public.customer_group_discount_table_links') AND contype = 'f' AND conname LIKE '%customer%') THEN
                            ALTER TABLE customer_group_discount_table_links 
                            ADD CONSTRAINT fk_cgdtl_customer_groups 
                            FOREIGN KEY (customer_group_id) REFERENCES customer_groups(id) ON DELETE CASCADE;
                        END IF;
                    END IF;

                    IF to_regclass('public.customer_group_members') IS NOT NULL THEN
                        IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conrelid = to_regclass('public.customer_group_members') AND contype = 'f' AND conname LIKE '%group%') THEN
                            ALTER TABLE customer_group_members 
                            ADD CONSTRAINT fk_cgm_customer_groups 
                            FOREIGN KEY (group_id) REFERENCES customer_groups(id) ON DELETE CASCADE;
                        END IF;
                    END IF;
                END $$;
            ");

            migrationBuilder.CreateIndex(
                name: "ix_customer_groups_tenant_name_deleted",
                table: "customer_groups",
                columns: new[] { "tenant_id", "name", "is_deleted" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_customer_groups",
                table: "customer_groups");

            migrationBuilder.DropIndex(
                name: "ix_customer_groups_tenant_name_deleted",
                table: "customer_groups");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                table: "customer_groups");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "customer_groups");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                table: "customer_groups");

            migrationBuilder.RenameColumn(
                name: "is_active",
                table: "customer_groups",
                newName: "active");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "updated_at",
                table: "customer_groups",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "customer_groups",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "description",
                table: "customer_groups",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "created_by",
                table: "customer_groups",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "created_at",
                table: "customer_groups",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "id",
                table: "customer_groups",
                type: "uuid",
                nullable: false,
                defaultValueSql: "gen_random_uuid()",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddPrimaryKey(
                name: "pk_customer_groups",
                table: "customer_groups",
                column: "id");

            migrationBuilder.CreateIndex(
                name: "ix_customer_groups_tenant_active",
                table: "customer_groups",
                columns: new[] { "tenant_id", "active" });

            migrationBuilder.CreateIndex(
                name: "ux_customer_groups_tenant_name_not_deleted",
                table: "customer_groups",
                columns: new[] { "tenant_id", "name" },
                unique: true,
                filter: "deleted_at IS NULL");
        }
    }
}
