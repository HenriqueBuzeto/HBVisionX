using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using OticaSaas.Infrastructure.Persistence;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20260505165500_AddCustomerCommercialRulesCore")]
public partial class AddCustomerCommercialRulesCore : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
DROP TABLE IF EXISTS public.customer_credit_limits CASCADE;
DROP TABLE IF EXISTS public.customer_blocks CASCADE;
DROP TABLE IF EXISTS public.customer_agreement_links CASCADE;
DROP TABLE IF EXISTS public.customer_agreements CASCADE;

CREATE TABLE IF NOT EXISTS public.customer_agreements (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id uuid NOT NULL,
    name text NOT NULL,
    code text NULL,
    description text NULL,
    discount_type text NOT NULL DEFAULT 'percentage',
    discount_value numeric(18,2) NULL,
    requires_authorization boolean NOT NULL DEFAULT false,
    requires_card_number boolean NOT NULL DEFAULT false,
    validity_start date NULL,
    validity_end date NULL,
    max_discount_percentage numeric(9,4) NULL,
    active boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now(),
    created_by uuid NULL,
    updated_at timestamptz NOT NULL DEFAULT now(),
    updated_by uuid NULL,
    deleted_at timestamptz NULL
);

ALTER TABLE public.customer_agreements
    DROP CONSTRAINT IF EXISTS ck_customer_agreements_discount_type_valid;
ALTER TABLE public.customer_agreements
    ADD CONSTRAINT ck_customer_agreements_discount_type_valid
    CHECK (discount_type IN ('percentage','fixed_value','price_table','custom'));

CREATE INDEX IF NOT EXISTS ix_customer_agreements_tenant_id
    ON public.customer_agreements (tenant_id);

CREATE INDEX IF NOT EXISTS ix_customer_agreements_tenant_active_not_deleted
    ON public.customer_agreements (tenant_id, active)
    WHERE deleted_at IS NULL;

CREATE INDEX IF NOT EXISTS ix_customer_agreements_tenant_name_not_deleted
    ON public.customer_agreements (tenant_id, name)
    WHERE deleted_at IS NULL;

CREATE UNIQUE INDEX IF NOT EXISTS ux_customer_agreements_tenant_code_not_deleted
    ON public.customer_agreements (tenant_id, code)
    WHERE deleted_at IS NULL AND code IS NOT NULL;


CREATE TABLE IF NOT EXISTS public.customer_agreement_links (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    agreement_id uuid NOT NULL,
    card_number text NULL,
    valid_until date NULL,
    active boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now(),
    created_by uuid NULL,
    updated_at timestamptz NOT NULL DEFAULT now(),
    updated_by uuid NULL,
    deleted_at timestamptz NULL
);

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_constraint
        WHERE conname = 'fk_customer_agreement_links_customers_customer_id'
    ) THEN
        ALTER TABLE public.customer_agreement_links
            ADD CONSTRAINT fk_customer_agreement_links_customers_customer_id
            FOREIGN KEY (customer_id)
            REFERENCES public.customers(id)
            ON DELETE RESTRICT;
    END IF;

    IF NOT EXISTS (
        SELECT 1
        FROM pg_constraint
        WHERE conname = 'fk_customer_agreement_links_customer_agreements_agreement_id'
    ) THEN
        ALTER TABLE public.customer_agreement_links
            ADD CONSTRAINT fk_customer_agreement_links_customer_agreements_agreement_id
            FOREIGN KEY (agreement_id)
            REFERENCES public.customer_agreements(id)
            ON DELETE RESTRICT;
    END IF;
END $$;

CREATE INDEX IF NOT EXISTS ix_customer_agreement_links_tenant_id
    ON public.customer_agreement_links (tenant_id);

CREATE UNIQUE INDEX IF NOT EXISTS ux_customer_agreement_links_tenant_customer_agreement_not_deleted
    ON public.customer_agreement_links (tenant_id, customer_id, agreement_id)
    WHERE deleted_at IS NULL;

CREATE INDEX IF NOT EXISTS ix_customer_agreement_links_tenant_customer_active_not_deleted
    ON public.customer_agreement_links (tenant_id, customer_id, active)
    WHERE deleted_at IS NULL;


