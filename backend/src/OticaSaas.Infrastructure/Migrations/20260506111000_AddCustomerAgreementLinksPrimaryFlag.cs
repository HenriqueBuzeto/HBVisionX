using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations;

public partial class AddCustomerAgreementLinksPrimaryFlag : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
ALTER TABLE public.customer_agreement_links
    ADD COLUMN IF NOT EXISTS is_primary boolean NOT NULL DEFAULT false;

CREATE UNIQUE INDEX IF NOT EXISTS ux_customer_agreement_links_tenant_customer_primary_active_not_deleted
    ON public.customer_agreement_links (tenant_id, customer_id)
    WHERE deleted_at IS NULL AND active AND is_primary;
");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
DROP INDEX IF EXISTS ux_customer_agreement_links_tenant_customer_primary_active_not_deleted;

ALTER TABLE public.customer_agreement_links
    DROP COLUMN IF EXISTS is_primary;
");
    }
}
