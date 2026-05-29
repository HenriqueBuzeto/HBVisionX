using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations;

public partial class Phase2SalesCore : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- Sequence + function for human-readable sale number
CREATE SEQUENCE IF NOT EXISTS public.sale_number_seq;

CREATE OR REPLACE FUNCTION public.fn_generate_sale_number()
RETURNS text
LANGUAGE plpgsql
AS $$
DECLARE
    n bigint;
BEGIN
    n := nextval('public.sale_number_seq');
    RETURN to_char(now(), 'YYYYMMDD') || '-' || lpad(n::text, 6, '0');
END;
$$;

-- cash_registers
CREATE TABLE IF NOT EXISTS public.cash_registers (
    id uuid NOT NULL DEFAULT gen_random_uuid(),
    tenant_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    code text NOT NULL,
    name text NOT NULL,
    status text NOT NULL DEFAULT 'active',
    created_at timestamptz NOT NULL DEFAULT now(),
    created_by uuid NULL,
    updated_at timestamptz NOT NULL DEFAULT now(),
    updated_by uuid NULL,
    deleted_at timestamptz NULL,
    CONSTRAINT pk_cash_registers PRIMARY KEY (id),
    CONSTRAINT fk_cash_registers_branches_branch_id FOREIGN KEY (branch_id) REFERENCES public.branches(id) ON DELETE RESTRICT,
    CONSTRAINT ck_cash_registers_status_valid CHECK (status IN ('active','inactive'))
);

CREATE INDEX IF NOT EXISTS ix_cash_registers_tenant_id_branch_id
    ON public.cash_registers (tenant_id, branch_id);

CREATE UNIQUE INDEX IF NOT EXISTS ux_cash_registers_tenant_id_branch_id_code_active
    ON public.cash_registers (tenant_id, branch_id, code)
    WHERE deleted_at IS NULL;

-- sales
CREATE TABLE IF NOT EXISTS public.sales (
    id uuid NOT NULL DEFAULT gen_random_uuid(),
    tenant_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    sale_number text NULL,
    type text NOT NULL,
    status text NOT NULL,
    customer_id uuid NULL,
    doctor_id uuid NULL,
    seller_user_id uuid NULL,
    subtotal_amount numeric(12,2) NOT NULL DEFAULT 0,
    discount_amount numeric(12,2) NOT NULL DEFAULT 0,
    total_amount numeric(12,2) NOT NULL,
    notes text NULL,
    sold_at timestamptz NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    created_by uuid NULL,
    updated_at timestamptz NOT NULL DEFAULT now(),
    updated_by uuid NULL,
    deleted_at timestamptz NULL,
    CONSTRAINT pk_sales PRIMARY KEY (id),
    CONSTRAINT fk_sales_branches_branch_id FOREIGN KEY (branch_id) REFERENCES public.branches(id) ON DELETE RESTRICT,
    CONSTRAINT fk_sales_customers_customer_id FOREIGN KEY (customer_id) REFERENCES public.customers(id) ON DELETE SET NULL,
    CONSTRAINT fk_sales_doctors_doctor_id FOREIGN KEY (doctor_id) REFERENCES public.doctors(id) ON DELETE SET NULL,
    CONSTRAINT fk_sales_users_seller_user_id FOREIGN KEY (seller_user_id) REFERENCES public.users(id) ON DELETE SET NULL,
    CONSTRAINT ck_sales_type_valid CHECK (type IN ('sale','quote','consignment','conditional')),
    CONSTRAINT ck_sales_status_valid CHECK (status IN ('draft','completed','cancelled')),
    CONSTRAINT ck_sales_amounts_nonnegative CHECK (subtotal_amount >= 0 AND discount_amount >= 0 AND total_amount >= 0)
);

CREATE INDEX IF NOT EXISTS ix_sales_tenant_id
    ON public.sales (tenant_id);

CREATE INDEX IF NOT EXISTS ix_sales_tenant_id_created_at_desc
    ON public.sales (tenant_id, created_at DESC);

CREATE INDEX IF NOT EXISTS ix_sales_tenant_id_branch_id_created_at_desc
    ON public.sales (tenant_id, branch_id, created_at DESC);

CREATE INDEX IF NOT EXISTS ix_sales_tenant_id_status_created_at_desc
    ON public.sales (tenant_id, status, created_at DESC);

-- sale_items
CREATE TABLE IF NOT EXISTS public.sale_items (
    id uuid NOT NULL DEFAULT gen_random_uuid(),
    tenant_id uuid NOT NULL,
    sale_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    product_id uuid NULL,
    description text NOT NULL,
    quantity numeric(12,3) NOT NULL,
    unit_price numeric(12,2) NOT NULL,
    line_total numeric(12,2) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    created_by uuid NULL,
    updated_at timestamptz NOT NULL DEFAULT now(),
    updated_by uuid NULL,
    deleted_at timestamptz NULL,
    CONSTRAINT pk_sale_items PRIMARY KEY (id),
    CONSTRAINT fk_sale_items_sales_sale_id FOREIGN KEY (sale_id) REFERENCES public.sales(id) ON DELETE CASCADE,
    CONSTRAINT fk_sale_items_branches_branch_id FOREIGN KEY (branch_id) REFERENCES public.branches(id) ON DELETE RESTRICT,
    CONSTRAINT fk_sale_items_products_product_id FOREIGN KEY (product_id) REFERENCES public.products(id) ON DELETE SET NULL,
    CONSTRAINT ck_sale_items_quantity_positive CHECK (quantity > 0),
    CONSTRAINT ck_sale_items_totals_nonnegative CHECK (unit_price >= 0 AND line_total >= 0)
);

