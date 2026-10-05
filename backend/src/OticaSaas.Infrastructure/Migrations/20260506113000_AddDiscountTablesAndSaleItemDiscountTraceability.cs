using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using OticaSaas.Infrastructure.Persistence;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20260506113000_AddDiscountTablesAndSaleItemDiscountTraceability")]
public partial class AddDiscountTablesAndSaleItemDiscountTraceability : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
DROP TABLE IF EXISTS public.agreement_discount_table_links CASCADE;
DROP TABLE IF EXISTS public.customer_group_discount_table_links CASCADE;
DROP TABLE IF EXISTS public.customer_discount_table_links CASCADE;
DROP TABLE IF EXISTS public.discount_table_rules CASCADE;
DROP TABLE IF EXISTS public.discount_tables CASCADE;
DROP TABLE IF EXISTS public.customer_groups CASCADE;

CREATE TABLE IF NOT EXISTS public.customer_groups (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id uuid NOT NULL,
    name text NOT NULL,
    description text NULL,
    default_discount_percentage numeric(8,4) NULL,
    active boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now(),
    created_by uuid NULL,
    updated_at timestamptz NOT NULL DEFAULT now(),
    updated_by uuid NULL,
    deleted_at timestamptz NULL
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_customer_groups_tenant_name_not_deleted
    ON public.customer_groups (tenant_id, name)
    WHERE deleted_at IS NULL;

CREATE INDEX IF NOT EXISTS ix_customer_groups_tenant_active
    ON public.customer_groups (tenant_id, active);

CREATE TABLE IF NOT EXISTS public.discount_tables (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id uuid NOT NULL,
    name text NOT NULL,
    description text NULL,
    scope text NOT NULL DEFAULT 'commercial',
    discount_type text NOT NULL DEFAULT 'percentage',
    discount_value numeric(12,4) NULL,
    valid_from date NULL,
    valid_until date NULL,
    is_cumulative boolean NOT NULL DEFAULT false,
    requires_approval boolean NOT NULL DEFAULT false,
    active boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now(),
    created_by uuid NULL,
    updated_at timestamptz NOT NULL DEFAULT now(),
    updated_by uuid NULL,
    deleted_at timestamptz NULL
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_discount_tables_tenant_name_not_deleted
    ON public.discount_tables (tenant_id, name)
    WHERE deleted_at IS NULL;

CREATE INDEX IF NOT EXISTS ix_discount_tables_tenant_active
    ON public.discount_tables (tenant_id, active);

CREATE TABLE IF NOT EXISTS public.discount_table_rules (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id uuid NOT NULL,
    discount_table_id uuid NOT NULL,
    product_category_id uuid NULL,
    product_brand_id uuid NULL,
    product_id uuid NULL,
    discount_type text NOT NULL DEFAULT 'percentage',
    discount_value numeric(12,4) NULL,
    requires_approval boolean NOT NULL DEFAULT false,
    valid_from date NULL,
    valid_until date NULL,
    active boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now(),
    created_by uuid NULL,
    updated_at timestamptz NOT NULL DEFAULT now(),
    updated_by uuid NULL,
    deleted_at timestamptz NULL
);

CREATE INDEX IF NOT EXISTS ix_discount_table_rules_discount_table_id
    ON public.discount_table_rules (discount_table_id);

CREATE INDEX IF NOT EXISTS ix_discount_table_rules_tenant_active
    ON public.discount_table_rules (tenant_id, active);

CREATE TABLE IF NOT EXISTS public.customer_discount_table_links (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    discount_table_id uuid NOT NULL,
    active boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now(),
    created_by uuid NULL,
    updated_at timestamptz NOT NULL DEFAULT now(),
    updated_by uuid NULL,
    deleted_at timestamptz NULL
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_customer_discount_table_links_tenant_customer_discount_table_not_deleted
    ON public.customer_discount_table_links (tenant_id, customer_id, discount_table_id)
    WHERE deleted_at IS NULL;

CREATE INDEX IF NOT EXISTS ix_customer_discount_table_links_tenant_customer_id
    ON public.customer_discount_table_links (tenant_id, customer_id);

CREATE INDEX IF NOT EXISTS ix_customer_discount_table_links_tenant_discount_table_id
    ON public.customer_discount_table_links (tenant_id, discount_table_id);

CREATE TABLE IF NOT EXISTS public.customer_group_discount_table_links (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id uuid NOT NULL,
    customer_group_id uuid NOT NULL,
    discount_table_id uuid NOT NULL,
    active boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now(),
    created_by uuid NULL,
    updated_at timestamptz NOT NULL DEFAULT now(),
    updated_by uuid NULL,
    deleted_at timestamptz NULL
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_customer_group_discount_table_links_tenant_group_discount_table_not_deleted
    ON public.customer_group_discount_table_links (tenant_id, customer_group_id, discount_table_id)
    WHERE deleted_at IS NULL;

CREATE INDEX IF NOT EXISTS ix_customer_group_discount_table_links_tenant_customer_group_id
    ON public.customer_group_discount_table_links (tenant_id, customer_group_id);

CREATE INDEX IF NOT EXISTS ix_customer_group_discount_table_links_tenant_discount_table_id
    ON public.customer_group_discount_table_links (tenant_id, discount_table_id);

CREATE TABLE IF NOT EXISTS public.agreement_discount_table_links (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id uuid NOT NULL,
    agreement_id uuid NOT NULL,
    discount_table_id uuid NOT NULL,
    active boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now(),
    created_by uuid NULL,
    updated_at timestamptz NOT NULL DEFAULT now(),
    updated_by uuid NULL,
    deleted_at timestamptz NULL
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_agreement_discount_table_links_tenant_agreement_discount_table_not_deleted
    ON public.agreement_discount_table_links (tenant_id, agreement_id, discount_table_id)
    WHERE deleted_at IS NULL;

CREATE INDEX IF NOT EXISTS ix_agreement_discount_table_links_tenant_agreement_id
    ON public.agreement_discount_table_links (tenant_id, agreement_id);

CREATE INDEX IF NOT EXISTS ix_agreement_discount_table_links_tenant_discount_table_id
    ON public.agreement_discount_table_links (tenant_id, discount_table_id);

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conrelid = 'public.discount_table_rules'::regclass AND contype = 'f' AND conname LIKE 'fk_discount_table_rules_discount_tables%') THEN
        ALTER TABLE public.discount_table_rules ADD CONSTRAINT fk_dtr_discount_tables FOREIGN KEY (discount_table_id) REFERENCES public.discount_tables (id) ON DELETE CASCADE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conrelid = 'public.discount_table_rules'::regclass AND contype = 'f' AND conname LIKE 'fk_discount_table_rules_product_categories%') THEN
        ALTER TABLE public.discount_table_rules ADD CONSTRAINT fk_dtr_product_categories FOREIGN KEY (product_category_id) REFERENCES public.product_categories (id) ON DELETE SET NULL;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conrelid = 'public.discount_table_rules'::regclass AND contype = 'f' AND conname LIKE 'fk_discount_table_rules_product_brands%') THEN
        ALTER TABLE public.discount_table_rules ADD CONSTRAINT fk_dtr_product_brands FOREIGN KEY (product_brand_id) REFERENCES public.product_brands (id) ON DELETE SET NULL;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conrelid = 'public.discount_table_rules'::regclass AND contype = 'f' AND conname LIKE 'fk_discount_table_rules_products%') THEN
        ALTER TABLE public.discount_table_rules ADD CONSTRAINT fk_dtr_products FOREIGN KEY (product_id) REFERENCES public.products (id) ON DELETE SET NULL;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conrelid = 'public.customer_discount_table_links'::regclass AND contype = 'f' AND conname LIKE '%customer%') THEN
        ALTER TABLE public.customer_discount_table_links ADD CONSTRAINT fk_cdtl_customers FOREIGN KEY (customer_id) REFERENCES public.customers (id) ON DELETE CASCADE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conrelid = 'public.customer_discount_table_links'::regclass AND contype = 'f' AND conname LIKE '%discount_table%') THEN
        ALTER TABLE public.customer_discount_table_links ADD CONSTRAINT fk_cdtl_discount_tables FOREIGN KEY (discount_table_id) REFERENCES public.discount_tables (id) ON DELETE CASCADE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conrelid = 'public.customer_group_discount_table_links'::regclass AND contype = 'f' AND conname LIKE '%customer_group%') THEN
        ALTER TABLE public.customer_group_discount_table_links ADD CONSTRAINT fk_cgdtl_customer_groups FOREIGN KEY (customer_group_id) REFERENCES public.customer_groups (id) ON DELETE CASCADE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conrelid = 'public.customer_group_discount_table_links'::regclass AND contype = 'f' AND conname LIKE '%discount_table%') THEN
        ALTER TABLE public.customer_group_discount_table_links ADD CONSTRAINT fk_cgdtl_discount_tables FOREIGN KEY (discount_table_id) REFERENCES public.discount_tables (id) ON DELETE CASCADE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conrelid = 'public.agreement_discount_table_links'::regclass AND contype = 'f' AND conname LIKE '%agreement%') THEN
        ALTER TABLE public.agreement_discount_table_links ADD CONSTRAINT fk_adtl_customer_agreements FOREIGN KEY (agreement_id) REFERENCES public.customer_agreements (id) ON DELETE CASCADE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conrelid = 'public.agreement_discount_table_links'::regclass AND contype = 'f' AND conname LIKE '%discount_table%') THEN
        ALTER TABLE public.agreement_discount_table_links ADD CONSTRAINT fk_adtl_discount_tables FOREIGN KEY (discount_table_id) REFERENCES public.discount_tables (id) ON DELETE CASCADE;
    END IF;
