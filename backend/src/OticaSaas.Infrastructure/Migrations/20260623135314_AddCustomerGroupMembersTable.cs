using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerGroupMembersTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                CREATE TABLE IF NOT EXISTS public.customer_group_members (
                    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                    tenant_id uuid NOT NULL,
                    customer_id uuid NOT NULL,
                    group_id uuid NOT NULL,
                    active boolean NOT NULL DEFAULT true,
                    created_at timestamptz NOT NULL DEFAULT now(),
                    created_by uuid NULL,
                    updated_at timestamptz NOT NULL DEFAULT now(),
                    updated_by uuid NULL,
                    deleted_at timestamptz NULL,
                    CONSTRAINT fk_customer_group_member_links_customers_customer_id FOREIGN KEY (customer_id) REFERENCES public.customers (id) ON DELETE CASCADE,
                    CONSTRAINT fk_customer_group_members_customer_groups_group_id FOREIGN KEY (group_id) REFERENCES public.customer_groups (id) ON DELETE CASCADE
                );

                CREATE INDEX IF NOT EXISTS ix_customer_group_member_links_tenant_customer_id 
                    ON public.customer_group_members (tenant_id, customer_id);

                CREATE INDEX IF NOT EXISTS ix_customer_group_member_links_tenant_group_id 
                    ON public.customer_group_members (tenant_id, group_id);

                CREATE UNIQUE INDEX IF NOT EXISTS ux_customer_group_members_tenant_customer_group_not_deleted 
                    ON public.customer_group_members (tenant_id, customer_id, group_id)
                    WHERE deleted_at IS NULL;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                DROP INDEX IF EXISTS ux_customer_group_members_tenant_customer_group_not_deleted;
                DROP INDEX IF EXISTS ix_customer_group_member_links_tenant_group_id;
                DROP INDEX IF EXISTS ix_customer_group_member_links_tenant_customer_id;
                DROP TABLE IF EXISTS public.customer_group_members;
            ");
        }
    }
}