CREATE INDEX IF NOT EXISTS ix_sale_items_sale_id
    ON public.sale_items (sale_id);

CREATE INDEX IF NOT EXISTS ix_sale_items_tenant_id_branch_id
    ON public.sale_items (tenant_id, branch_id);

CREATE INDEX IF NOT EXISTS ix_sale_items_tenant_id_product_id
    ON public.sale_items (tenant_id, product_id)
    WHERE product_id IS NOT NULL;

-- sale_payments
CREATE TABLE IF NOT EXISTS public.sale_payments (
    id uuid NOT NULL DEFAULT gen_random_uuid(),
    tenant_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    sale_id uuid NOT NULL,
    cash_session_id uuid NULL,
    method text NOT NULL,
    amount numeric(12,2) NOT NULL,
    paid_at timestamptz NOT NULL DEFAULT now(),
    provider_ref text NULL,
    notes text NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    created_by uuid NULL,
    CONSTRAINT pk_sale_payments PRIMARY KEY (id),
    CONSTRAINT fk_sale_payments_sales_sale_id FOREIGN KEY (sale_id) REFERENCES public.sales(id) ON DELETE CASCADE,
    CONSTRAINT fk_sale_payments_branches_branch_id FOREIGN KEY (branch_id) REFERENCES public.branches(id) ON DELETE RESTRICT,
    CONSTRAINT fk_sale_payments_cash_sessions_cash_session_id FOREIGN KEY (cash_session_id) REFERENCES public.cash_sessions(id) ON DELETE SET NULL,
    CONSTRAINT ck_sale_payments_amount_positive CHECK (amount > 0),
    CONSTRAINT ck_sale_payments_method_valid CHECK (method IN ('pix','cash','card','transfer','boleto','other'))
);

CREATE INDEX IF NOT EXISTS ix_sale_payments_sale_id
    ON public.sale_payments (sale_id);

CREATE INDEX IF NOT EXISTS ix_sale_payments_tenant_id_branch_id_paid_at_desc
    ON public.sale_payments (tenant_id, branch_id, paid_at DESC);

CREATE INDEX IF NOT EXISTS ix_sale_payments_tenant_id_method_paid_at_desc
    ON public.sale_payments (tenant_id, method, paid_at DESC);

-- sale_status_history
CREATE TABLE IF NOT EXISTS public.sale_status_history (
    id uuid NOT NULL DEFAULT gen_random_uuid(),
    tenant_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    sale_id uuid NOT NULL,
    from_status text NULL,
    to_status text NOT NULL,
    reason text NULL,
    changed_at timestamptz NOT NULL DEFAULT now(),
    changed_by uuid NULL,
    CONSTRAINT pk_sale_status_history PRIMARY KEY (id),
    CONSTRAINT fk_sale_status_history_sales_sale_id FOREIGN KEY (sale_id) REFERENCES public.sales(id) ON DELETE CASCADE,
    CONSTRAINT fk_sale_status_history_branches_branch_id FOREIGN KEY (branch_id) REFERENCES public.branches(id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS ix_sale_status_history_sale_id_changed_at_desc
    ON public.sale_status_history (sale_id, changed_at DESC);

CREATE INDEX IF NOT EXISTS ix_sale_status_history_tenant_id_branch_id_changed_at_desc
    ON public.sale_status_history (tenant_id, branch_id, changed_at DESC);

-- Views for analytics/KPIs
CREATE OR REPLACE VIEW public.vw_sales_daily_summary AS
SELECT
    s.tenant_id,
    s.branch_id,
    (s.created_at AT TIME ZONE 'UTC')::date AS day,
    count(*)::bigint AS sales_count,
    count(distinct s.customer_id)::bigint AS customers_count,
    count(distinct s.doctor_id)::bigint AS doctors_count,
    coalesce(sum(si.quantity), 0)::numeric(18,3) AS items_qty_sum,
    coalesce(sum(s.total_amount), 0)::numeric(18,2) AS total_amount_sum
FROM public.sales s
LEFT JOIN public.sale_items si ON si.sale_id = s.id
WHERE s.deleted_at IS NULL
GROUP BY s.tenant_id, s.branch_id, (s.created_at AT TIME ZONE 'UTC')::date;

CREATE OR REPLACE VIEW public.vw_payment_mix_30d AS
WITH totals AS (
    SELECT
        tenant_id,
        branch_id,
        sum(amount)::numeric(18,2) AS total_amount
    FROM public.sale_payments
    WHERE paid_at >= now() - interval '30 days'
    GROUP BY tenant_id, branch_id
)
SELECT
    p.tenant_id,
    p.branch_id,
    p.method,
    sum(p.amount)::numeric(18,2) AS amount_sum,
    CASE WHEN t.total_amount > 0 THEN (sum(p.amount) / t.total_amount)::numeric(7,4) ELSE 0 END AS pct
FROM public.sale_payments p
JOIN totals t ON t.tenant_id = p.tenant_id AND t.branch_id = p.branch_id
WHERE p.paid_at >= now() - interval '30 days'
GROUP BY p.tenant_id, p.branch_id, p.method, t.total_amount;
");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
DROP VIEW IF EXISTS public.vw_payment_mix_30d;
DROP VIEW IF EXISTS public.vw_sales_daily_summary;

DROP TABLE IF EXISTS public.sale_status_history;
DROP TABLE IF EXISTS public.sale_payments;
DROP TABLE IF EXISTS public.sale_items;
DROP TABLE IF EXISTS public.sales;
DROP TABLE IF EXISTS public.cash_registers;

DROP FUNCTION IF EXISTS public.fn_generate_sale_number();
DROP SEQUENCE IF EXISTS public.sale_number_seq;
");
    }
}
