using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations;

public partial class AddCustomerOriginBranchId : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
ALTER TABLE IF EXISTS public.customers
    ADD COLUMN IF NOT EXISTS origin_branch_id uuid NULL;

CREATE INDEX IF NOT EXISTS ix_customers_tenant_origin_branch_created_at_desc
    ON public.customers (tenant_id, origin_branch_id, created_at DESC);

ALTER TABLE IF EXISTS public.customers
    ADD CONSTRAINT IF NOT EXISTS fk_customers_origin_branch
    FOREIGN KEY (origin_branch_id) REFERENCES public.branches (id)
    ON DELETE RESTRICT;
");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
ALTER TABLE IF EXISTS public.customers
    DROP CONSTRAINT IF EXISTS fk_customers_origin_branch;

DROP INDEX IF EXISTS public.ix_customers_tenant_origin_branch_created_at_desc;

ALTER TABLE IF EXISTS public.customers
    DROP COLUMN IF EXISTS origin_branch_id;
");
    }
}