CREATE TABLE IF NOT EXISTS public.customer_blocks (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    block_type text NOT NULL DEFAULT 'manual',
    reason text NULL,
    severity text NOT NULL DEFAULT 'warning',
    starts_at timestamptz NULL,
    ends_at timestamptz NULL,
    created_by_user_id uuid NULL,
    released_by_user_id uuid NULL,
    released_at timestamptz NULL,
    active boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now(),
    created_by uuid NULL,
    updated_at timestamptz NOT NULL DEFAULT now(),
    updated_by uuid NULL,
    deleted_at timestamptz NULL
);

ALTER TABLE public.customer_blocks
    DROP CONSTRAINT IF EXISTS ck_customer_blocks_severity_valid;
ALTER TABLE public.customer_blocks
    ADD CONSTRAINT ck_customer_blocks_severity_valid
    CHECK (severity IN ('warning','block_sale','block_credit','block_all'));

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_constraint
        WHERE conname = 'fk_customer_blocks_customers_customer_id'
    ) THEN
        ALTER TABLE public.customer_blocks
            ADD CONSTRAINT fk_customer_blocks_customers_customer_id
            FOREIGN KEY (customer_id)
            REFERENCES public.customers(id)
            ON DELETE RESTRICT;
    END IF;
END $$;

CREATE INDEX IF NOT EXISTS ix_customer_blocks_tenant_id
    ON public.customer_blocks (tenant_id);

CREATE INDEX IF NOT EXISTS ix_customer_blocks_tenant_customer_not_deleted
    ON public.customer_blocks (tenant_id, customer_id)
    WHERE deleted_at IS NULL;

CREATE INDEX IF NOT EXISTS ix_customer_blocks_tenant_customer_active_not_deleted
    ON public.customer_blocks (tenant_id, customer_id, active)
    WHERE deleted_at IS NULL;


CREATE TABLE IF NOT EXISTS public.customer_credit_limits (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    credit_limit numeric(18,2) NOT NULL DEFAULT 0,
    allow_over_limit boolean NOT NULL DEFAULT false,
    requires_approval_over_limit boolean NOT NULL DEFAULT false,
    review_date date NULL,
    risk_level text NOT NULL DEFAULT 'low',
    active boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now(),
    created_by uuid NULL,
    updated_at timestamptz NOT NULL DEFAULT now(),
    updated_by uuid NULL,
    deleted_at timestamptz NULL
);

ALTER TABLE public.customer_credit_limits
    DROP CONSTRAINT IF EXISTS ck_customer_credit_limits_risk_level_valid;
ALTER TABLE public.customer_credit_limits
    ADD CONSTRAINT ck_customer_credit_limits_risk_level_valid
    CHECK (risk_level IN ('low','medium','high','blocked'));

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_constraint
        WHERE conname = 'fk_customer_credit_limits_customers_customer_id'
    ) THEN
        ALTER TABLE public.customer_credit_limits
            ADD CONSTRAINT fk_customer_credit_limits_customers_customer_id
            FOREIGN KEY (customer_id)
            REFERENCES public.customers(id)
            ON DELETE RESTRICT;
    END IF;
END $$;

CREATE INDEX IF NOT EXISTS ix_customer_credit_limits_tenant_id
    ON public.customer_credit_limits (tenant_id);

CREATE UNIQUE INDEX IF NOT EXISTS ux_customer_credit_limits_tenant_customer_not_deleted
    ON public.customer_credit_limits (tenant_id, customer_id)
    WHERE deleted_at IS NULL;

CREATE INDEX IF NOT EXISTS ix_customer_credit_limits_tenant_customer_active_not_deleted
    ON public.customer_credit_limits (tenant_id, customer_id, active)
    WHERE deleted_at IS NULL;
");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
DROP TABLE IF EXISTS public.customer_credit_limits;
DROP TABLE IF EXISTS public.customer_blocks;
DROP TABLE IF EXISTS public.customer_agreement_links;
DROP TABLE IF EXISTS public.customer_agreements;
");
    }
}