END $$;

ALTER TABLE public.sale_items
    ADD COLUMN IF NOT EXISTS discount_source text NULL,
    ADD COLUMN IF NOT EXISTS discount_rule_id uuid NULL,
    ADD COLUMN IF NOT EXISTS discount_percentage numeric(12,4) NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS discount_value numeric(12,2) NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS discount_approved_by_user_id uuid NULL;

ALTER TABLE public.sale_items
    DROP CONSTRAINT IF EXISTS ck_sale_items_discount_nonnegative;

ALTER TABLE public.sale_items
    ADD CONSTRAINT ck_sale_items_discount_nonnegative CHECK (discount_percentage >= 0 AND discount_value >= 0);
");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
ALTER TABLE public.sale_items
    DROP CONSTRAINT IF EXISTS ck_sale_items_discount_nonnegative;

ALTER TABLE public.sale_items
    DROP COLUMN IF EXISTS discount_approved_by_user_id,
    DROP COLUMN IF EXISTS discount_value,
    DROP COLUMN IF EXISTS discount_percentage,
    DROP COLUMN IF EXISTS discount_rule_id,
    DROP COLUMN IF EXISTS discount_source;

DROP TABLE IF EXISTS public.agreement_discount_table_links;
DROP TABLE IF EXISTS public.customer_group_discount_table_links;
DROP TABLE IF EXISTS public.customer_discount_table_links;
DROP TABLE IF EXISTS public.discount_table_rules;
DROP TABLE IF EXISTS public.discount_tables;
DROP TABLE IF EXISTS public.customer_groups;
");
    }
}
