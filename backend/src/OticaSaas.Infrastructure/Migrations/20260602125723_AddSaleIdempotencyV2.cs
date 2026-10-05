using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleIdempotencyV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS public.sale_idempotency (
    id uuid NOT NULL DEFAULT gen_random_uuid(),
    tenant_id uuid NOT NULL,
    sale_id uuid NOT NULL,
    idempotency_key text NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_sale_idempotency PRIMARY KEY (id),
    CONSTRAINT fk_sale_idempotency_sales_sale_id FOREIGN KEY (sale_id) REFERENCES public.sales(id) ON DELETE CASCADE
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_sale_idempotency_tenant_key
    ON public.sale_idempotency (tenant_id, idempotency_key);

CREATE INDEX IF NOT EXISTS ix_sale_idempotency_sale_id
    ON public.sale_idempotency (sale_id);
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS public.sale_idempotency;
");
        }
    }
}
