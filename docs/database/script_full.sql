CREATE TABLE IF NOT EXISTS __ef_migrations_history (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___ef_migrations_history" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;
CREATE EXTENSION IF NOT EXISTS pgcrypto;

DROP TABLE IF EXISTS attachments CASCADE;

CREATE TABLE attachments (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "TenantId" uuid NOT NULL,
    "StorageProvider" text NOT NULL,
    "StorageKey" text NOT NULL,
    "FileName" text NOT NULL,
    "ContentType" text,
    "SizeBytes" bigint,
    "Checksum" text,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "CreatedBy" uuid,
    CONSTRAINT "PK_attachments" PRIMARY KEY ("Id")
);

DROP TABLE IF EXISTS audit_events CASCADE;

CREATE TABLE audit_events (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "TenantId" uuid NOT NULL,
    "OccurredAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "ActorUserId" uuid,
    "Action" text NOT NULL,
    "EntityType" text,
    "EntityId" uuid,
    "Metadata" jsonb,
    CONSTRAINT "PK_audit_events" PRIMARY KEY ("Id")
);

DROP TABLE IF EXISTS doctors CASCADE;

CREATE TABLE doctors (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "Name" text NOT NULL,
    "Crm" text,
    "Specialty" text,
    "Cpf" character varying(11),
    "Email" text,
    "Phone" text,
    "Address" jsonb,
    "Tags" text[],
    "Notes" text,
    "TenantId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "CreatedBy" uuid,
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "UpdatedBy" uuid,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_doctors" PRIMARY KEY ("Id")
);

DROP TABLE IF EXISTS insurances CASCADE;

CREATE TABLE insurances (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "Name" text NOT NULL,
    "Contact" jsonb,
    "Address" jsonb,
    "Tags" text[],
    "Notes" text,
    "TenantId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "CreatedBy" uuid,
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "UpdatedBy" uuid,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_insurances" PRIMARY KEY ("Id")
);

DROP TABLE IF EXISTS laboratories CASCADE;

CREATE TABLE laboratories (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "Name" text NOT NULL,
    "Contact" jsonb,
    "Address" jsonb,
    "Tags" text[],
    "Notes" text,
    "TenantId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "CreatedBy" uuid,
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "UpdatedBy" uuid,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_laboratories" PRIMARY KEY ("Id")
);

DROP TABLE IF EXISTS permissions CASCADE;

CREATE TABLE permissions (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "Code" text NOT NULL,
    "Description" text,
    CONSTRAINT "PK_permissions" PRIMARY KEY ("Id"),
    CONSTRAINT ck_permissions_code_format CHECK ("Code" ~ '^[a-z]+(\.[a-z]+)+$')
);

DROP TABLE IF EXISTS product_brands CASCADE;

CREATE TABLE product_brands (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "Name" text NOT NULL,
    "TenantId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "CreatedBy" uuid,
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "UpdatedBy" uuid,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_product_brands" PRIMARY KEY ("Id")
);

DROP TABLE IF EXISTS product_categories CASCADE;

CREATE TABLE product_categories (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "Name" text NOT NULL,
    "ParentId" uuid,
    "TenantId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "CreatedBy" uuid,
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "UpdatedBy" uuid,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_product_categories" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_product_categories_product_categories_ParentId" FOREIGN KEY ("ParentId") REFERENCES product_categories ("Id") ON DELETE RESTRICT
);

DROP TABLE IF EXISTS product_collections CASCADE;

CREATE TABLE product_collections (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "Name" text NOT NULL,
    "TenantId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "CreatedBy" uuid,
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "UpdatedBy" uuid,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_product_collections" PRIMARY KEY ("Id")
);

DROP TABLE IF EXISTS profiles CASCADE;

CREATE TABLE profiles (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "Name" text NOT NULL,
    "Description" text,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "TenantId" uuid NOT NULL,
    CONSTRAINT "PK_profiles" PRIMARY KEY ("Id")
);

DROP TABLE IF EXISTS suppliers CASCADE;

CREATE TABLE suppliers (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "Name" text NOT NULL,
    "Document" text,
    "Contact" jsonb,
    "Address" jsonb,
    "Tags" text[],
    "Notes" text,
    "TenantId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "CreatedBy" uuid,
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "UpdatedBy" uuid,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_suppliers" PRIMARY KEY ("Id")
);

DROP TABLE IF EXISTS tenants CASCADE;

CREATE TABLE tenants (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "Name" text NOT NULL,
    "Status" text NOT NULL DEFAULT 'active',
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    CONSTRAINT "PK_tenants" PRIMARY KEY ("Id")
);

DROP TABLE IF EXISTS users CASCADE;

CREATE TABLE users (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "Email" text NOT NULL,
    "Name" text NOT NULL,
    "PasswordHash" text NOT NULL,
    "Status" text NOT NULL DEFAULT 'active',
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "CreatedBy" uuid,
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "UpdatedBy" uuid,
    "DeletedAt" timestamp with time zone,
    "TenantId" uuid NOT NULL,
    CONSTRAINT "PK_users" PRIMARY KEY ("Id"),
    CONSTRAINT ck_users_email_trimmed CHECK ("Email" = btrim("Email"))
);

DROP TABLE IF EXISTS entity_attachments CASCADE;

CREATE TABLE entity_attachments (
    "TenantId" uuid NOT NULL,
    "AttachmentId" uuid NOT NULL,
    "EntityType" text NOT NULL,
    "EntityId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    CONSTRAINT "PK_entity_attachments" PRIMARY KEY ("TenantId", "AttachmentId", "EntityType", "EntityId"),
    CONSTRAINT "FK_entity_attachments_attachments_AttachmentId" FOREIGN KEY ("AttachmentId") REFERENCES attachments ("Id") ON DELETE RESTRICT
);

DROP TABLE IF EXISTS customers CASCADE;

CREATE TABLE customers (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "Name" text NOT NULL,
    "Cpf" character varying(11),
    "Rg" text,
    "BirthDate" date,
    "Gender" text,
    "Email" text,
    "Phone" text,
    "Whatsapp" text,
    "Address" jsonb,
    "Tags" text[],
    "Notes" text,
    "InsuranceId" uuid,
    "CustomerType" text,
    "TenantId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "CreatedBy" uuid,
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "UpdatedBy" uuid,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_customers" PRIMARY KEY ("Id"),
    CONSTRAINT ck_customers_cpf_11_digits CHECK ("Cpf" IS NULL OR "Cpf" ~ '^\d{11}$'),
    CONSTRAINT "FK_customers_insurances_InsuranceId" FOREIGN KEY ("InsuranceId") REFERENCES insurances ("Id") ON DELETE RESTRICT
);

DROP TABLE IF EXISTS products CASCADE;

CREATE TABLE products (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "Sku" text,
    "Name" text NOT NULL,
    "Description" text,
    "BrandId" uuid,
    "CategoryId" uuid,
    "CollectionId" uuid,
    "Status" text NOT NULL DEFAULT 'active',
    "Price" numeric(12,2),
    "Cost" numeric(12,2),
    "StockControl" boolean NOT NULL DEFAULT TRUE,
    "TaxProfile" jsonb,
    "Attributes" jsonb,
    "TenantId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "CreatedBy" uuid,
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "UpdatedBy" uuid,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_products" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_products_product_brands_BrandId" FOREIGN KEY ("BrandId") REFERENCES product_brands ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_products_product_categories_CategoryId" FOREIGN KEY ("CategoryId") REFERENCES product_categories ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_products_product_collections_CollectionId" FOREIGN KEY ("CollectionId") REFERENCES product_collections ("Id") ON DELETE RESTRICT
);

DROP TABLE IF EXISTS profile_permissions CASCADE;

CREATE TABLE profile_permissions (
    "TenantId" uuid NOT NULL,
    "ProfileId" uuid NOT NULL,
    "PermissionId" uuid NOT NULL,
    CONSTRAINT "PK_profile_permissions" PRIMARY KEY ("TenantId", "ProfileId", "PermissionId"),
    CONSTRAINT "FK_profile_permissions_permissions_PermissionId" FOREIGN KEY ("PermissionId") REFERENCES permissions ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_profile_permissions_profiles_ProfileId" FOREIGN KEY ("ProfileId") REFERENCES profiles ("Id") ON DELETE RESTRICT
);

DROP TABLE IF EXISTS branches CASCADE;

CREATE TABLE branches (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "TenantId" uuid NOT NULL,
    "Name" text NOT NULL,
    "Code" text,
    "Address" jsonb,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_branches" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_branches_tenants_TenantId" FOREIGN KEY ("TenantId") REFERENCES tenants ("Id") ON DELETE RESTRICT
);

DROP TABLE IF EXISTS user_profiles CASCADE;

CREATE TABLE user_profiles (
    "TenantId" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "ProfileId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    CONSTRAINT "PK_user_profiles" PRIMARY KEY ("TenantId", "UserId", "ProfileId"),
    CONSTRAINT "FK_user_profiles_profiles_ProfileId" FOREIGN KEY ("ProfileId") REFERENCES profiles ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_user_profiles_users_UserId" FOREIGN KEY ("UserId") REFERENCES users ("Id") ON DELETE RESTRICT
);

DROP TABLE IF EXISTS customer_change_requests CASCADE;

CREATE TABLE customer_change_requests (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "TenantId" uuid NOT NULL,
    "CustomerId" uuid NOT NULL,
    "Status" text NOT NULL,
    "RequestedChanges" jsonb NOT NULL,
    "RequestedBy" uuid,
    "RequestedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "ReviewedBy" uuid,
    "ReviewedAt" timestamp with time zone,
    "ReviewNotes" text,
    CONSTRAINT "PK_customer_change_requests" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_customer_change_requests_customers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES customers ("Id") ON DELETE RESTRICT
);

DROP TABLE IF EXISTS cash_sessions CASCADE;

CREATE TABLE cash_sessions (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "TenantId" uuid NOT NULL,
    "BranchId" uuid NOT NULL,
    "OpenedBy" uuid,
    "OpenedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "ClosedBy" uuid,
    "ClosedAt" timestamp with time zone,
    "Status" text NOT NULL,
    "OpeningAmount" numeric(12,2) NOT NULL DEFAULT 0.0,
    "ClosingAmount" numeric(12,2),
    "Notes" text,
    CONSTRAINT "PK_cash_sessions" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_cash_sessions_branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES branches ("Id") ON DELETE RESTRICT
);

DROP TABLE IF EXISTS cash_movements CASCADE;

CREATE TABLE cash_movements (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "TenantId" uuid NOT NULL,
    "BranchId" uuid NOT NULL,
    "CashSessionId" uuid NOT NULL,
    "Type" text NOT NULL,
    "Amount" numeric(12,2) NOT NULL,
    "PaymentMethod" text,
    "Description" text,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "CreatedBy" uuid,
    CONSTRAINT "PK_cash_movements" PRIMARY KEY ("Id"),
    CONSTRAINT ck_cash_movements_type CHECK ("Type" IN ('in', 'out', 'adjustment', 'opening', 'closing')),
    CONSTRAINT "FK_cash_movements_cash_sessions_CashSessionId" FOREIGN KEY ("CashSessionId") REFERENCES cash_sessions ("Id") ON DELETE RESTRICT
);

CREATE INDEX ix_attachments_tenant_id ON attachments ("TenantId");

CREATE INDEX ix_audit_events_tenant_entity ON audit_events ("TenantId", "EntityType", "EntityId");

CREATE INDEX ix_audit_events_tenant_occurred_at_desc ON audit_events ("TenantId", "OccurredAt");

CREATE INDEX ix_branches_tenant_id ON branches ("TenantId");

CREATE UNIQUE INDEX ux_branches_tenant_code ON branches ("TenantId", "Code") WHERE "Code" IS NOT NULL;

CREATE INDEX "IX_cash_movements_CashSessionId" ON cash_movements ("CashSessionId");

CREATE INDEX ix_cash_movements_tenant_branch_created_at ON cash_movements ("TenantId", "BranchId", "CreatedAt");

CREATE INDEX ix_cash_movements_tenant_session_created_at ON cash_movements ("TenantId", "CashSessionId", "CreatedAt");

CREATE INDEX "IX_cash_sessions_BranchId" ON cash_sessions ("BranchId");

CREATE INDEX ix_cash_sessions_tenant_branch_status ON cash_sessions ("TenantId", "BranchId", "Status");

CREATE INDEX ix_cash_sessions_tenant_opened_at_desc ON cash_sessions ("TenantId", "OpenedAt");

CREATE INDEX "IX_customer_change_requests_CustomerId" ON customer_change_requests ("CustomerId");

CREATE INDEX ix_customer_change_requests_tenant_customer ON customer_change_requests ("TenantId", "CustomerId");

CREATE INDEX ix_customer_change_requests_tenant_status ON customer_change_requests ("TenantId", "Status");

CREATE INDEX "IX_customers_InsuranceId" ON customers ("InsuranceId");

CREATE INDEX ix_customers_tenant_created_at_desc ON customers ("TenantId", "CreatedAt");

CREATE INDEX ix_customers_tenant_id ON customers ("TenantId");

CREATE INDEX ix_doctors_tenant_id ON doctors ("TenantId");

CREATE INDEX ix_entity_attachments_attachment ON entity_attachments ("TenantId", "AttachmentId");

CREATE INDEX "IX_entity_attachments_AttachmentId" ON entity_attachments ("AttachmentId");

CREATE INDEX ix_entity_attachments_entity ON entity_attachments ("TenantId", "EntityType", "EntityId");

CREATE INDEX ix_insurances_tenant_id ON insurances ("TenantId");

CREATE INDEX ix_laboratories_tenant_id ON laboratories ("TenantId");

CREATE UNIQUE INDEX ux_permissions_code ON permissions ("Code");

CREATE UNIQUE INDEX ux_product_brands_tenant_name ON product_brands ("TenantId", "Name");

CREATE INDEX "IX_product_categories_ParentId" ON product_categories ("ParentId");

CREATE UNIQUE INDEX ux_product_categories_tenant_name ON product_categories ("TenantId", "Name");

CREATE UNIQUE INDEX ux_product_collections_tenant_name ON product_collections ("TenantId", "Name");

CREATE INDEX "IX_products_BrandId" ON products ("BrandId");

CREATE INDEX "IX_products_CategoryId" ON products ("CategoryId");

CREATE INDEX "IX_products_CollectionId" ON products ("CollectionId");

CREATE INDEX ix_products_tenant_created_at_desc ON products ("TenantId", "CreatedAt");

CREATE INDEX ix_products_tenant_id ON products ("TenantId");

CREATE INDEX ix_profile_permissions_permission ON profile_permissions ("TenantId", "PermissionId");

CREATE INDEX "IX_profile_permissions_PermissionId" ON profile_permissions ("PermissionId");

CREATE INDEX ix_profile_permissions_profile ON profile_permissions ("TenantId", "ProfileId");

CREATE INDEX "IX_profile_permissions_ProfileId" ON profile_permissions ("ProfileId");

CREATE UNIQUE INDEX ux_profiles_tenant_name ON profiles ("TenantId", "Name");

CREATE INDEX ix_suppliers_tenant_id ON suppliers ("TenantId");

CREATE INDEX ix_user_profiles_profile ON user_profiles ("TenantId", "ProfileId");

CREATE INDEX "IX_user_profiles_ProfileId" ON user_profiles ("ProfileId");

CREATE INDEX ix_user_profiles_user ON user_profiles ("TenantId", "UserId");

CREATE INDEX "IX_user_profiles_UserId" ON user_profiles ("UserId");

CREATE INDEX ix_users_tenant_id ON users ("TenantId");

    CREATE UNIQUE INDEX ux_users_tenant_email_lower
    ON users ("TenantId", lower("Email"));

    CREATE UNIQUE INDEX ux_customers_tenant_cpf
    ON customers ("TenantId", "Cpf")
    WHERE "Cpf" IS NOT NULL;

    CREATE UNIQUE INDEX ux_products_tenant_sku
    ON products ("TenantId", "Sku")
    WHERE "Sku" IS NOT NULL;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260414143324_InitialPhase1', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE users ADD must_change_password boolean NOT NULL DEFAULT FALSE;

DROP TABLE IF EXISTS refresh_tokens CASCADE;

CREATE TABLE refresh_tokens (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "TenantId" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "TokenHash" text NOT NULL,
    "ExpiresAt" timestamp with time zone NOT NULL,
    "RevokedAt" timestamp with time zone,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    CONSTRAINT "PK_refresh_tokens" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_refresh_tokens_users_UserId" FOREIGN KEY ("UserId") REFERENCES users ("Id") ON DELETE RESTRICT
);

CREATE INDEX ix_refresh_tokens_tenant_user ON refresh_tokens ("TenantId", "UserId");

CREATE INDEX "IX_refresh_tokens_UserId" ON refresh_tokens ("UserId");

CREATE UNIQUE INDEX ux_refresh_tokens_token_hash ON refresh_tokens ("TokenHash");

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260414200618_AddMustChangePasswordAndRefreshToken', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE cash_sessions ADD "CashId" text NOT NULL DEFAULT '';

ALTER TABLE cash_sessions ADD "CashLabel" text;

ALTER TABLE cash_sessions ADD "InitialByMethodCents" jsonb;

ALTER TABLE cash_sessions ADD "OperatorName" text;

ALTER TABLE cash_sessions ADD "OperatorUserId" text;

ALTER TABLE cash_sessions ADD "Shift" text;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260415125739_AddCashSessionMetadataFields', '10.0.4');

COMMIT;

START TRANSACTION;

DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'customers' AND column_name = 'TenantId'
    ) THEN
        CREATE UNIQUE INDEX IF NOT EXISTS ux_customers_tenant_cpf ON customers ("TenantId", "Cpf") WHERE "Cpf" IS NOT NULL;
    ELSE
        CREATE UNIQUE INDEX IF NOT EXISTS ux_customers_tenant_cpf ON customers (tenant_id, cpf) WHERE cpf IS NOT NULL;
    END IF;

    IF EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'users' AND column_name = 'TenantId'
    ) THEN
        CREATE UNIQUE INDEX IF NOT EXISTS ux_users_tenant_email_lower ON users ("TenantId", lower("Email")) WHERE "DeletedAt" IS NULL;
    ELSE
        CREATE UNIQUE INDEX IF NOT EXISTS ux_users_tenant_email_lower ON users (tenant_id, lower(email)) WHERE deleted_at IS NULL;
    END IF;
END $$;


INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260415182642_AddUniqueIndexesForCpfAndUserEmail', '10.0.4');

COMMIT;

START TRANSACTION;
DROP TABLE IF EXISTS sale_items CASCADE;

DROP TABLE IF EXISTS sales CASCADE;

CREATE TABLE sales (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "TenantId" uuid NOT NULL,
    "BranchId" uuid NOT NULL,
    "CustomerId" uuid,
    "DoctorId" uuid,
    "SellerUserId" uuid,
    "Type" text NOT NULL,
    "Status" text NOT NULL,
    "TotalAmount" numeric(12,2) NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "CreatedBy" uuid,
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "UpdatedBy" uuid,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_sales" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_sales_branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES branches ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_sales_customers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES customers ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_sales_doctors_DoctorId" FOREIGN KEY ("DoctorId") REFERENCES doctors ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_sales_users_SellerUserId" FOREIGN KEY ("SellerUserId") REFERENCES users ("Id") ON DELETE SET NULL
);

CREATE INDEX ix_sales_tenant_id ON sales ("TenantId");

CREATE INDEX ix_sales_tenant_created_at_desc ON sales ("TenantId", "CreatedAt");

CREATE INDEX ix_sales_tenant_branch_created_at ON sales ("TenantId", "BranchId", "CreatedAt");

CREATE INDEX "IX_sales_BranchId" ON sales ("BranchId");

CREATE INDEX "IX_sales_CustomerId" ON sales ("CustomerId");

CREATE INDEX "IX_sales_DoctorId" ON sales ("DoctorId");

CREATE INDEX "IX_sales_SellerUserId" ON sales ("SellerUserId");

ALTER TABLE sales ADD CONSTRAINT ck_sales_type CHECK ("Type" IN ('sale', 'quote', 'consignment'));

ALTER TABLE sales ADD CONSTRAINT ck_sales_status CHECK ("Status" IN ('draft', 'completed', 'cancelled'));

CREATE TABLE sale_items (
    "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
    "TenantId" uuid NOT NULL,
    "SaleId" uuid NOT NULL,
    "BranchId" uuid NOT NULL,
    "ProductId" uuid,
    "Description" text NOT NULL,
    "Quantity" numeric(12,3) NOT NULL,
    "UnitPrice" numeric(12,2) NOT NULL,
    "LineTotal" numeric(12,2) NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "CreatedBy" uuid,
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "UpdatedBy" uuid,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_sale_items" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_sale_items_products_ProductId" FOREIGN KEY ("ProductId") REFERENCES products ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_sale_items_sales_SaleId" FOREIGN KEY ("SaleId") REFERENCES sales ("Id") ON DELETE CASCADE
);

CREATE INDEX ix_sale_items_sale_id ON sale_items ("SaleId");

CREATE INDEX ix_sale_items_tenant_branch ON sale_items ("TenantId", "BranchId");

CREATE INDEX ix_sale_items_tenant_product ON sale_items ("TenantId", "ProductId");

CREATE INDEX "IX_sale_items_ProductId" ON sale_items ("ProductId");

ALTER TABLE sale_items ADD CONSTRAINT ck_sale_items_qty_positive CHECK ("Quantity" > 0);

ALTER TABLE sale_items ADD CONSTRAINT ck_sale_items_totals_nonnegative CHECK ("UnitPrice" >= 0 AND "LineTotal" >= 0);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260415185500_AddSalesAndSaleItems', '10.0.4');

COMMIT;

START TRANSACTION;

CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- Helper to convert PascalCase/CamelCase to snake_case
CREATE OR REPLACE FUNCTION public.fn__to_snake_case(p_text text)
RETURNS text
LANGUAGE plpgsql
IMMUTABLE
AS $$
DECLARE
    result text := '';
    ch text;
    i int;
BEGIN
    IF p_text IS NULL OR length(p_text) = 0 THEN
        RETURN p_text;
    END IF;

    FOR i IN 1..length(p_text) LOOP
        ch := substr(p_text, i, 1);
        IF ch ~ '[A-Z]' THEN
            IF i > 1 AND substr(p_text, i - 1, 1) !~ '[_A-Z]' THEN
                result := result || '_';
            END IF;
            result := result || lower(ch);
        ELSE
            result := result || ch;
        END IF;
    END LOOP;

    RETURN result;
END;
$$;

-- Ensure EF migrations history table keeps its expected column names (MigrationId/ProductVersion).
-- This migration must NOT snake_case those columns, otherwise EF can't insert new migration rows.
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM information_schema.tables
        WHERE table_schema = 'public' AND table_name = '__ef_migrations_history'
    ) THEN
        IF EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = '__ef_migrations_history' AND column_name = 'migration_id'
        ) AND NOT EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = '__ef_migrations_history' AND column_name = 'MigrationId'
        ) THEN
            EXECUTE 'ALTER TABLE public.__ef_migrations_history RENAME COLUMN migration_id TO "MigrationId"';
        END IF;

        IF EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = '__ef_migrations_history' AND column_name = 'product_version'
        ) AND NOT EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = '__ef_migrations_history' AND column_name = 'ProductVersion'
        ) THEN
            EXECUTE 'ALTER TABLE public.__ef_migrations_history RENAME COLUMN product_version TO "ProductVersion"';
        END IF;
    END IF;
END $$;

-- 1) Rename tables with uppercase letters to snake_case (safe, no data loss)
DO $$
DECLARE
    r record;
    new_name text;
BEGIN
    FOR r IN
        SELECT schemaname, tablename
        FROM pg_tables
        WHERE schemaname = 'public'
          AND tablename ~ '[A-Z]'
          AND tablename <> '__EFMigrationsHistory'
        ORDER BY tablename
    LOOP
        new_name := public.fn__to_snake_case(r.tablename);

        IF new_name <> r.tablename AND NOT EXISTS (
            SELECT 1
            FROM pg_tables t
            WHERE t.schemaname = r.schemaname
              AND t.tablename = new_name
        ) THEN
            EXECUTE format('ALTER TABLE %I.%I RENAME TO %I', r.schemaname, r.tablename, new_name);
        END IF;
    END LOOP;
END $$;

-- 2) Rename columns with uppercase letters to snake_case (safe, no data loss)
DO $$
DECLARE
    r record;
    new_name text;
BEGIN
    FOR r IN
        SELECT table_schema, table_name, column_name
        FROM information_schema.columns
        WHERE table_schema = 'public'
          AND column_name ~ '[A-Z]'
          AND table_name <> '__EFMigrationsHistory'
          AND table_name <> '__ef_migrations_history'
    LOOP
        new_name := public.fn__to_snake_case(r.column_name);
        IF new_name <> r.column_name THEN
            EXECUTE format('ALTER TABLE %I.%I RENAME COLUMN %I TO %I', r.table_schema, r.table_name, r.column_name, new_name);
        END IF;
    END LOOP;
END $$;

-- 3) Rename primary keys to pk_<table>
DO $$
DECLARE
    r record;
    tname text;
    desired text;
BEGIN
    FOR r IN
        SELECT c.oid, c.conname, c.conrelid
        FROM pg_constraint c
        JOIN pg_namespace n ON n.oid = c.connamespace
        WHERE n.nspname = 'public'
          AND c.contype = 'p'
    LOOP
        tname := (SELECT relname FROM pg_class WHERE oid = r.conrelid);
        IF tname IN ('__EFMigrationsHistory','__ef_migrations_history') THEN
            CONTINUE;
        END IF;
        desired := 'pk_' || tname;
        IF r.conname <> desired THEN
            EXECUTE format('ALTER TABLE %I RENAME CONSTRAINT %I TO %I', tname, r.conname, desired);
        END IF;
    END LOOP;
END $$;

-- 4) Rename foreign keys to fk_<table>_<ref_table>_<col>
DO $$
DECLARE
    r record;
    src_table text;
    ref_table text;
    col_name text;
    desired text;
BEGIN
    FOR r IN
        SELECT c.oid, c.conname, c.conrelid, c.confrelid, c.conkey
        FROM pg_constraint c
        JOIN pg_namespace n ON n.oid = c.connamespace
        WHERE n.nspname = 'public'
          AND c.contype = 'f'
    LOOP
        src_table := (SELECT relname FROM pg_class WHERE oid = r.conrelid);
        ref_table := (SELECT relname FROM pg_class WHERE oid = r.confrelid);

        IF src_table IN ('__EFMigrationsHistory','__ef_migrations_history') OR ref_table IN ('__EFMigrationsHistory','__ef_migrations_history') THEN
            CONTINUE;
        END IF;

        SELECT a.attname INTO col_name
        FROM pg_attribute a
        WHERE a.attrelid = r.conrelid
          AND a.attnum = r.conkey[1];

        desired := 'fk_' || src_table || '_' || ref_table || '_' || col_name;
        IF r.conname <> desired THEN
            EXECUTE format('ALTER TABLE %I RENAME CONSTRAINT %I TO %I', src_table, r.conname, desired);
        END IF;
    END LOOP;
END $$;

-- 5) Rename check constraints to ck_<table>_<snake_case(existing_name_without_prefix)>
DO $$
DECLARE
    r record;
    src_table text;
    desired text;
    base_name text;
BEGIN
    FOR r IN
        SELECT c.oid, c.conname, c.conrelid
        FROM pg_constraint c
        JOIN pg_namespace n ON n.oid = c.connamespace
        WHERE n.nspname = 'public'
          AND c.contype = 'c'
    LOOP
        src_table := (SELECT relname FROM pg_class WHERE oid = r.conrelid);

        IF src_table IN ('__EFMigrationsHistory','__ef_migrations_history') THEN
            CONTINUE;
        END IF;

        base_name := r.conname;
        base_name := regexp_replace(base_name, '^(CK_|ck_)', '');
        base_name := public.fn__to_snake_case(base_name);

        desired := 'ck_' || src_table || '_' || base_name;
        desired := regexp_replace(desired, '_+', '_', 'g');

        IF r.conname <> desired THEN
            EXECUTE format('ALTER TABLE %I RENAME CONSTRAINT %I TO %I', src_table, r.conname, desired);
        END IF;
    END LOOP;
END $$;

-- 6) Rename indexes that were generated as IX_* or UX_* to ix_/ux_ snake_case.
--    We purposely skip expression indexes (e.g. lower(email)) and any index already in the desired format.
DO $$
DECLARE
    r record;
    desired text;
    cols text;
    prefix text;
BEGIN
    FOR r IN
        SELECT i.relname AS index_name,
               t.relname AS table_name,
               ix.indisunique,
               pg_get_indexdef(i.oid) AS index_def,
               i.oid AS index_oid,
               ix.indkey
        FROM pg_class i
        JOIN pg_index ix ON ix.indexrelid = i.oid
        JOIN pg_class t ON t.oid = ix.indrelid
        JOIN pg_namespace n ON n.oid = t.relnamespace
        WHERE n.nspname = 'public'
          AND (i.relname LIKE 'IX\_%' OR i.relname LIKE 'UX\_%')
    LOOP
        IF r.table_name IN ('__EFMigrationsHistory','__ef_migrations_history') THEN
            CONTINUE;
        END IF;

        -- Skip expression indexes
        IF r.index_def ~ '[(]' THEN
            CONTINUE;
        END IF;

        SELECT string_agg(a.attname, '_' ORDER BY x.n)
        INTO cols
        FROM unnest(r.indkey) WITH ORDINALITY AS x(attnum, n)
        JOIN pg_attribute a ON a.attrelid = (SELECT oid FROM pg_class WHERE relname = r.table_name AND relnamespace = (SELECT oid FROM pg_namespace WHERE nspname='public'))
                          AND a.attnum = x.attnum
        WHERE x.attnum > 0;

        prefix := CASE WHEN r.indisunique THEN 'ux_' ELSE 'ix_' END;
        desired := prefix || r.table_name || '_' || coalesce(cols, '');

        -- Avoid trailing underscore if cols is null
        desired := regexp_replace(desired, '_$', '');

        IF r.index_name <> desired THEN
            EXECUTE format('ALTER INDEX %I RENAME TO %I', r.index_name, desired);
        END IF;
    END LOOP;
END $$;

-- 7) Standard updated_at trigger
CREATE OR REPLACE FUNCTION public.trg_set_updated_at()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    NEW.updated_at = now();
    RETURN NEW;
END;
$$;

DO $$
DECLARE
    r record;
    trg_name text;
BEGIN
    FOR r IN
        SELECT c.table_name
        FROM information_schema.columns c
        WHERE c.table_schema = 'public'
          AND c.column_name = 'updated_at'
        GROUP BY c.table_name
    LOOP
        trg_name := 'trg_set_updated_at__' || r.table_name;

        IF NOT EXISTS (
            SELECT 1
            FROM pg_trigger t
            JOIN pg_class tbl ON tbl.oid = t.tgrelid
            JOIN pg_namespace n ON n.oid = tbl.relnamespace
            WHERE n.nspname = 'public'
              AND tbl.relname = r.table_name
              AND t.tgname = trg_name
              AND NOT t.tgisinternal
        ) THEN
            EXECUTE format('CREATE TRIGGER %I BEFORE UPDATE ON %I FOR EACH ROW EXECUTE FUNCTION public.trg_set_updated_at()', trg_name, r.table_name);
        END IF;
    END LOOP;
END $$;

-- 6) Clean up helper function (keep it for future use)


INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260415190000_RenamePascalToSnakeCase', '10.0.4');

COMMIT;

START TRANSACTION;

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


INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260415191000_Phase2SalesCore', '10.0.4');

COMMIT;

START TRANSACTION;

-- RBAC enterprise extensions

ALTER TABLE IF EXISTS public.profiles
    ADD COLUMN IF NOT EXISTS status text NOT NULL DEFAULT 'active',
    ADD COLUMN IF NOT EXISTS type text NOT NULL DEFAULT 'mixed',
    ADD COLUMN IF NOT EXISTS hierarchy_level int NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS is_system boolean NOT NULL DEFAULT false,
    ADD COLUMN IF NOT EXISTS requires_approval_for_sensitive_actions boolean NOT NULL DEFAULT false,
    ADD COLUMN IF NOT EXISTS inherits_profile_id uuid NULL,
    ADD COLUMN IF NOT EXISTS notes text NULL;

CREATE INDEX IF NOT EXISTS ix_profiles_tenant_status ON public.profiles (tenant_id, status);

ALTER TABLE IF EXISTS public.profile_permissions
    ADD COLUMN IF NOT EXISTS access_mode text NOT NULL DEFAULT 'allow',
    ADD COLUMN IF NOT EXISTS limit_value numeric NULL,
    ADD COLUMN IF NOT EXISTS limit_payload jsonb NULL;

ALTER TABLE IF EXISTS public.permissions
    ADD COLUMN IF NOT EXISTS module text NULL,
    ADD COLUMN IF NOT EXISTS resource text NULL,
    ADD COLUMN IF NOT EXISTS action text NULL,
    ADD COLUMN IF NOT EXISTS display_name text NULL,
    ADD COLUMN IF NOT EXISTS sort_order int NOT NULL DEFAULT 0;

CREATE INDEX IF NOT EXISTS ix_permissions_module_resource ON public.permissions (module, resource);

ALTER TABLE IF EXISTS public.users
    ADD COLUMN IF NOT EXISTS username text NULL,
    ADD COLUMN IF NOT EXISTS display_name text NULL,
    ADD COLUMN IF NOT EXISTS phone text NULL,
    ADD COLUMN IF NOT EXISTS cpf text NULL,
    ADD COLUMN IF NOT EXISTS internal_code text NULL,
    ADD COLUMN IF NOT EXISTS avatar_url text NULL,
    ADD COLUMN IF NOT EXISTS job_title text NULL,
    ADD COLUMN IF NOT EXISTS department text NULL,
    ADD COLUMN IF NOT EXISTS primary_branch_id uuid NULL,
    ADD COLUMN IF NOT EXISTS is_pdv_user boolean NOT NULL DEFAULT true,
    ADD COLUMN IF NOT EXISTS is_backoffice_user boolean NOT NULL DEFAULT true,
    ADD COLUMN IF NOT EXISTS pin_hash text NULL,
    ADD COLUMN IF NOT EXISTS supervisor_code_hash text NULL,
    ADD COLUMN IF NOT EXISTS is_locked boolean NOT NULL DEFAULT false,
    ADD COLUMN IF NOT EXISTS locked_reason text NULL,
    ADD COLUMN IF NOT EXISTS last_login_at timestamptz NULL,
    ADD COLUMN IF NOT EXISTS invalid_login_attempts int NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS password_expires_at timestamptz NULL,
    ADD COLUMN IF NOT EXISTS mfa_enabled boolean NOT NULL DEFAULT false;

CREATE INDEX IF NOT EXISTS ix_users_tenant_status ON public.users (tenant_id, status);
CREATE INDEX IF NOT EXISTS ix_users_tenant_locked ON public.users (tenant_id, is_locked);

CREATE UNIQUE INDEX IF NOT EXISTS ux_users_tenant_username_lower
    ON public.users (tenant_id, lower(username))
    WHERE username IS NOT NULL;

CREATE TABLE IF NOT EXISTS public.user_permission_overrides (
    tenant_id uuid NOT NULL,
    user_id uuid NOT NULL,
    permission_id uuid NOT NULL,
    access_mode text NOT NULL,
    limit_value numeric NULL,
    limit_payload jsonb NULL,
    reason text NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    created_by uuid NULL,
    updated_at timestamptz NOT NULL DEFAULT now(),
    updated_by uuid NULL,
    PRIMARY KEY (tenant_id, user_id, permission_id)
);

CREATE INDEX IF NOT EXISTS ix_user_permission_overrides_user ON public.user_permission_overrides (tenant_id, user_id);
CREATE INDEX IF NOT EXISTS ix_user_permission_overrides_permission ON public.user_permission_overrides (tenant_id, permission_id);

CREATE TABLE IF NOT EXISTS public.user_scopes (
    id uuid NOT NULL DEFAULT gen_random_uuid(),
    tenant_id uuid NOT NULL,
    user_id uuid NOT NULL,
    scope_type text NOT NULL,
    scope_key text NOT NULL,
    status text NOT NULL DEFAULT 'active',
    created_at timestamptz NOT NULL DEFAULT now(),
    created_by uuid NULL,
    updated_at timestamptz NOT NULL DEFAULT now(),
    updated_by uuid NULL,
    deleted_at timestamptz NULL,
    PRIMARY KEY (id)
);

CREATE INDEX IF NOT EXISTS ix_user_scopes_user ON public.user_scopes (tenant_id, user_id);
CREATE INDEX IF NOT EXISTS ix_user_scopes_type_key ON public.user_scopes (tenant_id, scope_type, scope_key);

CREATE TABLE IF NOT EXISTS public.security_policies (
    tenant_id uuid NOT NULL,
    password_min_length int NOT NULL DEFAULT 8,
    password_require_upper boolean NOT NULL DEFAULT false,
    password_require_lower boolean NOT NULL DEFAULT false,
    password_require_digit boolean NOT NULL DEFAULT false,
    password_require_special boolean NOT NULL DEFAULT false,
    password_expiry_days int NULL,
    lockout_attempts int NOT NULL DEFAULT 10,
    session_idle_minutes int NULL,
    mfa_required boolean NOT NULL DEFAULT false,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (tenant_id)
);

CREATE TABLE IF NOT EXISTS public.user_sessions (
    id uuid NOT NULL DEFAULT gen_random_uuid(),
    tenant_id uuid NOT NULL,
    user_id uuid NOT NULL,
    refresh_token_id uuid NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    last_seen_at timestamptz NOT NULL DEFAULT now(),
    revoked_at timestamptz NULL,
    ip text NULL,
    user_agent text NULL,
    device_name text NULL,
    PRIMARY KEY (id)
);

CREATE INDEX IF NOT EXISTS ix_user_sessions_user ON public.user_sessions (tenant_id, user_id);
CREATE INDEX IF NOT EXISTS ix_user_sessions_revoked ON public.user_sessions (tenant_id, revoked_at);

CREATE TABLE IF NOT EXISTS public.permission_change_logs (
    id uuid NOT NULL DEFAULT gen_random_uuid(),
    tenant_id uuid NOT NULL,
    occurred_at timestamptz NOT NULL DEFAULT now(),
    actor_user_id uuid NULL,
    target_user_id uuid NULL,
    target_profile_id uuid NULL,
    action text NOT NULL,
    reason text NULL,
    before jsonb NULL,
    after jsonb NULL,
    PRIMARY KEY (id)
);

CREATE INDEX IF NOT EXISTS ix_permission_change_logs_tenant_occurred_at ON public.permission_change_logs (tenant_id, occurred_at);


INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260417102000_RbacEnterpriseCore', '10.0.4');

COMMIT;

START TRANSACTION;
CREATE INDEX IF NOT EXISTS idx_customers_tenant_name_not_deleted ON customers (tenant_id, name) WHERE deleted_at IS NULL;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260422193734_AddCustomerTenantNameNotDeletedIndex', '10.0.4');

COMMIT;

START TRANSACTION;
DROP TABLE IF EXISTS stock_movements CASCADE;

DROP TABLE IF EXISTS stock_balances CASCADE;

CREATE TABLE stock_balances (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    product_id uuid NOT NULL,
    physical_qty numeric(18,2) NOT NULL,
    reserved_qty numeric(18,2) NOT NULL,
    in_transfer_qty numeric(18,2) NOT NULL,
    in_conditional_qty numeric(18,2) NOT NULL,
    blocked_qty numeric(18,2) NOT NULL,
    consigned_qty numeric(18,2) NOT NULL,
    status text NOT NULL DEFAULT 'active',
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_stock_balances" PRIMARY KEY (id),
    CONSTRAINT ck_stock_balances_blocked_qty_non_negative CHECK ("blocked_qty" >= 0),
    CONSTRAINT ck_stock_balances_consigned_qty_non_negative CHECK ("consigned_qty" >= 0),
    CONSTRAINT ck_stock_balances_in_conditional_qty_non_negative CHECK ("in_conditional_qty" >= 0),
    CONSTRAINT ck_stock_balances_in_transfer_qty_non_negative CHECK ("in_transfer_qty" >= 0),
    CONSTRAINT ck_stock_balances_physical_qty_non_negative CHECK ("physical_qty" >= 0),
    CONSTRAINT ck_stock_balances_reserved_qty_non_negative CHECK ("reserved_qty" >= 0),
    CONSTRAINT "FK_stock_balances_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_stock_balances_products_product_id" FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE RESTRICT
);

CREATE TABLE stock_movements (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    product_id uuid NOT NULL,
    quantity_delta numeric(18,2) NOT NULL,
    quantity_before numeric(18,2) NOT NULL,
    quantity_after numeric(18,2) NOT NULL,
    movement_type text NOT NULL,
    reference_type text,
    reference_id uuid,
    reason text,
    notes text,
    user_id uuid,
    status text NOT NULL DEFAULT 'posted',
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_stock_movements" PRIMARY KEY (id),
    CONSTRAINT "FK_stock_movements_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_stock_movements_products_product_id" FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE RESTRICT
);

CREATE INDEX "IX_stock_balances_branch_id" ON stock_balances (branch_id);

CREATE INDEX "IX_stock_balances_product_id" ON stock_balances (product_id);

CREATE INDEX ix_stock_balances_tenant_branch ON stock_balances (tenant_id, branch_id);

CREATE INDEX ix_stock_balances_tenant_id ON stock_balances (tenant_id);

CREATE INDEX ix_stock_balances_tenant_product ON stock_balances (tenant_id, product_id);

CREATE UNIQUE INDEX ux_stock_balances_tenant_branch_product ON stock_balances (tenant_id, branch_id, product_id);

CREATE INDEX "IX_stock_movements_branch_id" ON stock_movements (branch_id);

CREATE INDEX "IX_stock_movements_product_id" ON stock_movements (product_id);

CREATE INDEX ix_stock_movements_tenant_branch_created_at_desc ON stock_movements (tenant_id, branch_id, created_at);

CREATE INDEX ix_stock_movements_tenant_id ON stock_movements (tenant_id);

CREATE INDEX ix_stock_movements_tenant_product_created_at_desc ON stock_movements (tenant_id, product_id, created_at);

CREATE INDEX ix_stock_movements_tenant_reference ON stock_movements (tenant_id, reference_type, reference_id);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260424140737_AddStockCorePhase1', '10.0.4');

COMMIT;

START TRANSACTION;
DROP TABLE IF EXISTS stock_adjustments CASCADE;

CREATE TABLE stock_adjustments (
    id uuid NOT NULL,
    branch_id uuid NOT NULL,
    product_id uuid NOT NULL,
    quantity_delta numeric(18,2) NOT NULL,
    reason character varying(200) NOT NULL,
    observation character varying(1000) NOT NULL,
    status character varying(32) NOT NULL,
    approved_at timestamp with time zone,
    approved_by uuid,
    rejected_at timestamp with time zone,
    rejected_by uuid,
    rejection_reason character varying(500),
    quantity_before numeric(18,2),
    quantity_after numeric(18,2),
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_stock_adjustments" PRIMARY KEY (id),
    CONSTRAINT "FK_stock_adjustments_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_stock_adjustments_products_product_id" FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE RESTRICT
);

CREATE INDEX "IX_stock_adjustments_branch_id" ON stock_adjustments (branch_id);

CREATE INDEX "IX_stock_adjustments_product_id" ON stock_adjustments (product_id);

CREATE INDEX "IX_stock_adjustments_tenant_id_branch_id_product_id" ON stock_adjustments (tenant_id, branch_id, product_id);

CREATE INDEX "IX_stock_adjustments_tenant_id_created_at" ON stock_adjustments (tenant_id, created_at);

CREATE INDEX "IX_stock_adjustments_tenant_id_status_created_at" ON stock_adjustments (tenant_id, status, created_at);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260424183616_AddStockAdjustmentsPhase15', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE sales ADD COLUMN IF NOT EXISTS sale_number text NULL;

ALTER TABLE sales ADD COLUMN IF NOT EXISTS subtotal_amount numeric(12,2) NOT NULL DEFAULT 0;

ALTER TABLE sales ADD COLUMN IF NOT EXISTS discount_amount numeric(12,2) NOT NULL DEFAULT 0;

ALTER TABLE sales ADD COLUMN IF NOT EXISTS notes text NULL;

ALTER TABLE sales ADD COLUMN IF NOT EXISTS sold_at timestamp with time zone NULL;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260424194956_AddSalesExtraColumns', '10.0.4');

COMMIT;

START TRANSACTION;
DROP TABLE IF EXISTS product_barcodes CASCADE;

CREATE TABLE product_barcodes (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    product_id uuid NOT NULL,
    barcode character varying(64) NOT NULL,
    is_primary boolean NOT NULL DEFAULT FALSE,
    type character varying(32) NOT NULL DEFAULT 'ean',
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_product_barcodes" PRIMARY KEY (id),
    CONSTRAINT "FK_product_barcodes_products_product_id" FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE CASCADE
);

CREATE INDEX "IX_product_barcodes_product_id" ON product_barcodes (product_id);

CREATE INDEX ix_product_barcodes_tenant_product_id ON product_barcodes (tenant_id, product_id);

CREATE UNIQUE INDEX ux_product_barcodes_tenant_barcode ON product_barcodes (tenant_id, barcode) WHERE "deleted_at" IS NULL;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260428180032_AddProductBarcodesPhaseX', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS fiscal_jobs CASCADE;
DROP TABLE IF EXISTS fiscal_files CASCADE;
DROP TABLE IF EXISTS fiscal_events CASCADE;
DROP TABLE IF EXISTS fiscal_document_items CASCADE;
DROP TABLE IF EXISTS fiscal_series CASCADE;
DROP TABLE IF EXISTS fiscal_documents CASCADE;
DROP TABLE IF EXISTS fiscal_company_settings CASCADE;
DROP TABLE IF EXISTS digital_certificates CASCADE;


CREATE TABLE digital_certificates (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    type character varying(16) NOT NULL DEFAULT 'A1',
    file_storage_key character varying(512) NOT NULL,
    password_encrypted character varying(1024),
    valid_from timestamp with time zone,
    valid_until timestamp with time zone,
    thumbprint character varying(128),
    status character varying(32) NOT NULL DEFAULT 'active',
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_digital_certificates" PRIMARY KEY (id),
    CONSTRAINT "FK_digital_certificates_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT
);

CREATE TABLE fiscal_company_settings (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    cnpj character varying(14) NOT NULL,
    razao_social character varying(180) NOT NULL,
    nome_fantasia character varying(180),
    ie character varying(32),
    im character varying(32),
    crt character varying(32),
    regime_tributario character varying(64),
    uf character varying(2) NOT NULL,
    cidade_codigo_ibge character varying(16) NOT NULL,
    ambiente_sefaz character varying(32) NOT NULL DEFAULT 'homologation',
    emite_nfe boolean NOT NULL DEFAULT FALSE,
    emite_nfce boolean NOT NULL DEFAULT FALSE,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_fiscal_company_settings" PRIMARY KEY (id),
    CONSTRAINT "FK_fiscal_company_settings_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT
);

CREATE TABLE fiscal_documents (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    sale_id uuid,
    purchase_invoice_id uuid,
    model character varying(8) NOT NULL DEFAULT '65',
    operation_type character varying(32) NOT NULL DEFAULT 'sale',
    environment character varying(32) NOT NULL DEFAULT 'homologation',
    status character varying(32) NOT NULL DEFAULT 'draft',
    access_key character varying(64),
    number integer,
    series integer,
    protocol character varying(64),
    receipt_number character varying(64),
    sefaz_status_code character varying(16),
    sefaz_message character varying(1024),
    issued_at timestamp with time zone,
    authorized_at timestamp with time zone,
    cancelled_at timestamp with time zone,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_fiscal_documents" PRIMARY KEY (id),
    CONSTRAINT "FK_fiscal_documents_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT
);

CREATE TABLE fiscal_series (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    model character varying(8) NOT NULL DEFAULT '65',
    series integer NOT NULL,
    next_number integer NOT NULL,
    environment character varying(32) NOT NULL DEFAULT 'homologation',
    status character varying(32) NOT NULL DEFAULT 'active',
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_fiscal_series" PRIMARY KEY (id),
    CONSTRAINT "FK_fiscal_series_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT
);

CREATE TABLE fiscal_document_items (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    fiscal_document_id uuid NOT NULL,
    product_id uuid NOT NULL,
    description character varying(240) NOT NULL,
    ncm character varying(16),
    cest character varying(16),
    cfop character varying(16),
    unit character varying(8) NOT NULL,
    quantity numeric(18,4) NOT NULL,
    unit_price numeric(18,4) NOT NULL,
    total_price numeric(18,4) NOT NULL,
    discount numeric(18,4) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_fiscal_document_items" PRIMARY KEY (id),
    CONSTRAINT "FK_fiscal_document_items_fiscal_documents_fiscal_document_id" FOREIGN KEY (fiscal_document_id) REFERENCES fiscal_documents (id) ON DELETE CASCADE,
    CONSTRAINT "FK_fiscal_document_items_products_product_id" FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE RESTRICT
);

CREATE TABLE fiscal_events (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    fiscal_document_id uuid NOT NULL,
    event_type character varying(32) NOT NULL,
    status character varying(32) NOT NULL DEFAULT 'pending',
    protocol character varying(64),
    sefaz_status_code character varying(16),
    sefaz_message character varying(1024),
    xml_storage_key character varying(512),
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_fiscal_events" PRIMARY KEY (id),
    CONSTRAINT "FK_fiscal_events_fiscal_documents_fiscal_document_id" FOREIGN KEY (fiscal_document_id) REFERENCES fiscal_documents (id) ON DELETE CASCADE
);

CREATE TABLE fiscal_files (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    fiscal_document_id uuid NOT NULL,
    file_type character varying(32) NOT NULL,
    storage_key character varying(512) NOT NULL,
    hash_sha256 character varying(128),
    size_bytes bigint,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_fiscal_files" PRIMARY KEY (id),
    CONSTRAINT "FK_fiscal_files_fiscal_documents_fiscal_document_id" FOREIGN KEY (fiscal_document_id) REFERENCES fiscal_documents (id) ON DELETE CASCADE
);

CREATE TABLE fiscal_jobs (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    fiscal_document_id uuid NOT NULL,
    type character varying(32) NOT NULL,
    status character varying(32) NOT NULL DEFAULT 'pending',
    attempts integer NOT NULL,
    max_attempts integer NOT NULL,
    next_attempt_at timestamp with time zone,
    error_message character varying(2048),
    locked_at timestamp with time zone,
    locked_by character varying(128),
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_fiscal_jobs" PRIMARY KEY (id),
    CONSTRAINT "FK_fiscal_jobs_fiscal_documents_fiscal_document_id" FOREIGN KEY (fiscal_document_id) REFERENCES fiscal_documents (id) ON DELETE CASCADE
);

CREATE INDEX "IX_digital_certificates_branch_id" ON digital_certificates (branch_id);

CREATE INDEX ix_digital_certificates_tenant_branch_status ON digital_certificates (tenant_id, branch_id, status);

CREATE INDEX ix_digital_certificates_tenant_id ON digital_certificates (tenant_id);

CREATE INDEX "IX_fiscal_company_settings_branch_id" ON fiscal_company_settings (branch_id);

CREATE INDEX ix_fiscal_company_settings_tenant_branch_created_at_desc ON fiscal_company_settings (tenant_id, branch_id, created_at);

CREATE INDEX ix_fiscal_company_settings_tenant_id ON fiscal_company_settings (tenant_id);

CREATE UNIQUE INDEX ux_fiscal_company_settings_tenant_branch ON fiscal_company_settings (tenant_id, branch_id);

CREATE INDEX "IX_fiscal_document_items_fiscal_document_id" ON fiscal_document_items (fiscal_document_id);

CREATE INDEX "IX_fiscal_document_items_product_id" ON fiscal_document_items (product_id);

CREATE INDEX ix_fiscal_document_items_tenant_branch_document_id ON fiscal_document_items (tenant_id, branch_id, fiscal_document_id);

CREATE INDEX ix_fiscal_document_items_tenant_product_id ON fiscal_document_items (tenant_id, product_id);

CREATE INDEX "IX_fiscal_documents_branch_id" ON fiscal_documents (branch_id);

CREATE INDEX ix_fiscal_documents_tenant_branch_model_series_number ON fiscal_documents (tenant_id, branch_id, model, series, number);

CREATE INDEX ix_fiscal_documents_tenant_branch_status ON fiscal_documents (tenant_id, branch_id, status);

CREATE INDEX ix_fiscal_documents_tenant_id ON fiscal_documents (tenant_id);

CREATE UNIQUE INDEX ux_fiscal_documents_tenant_access_key ON fiscal_documents (tenant_id, access_key) WHERE "access_key" IS NOT NULL AND "deleted_at" IS NULL;

CREATE INDEX "IX_fiscal_events_fiscal_document_id" ON fiscal_events (fiscal_document_id);

CREATE INDEX ix_fiscal_events_tenant_branch_document_id ON fiscal_events (tenant_id, branch_id, fiscal_document_id);

CREATE INDEX ix_fiscal_events_tenant_branch_type_status ON fiscal_events (tenant_id, branch_id, event_type, status);

CREATE INDEX "IX_fiscal_files_fiscal_document_id" ON fiscal_files (fiscal_document_id);

CREATE INDEX ix_fiscal_files_tenant_branch_document_id ON fiscal_files (tenant_id, branch_id, fiscal_document_id);

CREATE INDEX ix_fiscal_files_tenant_storage_key ON fiscal_files (tenant_id, storage_key);

CREATE INDEX "IX_fiscal_jobs_fiscal_document_id" ON fiscal_jobs (fiscal_document_id);

CREATE INDEX ix_fiscal_jobs_tenant_branch_status_next_attempt ON fiscal_jobs (tenant_id, branch_id, status, next_attempt_at);

CREATE INDEX ix_fiscal_jobs_tenant_document_id ON fiscal_jobs (tenant_id, fiscal_document_id);

CREATE INDEX "IX_fiscal_series_branch_id" ON fiscal_series (branch_id);

CREATE INDEX ix_fiscal_series_tenant_branch_status ON fiscal_series (tenant_id, branch_id, status);

CREATE UNIQUE INDEX ux_fiscal_series_tenant_branch_model_series_env ON fiscal_series (tenant_id, branch_id, model, series, environment);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260428183130_AddFiscalBasePhase1', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE fiscal_files ADD content_base64 text;

DROP TABLE IF EXISTS product_fiscal_profiles CASCADE;

CREATE TABLE product_fiscal_profiles (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    product_id uuid NOT NULL,
    ncm character varying(16),
    cfop_saida_interna character varying(16),
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_product_fiscal_profiles" PRIMARY KEY (id),
    CONSTRAINT "FK_product_fiscal_profiles_products_product_id" FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE CASCADE
);

CREATE INDEX "IX_product_fiscal_profiles_product_id" ON product_fiscal_profiles (product_id);

CREATE INDEX ix_product_fiscal_profiles_tenant_created_at_desc ON product_fiscal_profiles (tenant_id, created_at);

CREATE UNIQUE INDEX ux_product_fiscal_profiles_tenant_product_id ON product_fiscal_profiles (tenant_id, product_id) WHERE "deleted_at" IS NULL;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260428191416_AddFiscalPanelPhase4', '10.0.4');

COMMIT;

START TRANSACTION;
DROP TABLE IF EXISTS fiscal_provider_settings CASCADE;

CREATE TABLE fiscal_provider_settings (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    provider_type character varying(32) NOT NULL DEFAULT 'fake',
    environment character varying(32) NOT NULL DEFAULT 'homologation',
    base_url character varying(512),
    api_key character varying(512),
    status character varying(32) NOT NULL DEFAULT 'active',
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_fiscal_provider_settings" PRIMARY KEY (id),
    CONSTRAINT "FK_fiscal_provider_settings_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT
);

CREATE INDEX "IX_fiscal_provider_settings_branch_id" ON fiscal_provider_settings (branch_id);

CREATE INDEX ix_fiscal_provider_settings_tenant_branch_status ON fiscal_provider_settings (tenant_id, branch_id, status);

CREATE UNIQUE INDEX ux_fiscal_provider_settings_tenant_branch ON fiscal_provider_settings (tenant_id, branch_id) WHERE "deleted_at" IS NULL;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260428193047_AddFiscalProviderSettings', '10.0.4');

COMMIT;

START TRANSACTION;
DROP TABLE IF EXISTS fiscal_provider_logs CASCADE;

CREATE TABLE fiscal_provider_logs (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    fiscal_document_id uuid NOT NULL,
    provider character varying(32) NOT NULL,
    environment character varying(32) NOT NULL,
    operation character varying(64) NOT NULL,
    request_json text,
    response_json text,
    http_status integer,
    success boolean NOT NULL,
    error_message character varying(2048),
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_fiscal_provider_logs" PRIMARY KEY (id)
);

CREATE INDEX ix_fiscal_provider_logs_tenant_branch_created_at_desc ON fiscal_provider_logs (tenant_id, branch_id, created_at);

CREATE INDEX ix_fiscal_provider_logs_tenant_document_created_at_desc ON fiscal_provider_logs (tenant_id, fiscal_document_id, created_at);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260428194838_AddFiscalProviderLogs', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE fiscal_company_settings ADD csc_id text;

ALTER TABLE fiscal_company_settings ADD csc_token text;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260429130917_AddFiscalCompanySettingsCsc', '10.0.4');

COMMIT;

START TRANSACTION;
DROP TABLE IF EXISTS financial_payables CASCADE;

DROP TABLE IF EXISTS financial_receivables CASCADE;

DROP TABLE IF EXISTS financial_receivable_sequences CASCADE;

CREATE TABLE financial_payables (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    supplier_id uuid,
    description text NOT NULL,
    amount numeric NOT NULL,
    issue_date date NOT NULL,
    due_date date NOT NULL,
    paid_date date,
    status text NOT NULL DEFAULT 'open',
    source text NOT NULL DEFAULT 'manual',
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_financial_payables" PRIMARY KEY (id),
    CONSTRAINT ck_financial_payables_source CHECK ("source" IN ('migration', 'manual', 'sale')),
    CONSTRAINT ck_financial_payables_status CHECK ("status" IN ('open', 'paid', 'overdue', 'canceled')),
    CONSTRAINT "FK_financial_payables_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_financial_payables_suppliers_supplier_id" FOREIGN KEY (supplier_id) REFERENCES suppliers (id) ON DELETE SET NULL
);

CREATE TABLE financial_receivables (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    customer_id uuid,
    description text NOT NULL,
    amount numeric NOT NULL,
    issue_date date NOT NULL,
    due_date date NOT NULL,
    paid_date date,
    status text NOT NULL DEFAULT 'open',
    source text NOT NULL DEFAULT 'manual',
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_financial_receivables" PRIMARY KEY (id),
    CONSTRAINT ck_financial_receivables_source CHECK ("source" IN ('migration', 'manual', 'sale')),
    CONSTRAINT ck_financial_receivables_status CHECK ("status" IN ('open', 'paid', 'overdue', 'canceled')),
    CONSTRAINT "FK_financial_receivables_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_financial_receivables_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE SET NULL
);

CREATE INDEX "IX_financial_payables_branch_id" ON financial_payables (branch_id);

CREATE INDEX "IX_financial_payables_supplier_id" ON financial_payables (supplier_id);

CREATE INDEX ix_financial_payables_tenant_branch_id ON financial_payables (tenant_id, branch_id);

CREATE INDEX ix_financial_payables_tenant_id ON financial_payables (tenant_id);

CREATE INDEX ix_financial_payables_tenant_supplier_id ON financial_payables (tenant_id, supplier_id);

CREATE INDEX "IX_financial_receivables_branch_id" ON financial_receivables (branch_id);

CREATE INDEX "IX_financial_receivables_customer_id" ON financial_receivables (customer_id);

CREATE INDEX ix_financial_receivables_tenant_branch_id ON financial_receivables (tenant_id, branch_id);

CREATE INDEX ix_financial_receivables_tenant_customer_id ON financial_receivables (tenant_id, customer_id);

CREATE INDEX ix_financial_receivables_tenant_id ON financial_receivables (tenant_id);

CREATE TABLE financial_receivable_sequences (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    year integer NOT NULL,
    prefix character varying(10) NOT NULL DEFAULT 'REC',
    next_number integer NOT NULL DEFAULT 1,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_financial_receivable_sequences" PRIMARY KEY (id),
    CONSTRAINT "FK_financial_receivable_sequences_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE CASCADE
);

CREATE UNIQUE INDEX ux_financial_receivable_sequences_tenant_branch_year ON financial_receivable_sequences (tenant_id, branch_id, year);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260430125236_AddMinimalFinancialArAp', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS migration_errors CASCADE;
DROP TABLE IF EXISTS migration_staging_rows CASCADE;
DROP TABLE IF EXISTS migration_staging_batches CASCADE;
DROP TABLE IF EXISTS migration_column_mappings CASCADE;
DROP TABLE IF EXISTS migration_table_mappings CASCADE;
DROP TABLE IF EXISTS migration_source_columns CASCADE;
DROP TABLE IF EXISTS migration_source_tables CASCADE;
DROP TABLE IF EXISTS system_schema_columns CASCADE;
DROP TABLE IF EXISTS system_schema_tables CASCADE;
DROP TABLE IF EXISTS migration_sources CASCADE;
DROP TABLE IF EXISTS migration_audit_logs CASCADE;
DROP TABLE IF EXISTS migration_jobs CASCADE;


CREATE TABLE migration_jobs (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    target_tenant_id uuid NOT NULL,
    target_branch_id uuid NOT NULL,
    created_by_user_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    status text NOT NULL DEFAULT 'draft',
    title text,
    notes text,
    started_at timestamp with time zone,
    finished_at timestamp with time zone,
    rollback_available boolean NOT NULL DEFAULT FALSE,
    rolled_back_at timestamp with time zone,
    summary jsonb,
    CONSTRAINT "PK_migration_jobs" PRIMARY KEY (id),
    CONSTRAINT ck_migration_jobs_status CHECK ("status" IN ('draft', 'configured', 'staging', 'validated', 'importing', 'completed', 'failed', 'rolled_back'))
);

CREATE TABLE system_schema_tables (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    name text NOT NULL,
    display_name text,
    module text,
    sort_order integer NOT NULL DEFAULT 0,
    active boolean NOT NULL DEFAULT TRUE,
    CONSTRAINT "PK_system_schema_tables" PRIMARY KEY (id)
);

CREATE TABLE migration_audit_logs (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    migration_job_id uuid NOT NULL,
    occurred_at timestamp with time zone NOT NULL DEFAULT (now()),
    actor_user_id uuid NOT NULL,
    action text NOT NULL,
    entity_type text,
    entity_id uuid,
    payload jsonb,
    CONSTRAINT "PK_migration_audit_logs" PRIMARY KEY (id),
    CONSTRAINT "FK_migration_audit_logs_migration_jobs_migration_job_id" FOREIGN KEY (migration_job_id) REFERENCES migration_jobs (id) ON DELETE CASCADE
);

CREATE TABLE migration_sources (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    migration_job_id uuid NOT NULL,
    source_type text NOT NULL DEFAULT 'csv',
    file_name text,
    content_type text,
    size_bytes bigint,
    storage_provider text,
    storage_key text,
    status text NOT NULL DEFAULT 'registered',
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by_user_id uuid NOT NULL,
    discovered_at timestamp with time zone,
    connection_info jsonb,
    CONSTRAINT "PK_migration_sources" PRIMARY KEY (id),
    CONSTRAINT ck_migration_sources_source_type CHECK ("source_type" IN ('csv', 'xlsx', 'postgres')),
    CONSTRAINT ck_migration_sources_status CHECK ("status" IN ('registered', 'uploaded', 'discovered', 'failed')),
    CONSTRAINT "FK_migration_sources_migration_jobs_migration_job_id" FOREIGN KEY (migration_job_id) REFERENCES migration_jobs (id) ON DELETE CASCADE
);

CREATE TABLE system_schema_columns (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    system_schema_table_id uuid NOT NULL,
    name text NOT NULL,
    data_type text,
    nullable boolean NOT NULL,
    required_for_import boolean NOT NULL DEFAULT FALSE,
    sort_order integer NOT NULL DEFAULT 0,
    CONSTRAINT "PK_system_schema_columns" PRIMARY KEY (id),
    CONSTRAINT "FK_system_schema_columns_system_schema_tables_system_schema_ta~" FOREIGN KEY (system_schema_table_id) REFERENCES system_schema_tables (id) ON DELETE CASCADE
);

CREATE TABLE migration_source_tables (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    migration_source_id uuid NOT NULL,
    name text NOT NULL,
    display_name text,
    estimated_row_count bigint,
    detected_domain text,
    confidence text NOT NULL DEFAULT 'low',
    selected boolean NOT NULL DEFAULT FALSE,
    CONSTRAINT "PK_migration_source_tables" PRIMARY KEY (id),
    CONSTRAINT ck_migration_source_tables_confidence CHECK ("confidence" IN ('high', 'medium', 'low', 'review')),
    CONSTRAINT "FK_migration_source_tables_migration_sources_migration_source_~" FOREIGN KEY (migration_source_id) REFERENCES migration_sources (id) ON DELETE CASCADE
);

CREATE TABLE migration_source_columns (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    migration_source_table_id uuid NOT NULL,
    name text NOT NULL,
    data_type text,
    nullable boolean NOT NULL DEFAULT TRUE,
    CONSTRAINT "PK_migration_source_columns" PRIMARY KEY (id),
    CONSTRAINT "FK_migration_source_columns_migration_source_tables_migration_~" FOREIGN KEY (migration_source_table_id) REFERENCES migration_source_tables (id) ON DELETE CASCADE
);

CREATE TABLE migration_table_mappings (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    migration_job_id uuid NOT NULL,
    migration_source_table_id uuid NOT NULL,
    target_table text NOT NULL,
    confidence text NOT NULL DEFAULT 'low',
    status text NOT NULL DEFAULT 'suggested',
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by_user_id uuid NOT NULL,
    CONSTRAINT "PK_migration_table_mappings" PRIMARY KEY (id),
    CONSTRAINT ck_migration_table_mappings_confidence CHECK ("confidence" IN ('high', 'medium', 'low', 'review')),
    CONSTRAINT ck_migration_table_mappings_status CHECK ("status" IN ('suggested', 'confirmed', 'ignored')),
    CONSTRAINT "FK_migration_table_mappings_migration_jobs_migration_job_id" FOREIGN KEY (migration_job_id) REFERENCES migration_jobs (id) ON DELETE CASCADE,
    CONSTRAINT "FK_migration_table_mappings_migration_source_tables_migration_~" FOREIGN KEY (migration_source_table_id) REFERENCES migration_source_tables (id) ON DELETE CASCADE
);

CREATE TABLE migration_column_mappings (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    migration_table_mapping_id uuid NOT NULL,
    migration_source_column_id uuid NOT NULL,
    target_column text NOT NULL,
    confidence text NOT NULL DEFAULT 'low',
    status text NOT NULL DEFAULT 'suggested',
    CONSTRAINT "PK_migration_column_mappings" PRIMARY KEY (id),
    CONSTRAINT ck_migration_column_mappings_confidence CHECK ("confidence" IN ('high', 'medium', 'low', 'review')),
    CONSTRAINT ck_migration_column_mappings_status CHECK ("status" IN ('suggested', 'confirmed', 'ignored')),
    CONSTRAINT "FK_migration_column_mappings_migration_source_columns_migratio~" FOREIGN KEY (migration_source_column_id) REFERENCES migration_source_columns (id) ON DELETE CASCADE,
    CONSTRAINT "FK_migration_column_mappings_migration_table_mappings_migratio~" FOREIGN KEY (migration_table_mapping_id) REFERENCES migration_table_mappings (id) ON DELETE CASCADE
);

CREATE TABLE migration_staging_batches (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    migration_job_id uuid NOT NULL,
    migration_table_mapping_id uuid NOT NULL,
    status text NOT NULL DEFAULT 'created',
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by_user_id uuid NOT NULL,
    completed_at timestamp with time zone,
    CONSTRAINT "PK_migration_staging_batches" PRIMARY KEY (id),
    CONSTRAINT ck_migration_staging_batches_status CHECK ("status" IN ('created', 'staging', 'completed', 'failed')),
    CONSTRAINT "FK_migration_staging_batches_migration_jobs_migration_job_id" FOREIGN KEY (migration_job_id) REFERENCES migration_jobs (id) ON DELETE CASCADE,
    CONSTRAINT "FK_migration_staging_batches_migration_table_mappings_migratio~" FOREIGN KEY (migration_table_mapping_id) REFERENCES migration_table_mappings (id) ON DELETE CASCADE
);

CREATE TABLE migration_staging_rows (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    migration_staging_batch_id uuid NOT NULL,
    row_number integer NOT NULL,
    raw jsonb NOT NULL,
    normalized jsonb,
    status text NOT NULL DEFAULT 'staged',
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    CONSTRAINT "PK_migration_staging_rows" PRIMARY KEY (id),
    CONSTRAINT ck_migration_staging_rows_status CHECK ("status" IN ('staged', 'validated', 'invalid', 'imported', 'skipped', 'failed')),
    CONSTRAINT "FK_migration_staging_rows_migration_staging_batches_migration_~" FOREIGN KEY (migration_staging_batch_id) REFERENCES migration_staging_batches (id) ON DELETE CASCADE
);

CREATE TABLE migration_errors (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    migration_job_id uuid NOT NULL,
    migration_staging_row_id uuid,
    migration_source_table_id uuid,
    stage text NOT NULL,
    code text NOT NULL,
    message text NOT NULL,
    occurred_at timestamp with time zone NOT NULL DEFAULT (now()),
    payload jsonb,
    CONSTRAINT "PK_migration_errors" PRIMARY KEY (id),
    CONSTRAINT "FK_migration_errors_migration_jobs_migration_job_id" FOREIGN KEY (migration_job_id) REFERENCES migration_jobs (id) ON DELETE CASCADE,
    CONSTRAINT "FK_migration_errors_migration_source_tables_migration_source_t~" FOREIGN KEY (migration_source_table_id) REFERENCES migration_source_tables (id) ON DELETE SET NULL,
    CONSTRAINT "FK_migration_errors_migration_staging_rows_migration_staging_r~" FOREIGN KEY (migration_staging_row_id) REFERENCES migration_staging_rows (id) ON DELETE CASCADE
);

CREATE INDEX ix_migration_audit_logs_job_id ON migration_audit_logs (migration_job_id);

CREATE INDEX ix_migration_audit_logs_occurred_at_desc ON migration_audit_logs (occurred_at);

CREATE INDEX ix_migration_column_mappings_source_column_id ON migration_column_mappings (migration_source_column_id);

CREATE INDEX ix_migration_column_mappings_table_mapping_id ON migration_column_mappings (migration_table_mapping_id);

CREATE UNIQUE INDEX ux_migration_column_mappings_table_source_column ON migration_column_mappings (migration_table_mapping_id, migration_source_column_id);

CREATE INDEX ix_migration_errors_job_id ON migration_errors (migration_job_id);

CREATE INDEX ix_migration_errors_source_table_id ON migration_errors (migration_source_table_id);

CREATE INDEX ix_migration_errors_staging_row_id ON migration_errors (migration_staging_row_id);

CREATE INDEX ix_migration_jobs_created_at_desc ON migration_jobs (created_at);

CREATE INDEX ix_migration_jobs_target_tenant_branch_id ON migration_jobs (target_tenant_id, target_branch_id);

CREATE INDEX ix_migration_jobs_target_tenant_id ON migration_jobs (target_tenant_id);

CREATE INDEX ix_migration_source_columns_table_id ON migration_source_columns (migration_source_table_id);

CREATE UNIQUE INDEX ux_migration_source_columns_table_name ON migration_source_columns (migration_source_table_id, name);

CREATE INDEX ix_migration_source_tables_source_id ON migration_source_tables (migration_source_id);

CREATE UNIQUE INDEX ux_migration_source_tables_source_name ON migration_source_tables (migration_source_id, name);

CREATE INDEX ix_migration_sources_migration_job_id ON migration_sources (migration_job_id);

CREATE INDEX ix_migration_staging_batches_job_id ON migration_staging_batches (migration_job_id);

CREATE INDEX ix_migration_staging_batches_table_mapping_id ON migration_staging_batches (migration_table_mapping_id);

CREATE INDEX ix_migration_staging_rows_batch_id ON migration_staging_rows (migration_staging_batch_id);

CREATE UNIQUE INDEX ux_migration_staging_rows_batch_row_number ON migration_staging_rows (migration_staging_batch_id, row_number);

CREATE INDEX ix_migration_table_mappings_job_id ON migration_table_mappings (migration_job_id);

CREATE INDEX ix_migration_table_mappings_source_table_id ON migration_table_mappings (migration_source_table_id);

CREATE UNIQUE INDEX ux_migration_table_mappings_job_source_table ON migration_table_mappings (migration_job_id, migration_source_table_id);

CREATE INDEX ix_system_schema_columns_table_id ON system_schema_columns (system_schema_table_id);

CREATE UNIQUE INDEX ux_system_schema_columns_table_name ON system_schema_columns (system_schema_table_id, name);

CREATE UNIQUE INDEX ux_system_schema_tables_name ON system_schema_tables (name);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260430130313_AddMigrationEngineCorePhase1', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE migration_errors ADD severity text NOT NULL DEFAULT 'error';

DROP TABLE IF EXISTS migration_imported_entities CASCADE;

CREATE TABLE migration_imported_entities (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    migration_job_id uuid NOT NULL,
    migration_staging_row_id uuid,
    entity_type text NOT NULL,
    entity_id uuid NOT NULL,
    imported_at timestamp with time zone NOT NULL DEFAULT (now()),
    imported_by_user_id uuid NOT NULL,
    CONSTRAINT "PK_migration_imported_entities" PRIMARY KEY (id),
    CONSTRAINT "FK_migration_imported_entities_migration_jobs_migration_job_id" FOREIGN KEY (migration_job_id) REFERENCES migration_jobs (id) ON DELETE CASCADE,
    CONSTRAINT "FK_migration_imported_entities_migration_staging_rows_migratio~" FOREIGN KEY (migration_staging_row_id) REFERENCES migration_staging_rows (id) ON DELETE SET NULL
);

ALTER TABLE migration_errors ADD CONSTRAINT ck_migration_errors_severity CHECK ("severity" IN ('error', 'warning'));

CREATE INDEX ix_migration_imported_entities_job_id ON migration_imported_entities (migration_job_id);

CREATE INDEX ix_migration_imported_entities_staging_row_id ON migration_imported_entities (migration_staging_row_id);

CREATE UNIQUE INDEX ux_migration_imported_entities_job_entity ON migration_imported_entities (migration_job_id, entity_type, entity_id);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260430132049_AddMigrationEngineRollbackTrackingAndErrorsV2', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS migration_template_column_mappings CASCADE;
DROP TABLE IF EXISTS migration_template_table_mappings CASCADE;
DROP TABLE IF EXISTS migration_templates CASCADE;


CREATE TABLE migration_templates (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    name character varying(200) NOT NULL,
    source_system_name character varying(200) NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by_user_id uuid NOT NULL,
    updated_at timestamp with time zone,
    updated_by_user_id uuid,
    CONSTRAINT "PK_migration_templates" PRIMARY KEY (id)
);

CREATE TABLE migration_template_column_mappings (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    migration_template_id uuid NOT NULL,
    source_table_name character varying(200) NOT NULL,
    target_table_name character varying(200) NOT NULL,
    source_column_name character varying(200) NOT NULL,
    target_column_path character varying(300) NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by_user_id uuid NOT NULL,
    CONSTRAINT "PK_migration_template_column_mappings" PRIMARY KEY (id),
    CONSTRAINT "FK_migration_template_column_mappings_migration_templates_migr~" FOREIGN KEY (migration_template_id) REFERENCES migration_templates (id) ON DELETE CASCADE
);

CREATE TABLE migration_template_table_mappings (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    migration_template_id uuid NOT NULL,
    source_table_name character varying(200) NOT NULL,
    target_table_name character varying(200) NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by_user_id uuid NOT NULL,
    CONSTRAINT "PK_migration_template_table_mappings" PRIMARY KEY (id),
    CONSTRAINT "FK_migration_template_table_mappings_migration_templates_migra~" FOREIGN KEY (migration_template_id) REFERENCES migration_templates (id) ON DELETE CASCADE
);

CREATE UNIQUE INDEX ux_migration_template_column_mappings_template_table_source_target ON migration_template_column_mappings (migration_template_id, source_table_name, target_table_name, source_column_name, target_column_path);

CREATE UNIQUE INDEX ux_migration_template_table_mappings_template_source_target ON migration_template_table_mappings (migration_template_id, source_table_name, target_table_name);

CREATE INDEX ix_migration_templates_source_system_name ON migration_templates (source_system_name);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260430185338_AddMigrationTemplatesPhase1', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE tenants ADD billing_email character varying(250);

ALTER TABLE tenants ADD cnpj_root character varying(8);

ALTER TABLE tenants ADD next_billing_at timestamp with time zone;

ALTER TABLE tenants ADD subscription_status character varying(30) NOT NULL DEFAULT 'trialing';

ALTER TABLE tenants ADD trial_ends_at timestamp with time zone;

ALTER TABLE tenants ADD trial_started_at timestamp with time zone;

ALTER TABLE branches ADD cnpj character varying(14);

CREATE UNIQUE INDEX ux_tenants_cnpj_root ON tenants (cnpj_root) WHERE "cnpj_root" IS NOT NULL;

CREATE UNIQUE INDEX ux_branches_tenant_cnpj ON branches (tenant_id, cnpj) WHERE "cnpj" IS NOT NULL;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260504123227_AddTenantCnpjRootAndSignupTrialPhase1', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS subscription_payments CASCADE;
DROP TABLE IF EXISTS subscription_invoices CASCADE;
DROP TABLE IF EXISTS subscriptions CASCADE;
DROP TABLE IF EXISTS payment_webhook_events CASCADE;
DROP TABLE IF EXISTS payment_provider_customers CASCADE;


CREATE TABLE payment_provider_customers (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    provider character varying(30) NOT NULL DEFAULT 'asaas',
    customer_id character varying(120) NOT NULL,
    synced_at timestamp with time zone NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_payment_provider_customers" PRIMARY KEY (id)
);

CREATE TABLE payment_webhook_events (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    provider character varying(30) NOT NULL DEFAULT 'asaas',
    event_id character varying(120) NOT NULL,
    payload jsonb NOT NULL,
    received_at timestamp with time zone NOT NULL DEFAULT (now()),
    processed_at timestamp with time zone,
    processing_error character varying(500),
    CONSTRAINT "PK_payment_webhook_events" PRIMARY KEY (id)
);

CREATE TABLE subscriptions (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    status character varying(30) NOT NULL DEFAULT 'trialing',
    plan_code character varying(80) NOT NULL DEFAULT 'default',
    monthly_amount numeric(12,2) NOT NULL DEFAULT 0.0,
    currency character varying(10) NOT NULL DEFAULT 'BRL',
    trial_started_at timestamp with time zone,
    trial_ends_at timestamp with time zone,
    current_period_started_at timestamp with time zone,
    current_period_ends_at timestamp with time zone,
    next_billing_at timestamp with time zone,
    grace_until timestamp with time zone,
    last_manual_grace_at timestamp with time zone,
    provider character varying(30) NOT NULL DEFAULT 'none',
    provider_subscription_id character varying(120),
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_subscriptions" PRIMARY KEY (id),
    CONSTRAINT ck_subscriptions_status CHECK ("status" IN ('trialing','active','past_due','suspended','canceled'))
);

CREATE TABLE subscription_invoices (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    subscription_id uuid NOT NULL,
    status character varying(30) NOT NULL DEFAULT 'open',
    issue_date date NOT NULL,
    due_date date NOT NULL,
    paid_at timestamp with time zone,
    amount numeric(12,2) NOT NULL,
    currency character varying(10) NOT NULL DEFAULT 'BRL',
    provider character varying(30) NOT NULL DEFAULT 'none',
    provider_invoice_id character varying(120),
    provider_payload jsonb,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_subscription_invoices" PRIMARY KEY (id),
    CONSTRAINT ck_subscription_invoices_status CHECK ("status" IN ('open','paid','overdue','canceled')),
    CONSTRAINT "FK_subscription_invoices_subscriptions_subscription_id" FOREIGN KEY (subscription_id) REFERENCES subscriptions (id) ON DELETE CASCADE
);

CREATE TABLE subscription_payments (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    invoice_id uuid NOT NULL,
    status character varying(30) NOT NULL DEFAULT 'paid',
    method character varying(30) NOT NULL DEFAULT 'pix',
    amount numeric(12,2) NOT NULL,
    paid_at timestamp with time zone NOT NULL,
    provider character varying(30) NOT NULL DEFAULT 'none',
    provider_payment_id character varying(120),
    provider_payload jsonb,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_subscription_payments" PRIMARY KEY (id),
    CONSTRAINT ck_subscription_payments_method CHECK ("method" IN ('pix','boleto','card','transfer','cash','other')),
    CONSTRAINT ck_subscription_payments_status CHECK ("status" IN ('paid','refunded','chargeback')),
    CONSTRAINT "FK_subscription_payments_subscription_invoices_invoice_id" FOREIGN KEY (invoice_id) REFERENCES subscription_invoices (id) ON DELETE CASCADE
);

CREATE UNIQUE INDEX ux_payment_provider_customers_provider_customer_id ON payment_provider_customers (provider, customer_id);

CREATE UNIQUE INDEX ux_payment_provider_customers_tenant_id ON payment_provider_customers (tenant_id);

CREATE INDEX ix_payment_webhook_events_provider_received_at_desc ON payment_webhook_events (provider, received_at);

CREATE UNIQUE INDEX ux_payment_webhook_events_provider_event_id ON payment_webhook_events (provider, event_id);

CREATE INDEX "IX_subscription_invoices_subscription_id" ON subscription_invoices (subscription_id);

CREATE INDEX ix_subscription_invoices_tenant_id ON subscription_invoices (tenant_id);

CREATE INDEX ix_subscription_invoices_tenant_status_due_date ON subscription_invoices (tenant_id, status, due_date);

CREATE INDEX ix_subscription_invoices_tenant_subscription_due_date ON subscription_invoices (tenant_id, subscription_id, due_date);

CREATE INDEX "IX_subscription_payments_invoice_id" ON subscription_payments (invoice_id);

CREATE INDEX ix_subscription_payments_tenant_id ON subscription_payments (tenant_id);

CREATE INDEX ix_subscription_payments_tenant_invoice_paid_at ON subscription_payments (tenant_id, invoice_id, paid_at);

CREATE INDEX ix_subscriptions_tenant_status ON subscriptions (tenant_id, status);

CREATE UNIQUE INDEX ux_subscriptions_tenant_id ON subscriptions (tenant_id);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260504125218_AddBillingBasePhase2', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS company_legal_responsibles CASCADE;
DROP TABLE IF EXISTS company_addresses CASCADE;
DROP TABLE IF EXISTS company_profiles CASCADE;


CREATE TABLE company_profiles (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    cnpj character varying(14) NOT NULL,
    cnpj_root character varying(8) NOT NULL,
    razao_social character varying(200),
    nome_fantasia character varying(200),
    inscricao_estadual character varying(30),
    inscricao_municipal character varying(30),
    regime_tributario character varying(30),
    cnae_principal character varying(20),
    email_fiscal character varying(250),
    email_financeiro character varying(250),
    telefone character varying(30),
    whatsapp character varying(30),
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_company_profiles" PRIMARY KEY (id),
    CONSTRAINT ck_company_profiles_cnpj_digits CHECK ("cnpj" ~ '^[0-9]{14}$'),
    CONSTRAINT ck_company_profiles_cnpj_root_digits CHECK ("cnpj_root" ~ '^[0-9]{8}$'),
    CONSTRAINT ck_company_profiles_cnpj_root_matches CHECK ("cnpj_root" = substring("cnpj" from 1 for 8)),
    CONSTRAINT "FK_company_profiles_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE RESTRICT
);

CREATE TABLE company_addresses (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    company_profile_id uuid NOT NULL,
    cep character varying(10),
    rua character varying(150),
    numero character varying(20),
    complemento character varying(80),
    bairro character varying(80),
    cidade character varying(80),
    estado character varying(2),
    pais character varying(2),
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_company_addresses" PRIMARY KEY (id),
    CONSTRAINT "FK_company_addresses_company_profiles_company_profile_id" FOREIGN KEY (company_profile_id) REFERENCES company_profiles (id) ON DELETE CASCADE
);

CREATE TABLE company_legal_responsibles (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    company_profile_id uuid NOT NULL,
    nome character varying(150),
    cpf character varying(11),
    email character varying(250),
    telefone character varying(30),
    cargo character varying(80),
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_company_legal_responsibles" PRIMARY KEY (id),
    CONSTRAINT ck_company_legal_responsibles_cpf_digits CHECK ("cpf" IS NULL OR "cpf" ~ '^[0-9]{11}$'),
    CONSTRAINT "FK_company_legal_responsibles_company_profiles_company_profile~" FOREIGN KEY (company_profile_id) REFERENCES company_profiles (id) ON DELETE CASCADE
);

CREATE UNIQUE INDEX ux_company_addresses_company_profile_id ON company_addresses (company_profile_id);

CREATE UNIQUE INDEX ux_company_legal_responsibles_company_profile_id ON company_legal_responsibles (company_profile_id);

CREATE UNIQUE INDEX ux_company_profiles_cnpj ON company_profiles (cnpj);

CREATE UNIQUE INDEX ux_company_profiles_cnpj_root ON company_profiles (cnpj_root);

CREATE UNIQUE INDEX ux_company_profiles_tenant_id ON company_profiles (tenant_id);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260504182135_AddCompanyProfileOnboardingPhase1', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE users ADD first_name character varying(80);

ALTER TABLE users ADD last_name character varying(160);

ALTER TABLE users ADD secondary_email character varying(250);

ALTER TABLE tenants ADD domain_slug character varying(80);

ALTER TABLE tenants ADD internal_email_domain character varying(160);

ALTER TABLE tenants ADD plan_code character varying(30);

ALTER TABLE users ADD CONSTRAINT ck_users_secondary_email_trimmed CHECK ("secondary_email" IS NULL OR "secondary_email" = btrim("secondary_email"));

CREATE UNIQUE INDEX ux_tenants_domain_slug ON tenants (domain_slug) WHERE "domain_slug" IS NOT NULL;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260504204105_AddSignupV2TenantAndUserFields', '10.0.4');

COMMIT;

START TRANSACTION;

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


INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260505165500_AddCustomerCommercialRulesCore', '10.0.4');

COMMIT;

START TRANSACTION;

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


INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260506113000_AddDiscountTablesAndSaleItemDiscountTraceability', '10.0.4');

COMMIT;

START TRANSACTION;

WITH base AS (
    SELECT tenant_id, COALESCE(MAX(internal_code::int), 0) AS max_code
    FROM users
    WHERE deleted_at IS NULL
      AND internal_code ~ '^[0-9]+$'
    GROUP BY tenant_id
),
ranked AS (
    SELECT
        u.id,
        u.tenant_id,
        ROW_NUMBER() OVER (PARTITION BY u.tenant_id ORDER BY u.created_at, u.id) AS rn
    FROM users u
    WHERE u.deleted_at IS NULL
      AND (u.internal_code IS NULL OR btrim(u.internal_code) = '')
)
UPDATE users u
SET internal_code = (COALESCE(base.max_code, 0) + ranked.rn)::text
FROM ranked
LEFT JOIN base ON base.tenant_id = ranked.tenant_id
WHERE u.id = ranked.id;



CREATE UNIQUE INDEX IF NOT EXISTS ux_users_tenant_internal_code_numeric
ON users (tenant_id, internal_code)
WHERE deleted_at IS NULL
  AND internal_code ~ '^[0-9]+$';


DROP TABLE IF EXISTS seller_profiles CASCADE;

CREATE TABLE seller_profiles (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    user_id uuid NOT NULL,
    commission_percent numeric(8,4) NOT NULL DEFAULT 0.0,
    monthly_goal_amount numeric(14,2) NOT NULL DEFAULT 0.0,
    notes text,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    CONSTRAINT "PK_seller_profiles" PRIMARY KEY (id),
    CONSTRAINT "FK_seller_profiles_users_user_id" FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE CASCADE
);

CREATE INDEX ix_seller_profiles_tenant_id ON seller_profiles (tenant_id);

CREATE UNIQUE INDEX ux_seller_profiles_tenant_user_id ON seller_profiles (tenant_id, user_id);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260508114600_AddSellerProfilesAndUserInternalCodeUnique', '10.0.4');

COMMIT;

START TRANSACTION;
DO $$
                BEGIN
                    -- Adicionar coluna seller_profile_id se não existir
                    IF NOT EXISTS (
                        SELECT 1 FROM information_schema.columns 
                        WHERE table_name = 'sales' AND column_name = 'seller_profile_id'
                    ) THEN
                        ALTER TABLE sales ADD COLUMN seller_profile_id UUID;
                    END IF;

                    -- Criar índice se não existir (case-insensitive)
                    IF NOT EXISTS (
                        SELECT 1 FROM pg_indexes 
                        WHERE tablename = 'sales' AND lower(indexname) = 'ix_sales_seller_profile_id'
                    ) THEN
                        CREATE INDEX IX_sales_seller_profile_id ON sales(seller_profile_id);
                    END IF;

                    -- Adicionar FK se não existir (case-insensitive)
                    IF NOT EXISTS (
                        SELECT 1 FROM information_schema.table_constraints 
                        WHERE table_name = 'sales' AND lower(constraint_name) = 'fk_sales_seller_profiles_seller_profile_id'
                    ) THEN
                        ALTER TABLE sales 
                        ADD CONSTRAINT fk_sales_seller_profiles_seller_profile_id 
                        FOREIGN KEY (seller_profile_id) REFERENCES seller_profiles(id) 
                        ON DELETE SET NULL;
                    END IF;
                END $$;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260511202327_AddSellerProfileToSales', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE audit_events ADD after jsonb;

ALTER TABLE audit_events ADD before jsonb;

ALTER TABLE audit_events ADD branch_id uuid;

ALTER TABLE audit_events ADD ip_address character varying(45);

ALTER TABLE audit_events ADD source character varying(100);

CREATE INDEX ix_audit_events_tenant_actor_occurred_at ON audit_events (tenant_id, actor_user_id, occurred_at);

CREATE INDEX ix_audit_events_tenant_branch_occurred_at ON audit_events (tenant_id, branch_id, occurred_at);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260511204955_EnhanceAuditEventForEnterpriseAudit', '10.0.4');

COMMIT;

START TRANSACTION;
DROP TABLE IF EXISTS discount_approval_logs CASCADE;

CREATE TABLE discount_approval_logs (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    branch_id uuid,
    sale_id uuid,
    discount_table_rule_id uuid,
    discount_table_id uuid,
    approved_by_user_id uuid,
    approval_reason character varying(500),
    approved boolean NOT NULL,
    approved_at timestamp with time zone NOT NULL,
    rejection_reason character varying(500),
    discount_amount numeric,
    discount_type character varying(50),
    requested_by_user_id uuid,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone,
    created_by uuid,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_discount_approval_logs" PRIMARY KEY (id),
    CONSTRAINT "FK_discount_approval_logs_discount_table_rules_discount_table_~" FOREIGN KEY (discount_table_rule_id) REFERENCES discount_table_rules (id) ON DELETE SET NULL,
    CONSTRAINT "FK_discount_approval_logs_discount_tables_discount_table_id" FOREIGN KEY (discount_table_id) REFERENCES discount_tables (id) ON DELETE SET NULL,
    CONSTRAINT "FK_discount_approval_logs_sales_sale_id" FOREIGN KEY (sale_id) REFERENCES sales (id) ON DELETE SET NULL,
    CONSTRAINT "FK_discount_approval_logs_users_approved_by_user_id" FOREIGN KEY (approved_by_user_id) REFERENCES users (id) ON DELETE SET NULL,
    CONSTRAINT "FK_discount_approval_logs_users_requested_by_user_id" FOREIGN KEY (requested_by_user_id) REFERENCES users (id) ON DELETE SET NULL
);

CREATE INDEX ix_discount_approval_logs_approved_by ON discount_approval_logs (approved_by_user_id);

CREATE INDEX "IX_discount_approval_logs_discount_table_id" ON discount_approval_logs (discount_table_id);

CREATE INDEX "IX_discount_approval_logs_discount_table_rule_id" ON discount_approval_logs (discount_table_rule_id);

CREATE INDEX ix_discount_approval_logs_requested_by ON discount_approval_logs (requested_by_user_id);

CREATE INDEX ix_discount_approval_logs_sale_id ON discount_approval_logs (sale_id);

CREATE INDEX ix_discount_approval_logs_tenant_created ON discount_approval_logs (tenant_id, created_at);

CREATE INDEX ix_discount_approval_logs_tenant_deleted ON discount_approval_logs (tenant_id, deleted_at);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260512131640_AddDiscountApprovalLogs', '10.0.4');

COMMIT;

START TRANSACTION;
DROP TABLE IF EXISTS commissions CASCADE;

CREATE TABLE commissions (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    seller_profile_id uuid NOT NULL,
    sale_id uuid NOT NULL,
    sale_item_id uuid,
    product_id uuid,
    product_category_id uuid,
    product_brand_id uuid,
    base_amount numeric(18,2) NOT NULL,
    commission_percent numeric(5,2) NOT NULL,
    commission_amount numeric(18,2) NOT NULL,
    commission_type character varying(50) NOT NULL,
    status character varying(50) NOT NULL,
    goal_id uuid,
    goal_achieved_percent numeric(5,2),
    refunded_sale_id uuid,
    refunded_at timestamp with time zone,
    refund_reason character varying(500),
    blocked_reason character varying(500),
    blocked_at timestamp with time zone,
    paid_at timestamp with time zone,
    payment_transaction_id uuid,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone,
    deleted_at timestamp with time zone,
    tenant_id uuid NOT NULL,
    CONSTRAINT "PK_commissions" PRIMARY KEY (id),
    CONSTRAINT "FK_commissions_product_brands_product_brand_id" FOREIGN KEY (product_brand_id) REFERENCES product_brands (id) ON DELETE SET NULL,
    CONSTRAINT "FK_commissions_product_categories_product_category_id" FOREIGN KEY (product_category_id) REFERENCES product_categories (id) ON DELETE SET NULL,
    CONSTRAINT "FK_commissions_products_product_id" FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE SET NULL,
    CONSTRAINT "FK_commissions_sale_items_sale_item_id" FOREIGN KEY (sale_item_id) REFERENCES sale_items (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_commissions_sales_sale_id" FOREIGN KEY (sale_id) REFERENCES sales (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_commissions_seller_profiles_seller_profile_id" FOREIGN KEY (seller_profile_id) REFERENCES seller_profiles (id) ON DELETE RESTRICT
);

CREATE INDEX "IX_commissions_product_brand_id" ON commissions (product_brand_id);

CREATE INDEX "IX_commissions_product_category_id" ON commissions (product_category_id);

CREATE INDEX "IX_commissions_product_id" ON commissions (product_id);

CREATE INDEX ix_commissions_sale_id ON commissions (sale_id);

CREATE INDEX ix_commissions_sale_item_id ON commissions (sale_item_id);

CREATE INDEX "IX_commissions_seller_profile_id" ON commissions (seller_profile_id);

CREATE INDEX ix_commissions_status ON commissions (status);

CREATE INDEX ix_commissions_tenant_created ON commissions (tenant_id, created_at);

CREATE INDEX ix_commissions_tenant_deleted ON commissions (tenant_id, deleted_at);

CREATE INDEX ix_commissions_tenant_seller ON commissions (tenant_id, seller_profile_id);

CREATE INDEX ix_commissions_type ON commissions (commission_type);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260512144205_AddCommissions', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE commissions ALTER COLUMN status DROP NOT NULL;

ALTER TABLE commissions ALTER COLUMN commission_type DROP NOT NULL;

ALTER TABLE commissions ADD updated_by uuid;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260512145028_AddCommissionUpdatedBy', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS crm_automation_executions CASCADE;
DROP TABLE IF EXISTS crm_workflow_steps CASCADE;
DROP TABLE IF EXISTS crm_automations CASCADE;
DROP TABLE IF EXISTS crm_workflows CASCADE;
DROP TABLE IF EXISTS crm_message_templates CASCADE;
DROP TABLE IF EXISTS crm_customer_segments CASCADE;


CREATE TABLE crm_customer_segments (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    name character varying(200) NOT NULL,
    description character varying(500),
    criteria jsonb,
    customer_count integer NOT NULL DEFAULT 0,
    is_active boolean NOT NULL DEFAULT TRUE,
    is_dynamic boolean NOT NULL DEFAULT TRUE,
    last_calculated_at timestamp with time zone NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone,
    created_by uuid,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_crm_customer_segments" PRIMARY KEY (id)
);

CREATE TABLE crm_message_templates (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    name character varying(200) NOT NULL,
    description character varying(500),
    channel character varying(50) NOT NULL,
    subject character varying(200) NOT NULL,
    body text NOT NULL,
    is_active boolean NOT NULL DEFAULT TRUE,
    tags character varying(500),
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone,
    created_by uuid,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_crm_message_templates" PRIMARY KEY (id)
);

CREATE TABLE crm_workflows (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    name character varying(200) NOT NULL,
    description character varying(500),
    trigger_event character varying(100) NOT NULL,
    is_active boolean NOT NULL DEFAULT TRUE,
    priority integer NOT NULL DEFAULT 0,
    started_at timestamp with time zone,
    stopped_at timestamp with time zone,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone,
    created_by uuid,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_crm_workflows" PRIMARY KEY (id)
);

CREATE TABLE crm_automations (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    workflow_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    trigger_sale_id uuid,
    status character varying(50) NOT NULL DEFAULT 'pending',
    current_step_index integer NOT NULL DEFAULT 0,
    started_at timestamp with time zone,
    completed_at timestamp with time zone,
    failed_at timestamp with time zone,
    failure_reason character varying(500),
    retry_count integer NOT NULL DEFAULT 0,
    next_retry_at timestamp with time zone,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_crm_automations" PRIMARY KEY (id),
    CONSTRAINT "FK_crm_automations_crm_workflows_workflow_id" FOREIGN KEY (workflow_id) REFERENCES crm_workflows (id) ON DELETE CASCADE
);

CREATE TABLE crm_workflow_steps (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    workflow_id uuid NOT NULL,
    type character varying(50) NOT NULL,
    name character varying(200) NOT NULL,
    "order" integer NOT NULL,
    configuration jsonb,
    is_active boolean NOT NULL DEFAULT TRUE,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone,
    created_by uuid,
    updated_by uuid,
    deleted_at timestamp with time zone,
    next_step_id uuid,
    CONSTRAINT "PK_crm_workflow_steps" PRIMARY KEY (id),
    CONSTRAINT "FK_crm_workflow_steps_crm_workflow_steps_next_step_id" FOREIGN KEY (next_step_id) REFERENCES crm_workflow_steps (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_crm_workflow_steps_crm_workflows_workflow_id" FOREIGN KEY (workflow_id) REFERENCES crm_workflows (id) ON DELETE CASCADE
);

CREATE TABLE crm_automation_executions (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    automation_id uuid NOT NULL,
    workflow_step_id uuid NOT NULL,
    status character varying(50) NOT NULL DEFAULT 'pending',
    step_type character varying(50),
    input_data jsonb,
    output_data jsonb,
    error_message character varying(1000),
    started_at timestamp with time zone,
    completed_at timestamp with time zone,
    duration interval,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_crm_automation_executions" PRIMARY KEY (id),
    CONSTRAINT "FK_crm_automation_executions_crm_automations_automation_id" FOREIGN KEY (automation_id) REFERENCES crm_automations (id) ON DELETE CASCADE
);

CREATE INDEX "IX_crm_automation_executions_automation_id" ON crm_automation_executions (automation_id);

CREATE INDEX ix_crm_automation_executions_deleted_at ON crm_automation_executions (deleted_at);

CREATE INDEX ix_crm_automation_executions_tenant_automation_status ON crm_automation_executions (tenant_id, automation_id, status);

CREATE INDEX ix_crm_automation_executions_tenant_step_status ON crm_automation_executions (tenant_id, workflow_step_id, status);

CREATE INDEX ix_crm_automations_deleted_at ON crm_automations (deleted_at);

CREATE INDEX ix_crm_automations_tenant_customer_status ON crm_automations (tenant_id, customer_id, status);

CREATE INDEX ix_crm_automations_tenant_status_retry ON crm_automations (tenant_id, status, next_retry_at);

CREATE INDEX ix_crm_automations_tenant_workflow_status ON crm_automations (tenant_id, workflow_id, status);

CREATE INDEX "IX_crm_automations_workflow_id" ON crm_automations (workflow_id);

CREATE INDEX ix_crm_customer_segments_deleted_at ON crm_customer_segments (deleted_at);

CREATE INDEX ix_crm_customer_segments_tenant_active ON crm_customer_segments (tenant_id, is_active);

CREATE INDEX ix_crm_customer_segments_tenant_dynamic ON crm_customer_segments (tenant_id, is_dynamic);

CREATE INDEX ix_crm_message_templates_deleted_at ON crm_message_templates (deleted_at);

CREATE INDEX ix_crm_message_templates_tenant_channel_active ON crm_message_templates (tenant_id, channel, is_active);

CREATE INDEX ix_crm_message_templates_tenant_tags ON crm_message_templates (tenant_id, tags);

CREATE INDEX ix_crm_workflow_steps_deleted_at ON crm_workflow_steps (deleted_at);

CREATE INDEX "IX_crm_workflow_steps_next_step_id" ON crm_workflow_steps (next_step_id);

CREATE INDEX ix_crm_workflow_steps_tenant_workflow_active ON crm_workflow_steps (tenant_id, workflow_id, is_active);

CREATE INDEX ix_crm_workflow_steps_tenant_workflow_order ON crm_workflow_steps (tenant_id, workflow_id, "order");

CREATE INDEX "IX_crm_workflow_steps_workflow_id" ON crm_workflow_steps (workflow_id);

CREATE INDEX ix_crm_workflows_deleted_at ON crm_workflows (deleted_at);

CREATE INDEX ix_crm_workflows_tenant_priority_active ON crm_workflows (tenant_id, priority, is_active);

CREATE INDEX ix_crm_workflows_tenant_trigger_active ON crm_workflows (tenant_id, trigger_event, is_active);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260512182048_AddCrmWorkflows', '10.0.4');

COMMIT;

START TRANSACTION;
DROP TABLE IF EXISTS tenant_features CASCADE;

CREATE TABLE tenant_features (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    crm_ai_enabled boolean NOT NULL DEFAULT FALSE,
    crm_automation_enabled boolean NOT NULL DEFAULT FALSE,
    crm_whatsapp_enabled boolean NOT NULL DEFAULT FALSE,
    crm_agent_enabled boolean NOT NULL DEFAULT FALSE,
    allowed_start_time character varying(5),
    allowed_end_time character varying(5),
    allow_sunday boolean NOT NULL DEFAULT FALSE,
    allow_holidays boolean NOT NULL DEFAULT FALSE,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone,
    updated_by uuid,
    CONSTRAINT "PK_tenant_features" PRIMARY KEY (id),
    CONSTRAINT "FK_tenant_features_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE UNIQUE INDEX "IX_tenant_features_tenant_id" ON tenant_features (tenant_id);

CREATE INDEX "IX_tenant_features_tenant_id_crm_automation_enabled" ON tenant_features (tenant_id, crm_automation_enabled);

CREATE INDEX "IX_tenant_features_tenant_id_crm_whatsapp_enabled" ON tenant_features (tenant_id, crm_whatsapp_enabled);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260512195025_AddTenantFeatures', '10.0.4');

COMMIT;

START TRANSACTION;
DROP TABLE IF EXISTS customer_consent CASCADE;

CREATE TABLE customer_consent (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    accepts_whatsapp boolean NOT NULL DEFAULT FALSE,
    accepts_email boolean NOT NULL DEFAULT FALSE,
    accepts_sms boolean NOT NULL DEFAULT FALSE,
    accepts_marketing boolean NOT NULL DEFAULT FALSE,
    accepts_post_sale_transactional boolean NOT NULL DEFAULT FALSE,
    opt_out_general boolean NOT NULL DEFAULT FALSE,
    consent_source character varying(50) NOT NULL,
    consent_date timestamp with time zone NOT NULL,
    consent_ip_address character varying(45),
    consent_user_agent character varying(500),
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone,
    updated_by uuid,
    CONSTRAINT "PK_customer_consent" PRIMARY KEY (id),
    CONSTRAINT "FK_customer_consent_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE CASCADE,
    CONSTRAINT "FK_customer_consent_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE INDEX "IX_customer_consent_customer_id" ON customer_consent (customer_id);

CREATE INDEX "IX_customer_consent_tenant_id_accepts_marketing" ON customer_consent (tenant_id, accepts_marketing);

CREATE INDEX "IX_customer_consent_tenant_id_accepts_post_sale_transactional" ON customer_consent (tenant_id, accepts_post_sale_transactional);

CREATE UNIQUE INDEX "IX_customer_consent_tenant_id_customer_id" ON customer_consent (tenant_id, customer_id);

CREATE INDEX "IX_customer_consent_tenant_id_opt_out_general" ON customer_consent (tenant_id, opt_out_general);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260512195444_AddCustomerConsent', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE crm_automation_executions ADD block_reason character varying(100);

ALTER TABLE crm_automation_executions ADD error_details text;

ALTER TABLE crm_automation_executions ADD max_retries integer NOT NULL DEFAULT 3;

ALTER TABLE crm_automation_executions ADD next_retry_at timestamp with time zone;

ALTER TABLE crm_automation_executions ADD provider_used character varying(50);

ALTER TABLE crm_automation_executions ADD retry_count integer NOT NULL DEFAULT 0;

CREATE UNIQUE INDEX ux_crm_automations_tenant_customer_sale_workflow ON crm_automations (tenant_id, customer_id, trigger_sale_id, workflow_id) WHERE trigger_sale_id IS NOT NULL AND status != 'failed';

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260512200223_UpdateCrmAutomationExecutionRetryLogic', '10.0.4');

COMMIT;

START TRANSACTION;
DROP TABLE IF EXISTS crm_audit_logs CASCADE;

CREATE TABLE crm_audit_logs (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    automation_id uuid,
    workflow_id uuid,
    workflow_step_id uuid,
    customer_id uuid,
    trigger_sale_id uuid,
    action character varying(50) NOT NULL,
    channel character varying(20),
    provider character varying(50),
    block_reason character varying(100),
    error_message character varying(1000),
    error_details text,
    input_data jsonb,
    output_data jsonb,
    message_preview text,
    recipient character varying(255),
    actor_user_id uuid,
    ip_address character varying(45),
    user_agent character varying(500),
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    CONSTRAINT "PK_crm_audit_logs" PRIMARY KEY (id),
    CONSTRAINT "FK_crm_audit_logs_crm_automations_automation_id" FOREIGN KEY (automation_id) REFERENCES crm_automations (id) ON DELETE SET NULL,
    CONSTRAINT "FK_crm_audit_logs_crm_workflow_steps_workflow_step_id" FOREIGN KEY (workflow_step_id) REFERENCES crm_workflow_steps (id) ON DELETE SET NULL,
    CONSTRAINT "FK_crm_audit_logs_crm_workflows_workflow_id" FOREIGN KEY (workflow_id) REFERENCES crm_workflows (id) ON DELETE SET NULL
);

CREATE INDEX "IX_crm_audit_logs_automation_id" ON crm_audit_logs (automation_id);

CREATE INDEX ix_crm_audit_logs_block_reason ON crm_audit_logs (block_reason);

CREATE INDEX ix_crm_audit_logs_tenant_action_created ON crm_audit_logs (tenant_id, action, created_at);

CREATE INDEX ix_crm_audit_logs_tenant_automation_created ON crm_audit_logs (tenant_id, automation_id, created_at);

CREATE INDEX ix_crm_audit_logs_tenant_created ON crm_audit_logs (tenant_id, created_at);

CREATE INDEX ix_crm_audit_logs_tenant_customer_created ON crm_audit_logs (tenant_id, customer_id, created_at);

CREATE INDEX "IX_crm_audit_logs_workflow_id" ON crm_audit_logs (workflow_id);

CREATE INDEX "IX_crm_audit_logs_workflow_step_id" ON crm_audit_logs (workflow_step_id);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260512200556_AddCrmAuditLog', '10.0.4');

COMMIT;

START TRANSACTION;
DROP TABLE IF EXISTS crm_customer_scores CASCADE;

CREATE TABLE crm_customer_scores (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    recency_score numeric(5,2) NOT NULL,
    frequency_score numeric(5,2) NOT NULL,
    monetary_score numeric(5,2) NOT NULL,
    engagement_score numeric(5,2) NOT NULL,
    messages_sent integer NOT NULL,
    messages_responded integer NOT NULL,
    risk_score numeric(5,2) NOT NULL,
    risk_reason character varying(100),
    days_since_last_contact integer NOT NULL,
    repurchase_score numeric(5,2) NOT NULL,
    lifetime_value numeric(18,2) NOT NULL,
    average_ticket numeric(18,2) NOT NULL,
    purchase_count integer NOT NULL,
    total_spent numeric(18,2) NOT NULL,
    last_calculated_at timestamp with time zone NOT NULL DEFAULT (now()),
    last_purchase_at timestamp with time zone,
    last_contact_at timestamp with time zone,
    CONSTRAINT "PK_crm_customer_scores" PRIMARY KEY (id),
    CONSTRAINT "FK_crm_customer_scores_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE CASCADE
);

CREATE INDEX "IX_crm_customer_scores_customer_id" ON crm_customer_scores (customer_id);

CREATE INDEX ix_crm_customer_scores_tenant_calculated ON crm_customer_scores (tenant_id, last_calculated_at);

CREATE UNIQUE INDEX ix_crm_customer_scores_tenant_customer ON crm_customer_scores (tenant_id, customer_id);

CREATE INDEX ix_crm_customer_scores_tenant_ltv ON crm_customer_scores (tenant_id, lifetime_value);

CREATE INDEX ix_crm_customer_scores_tenant_repurchase ON crm_customer_scores (tenant_id, repurchase_score);

CREATE INDEX ix_crm_customer_scores_tenant_risk ON crm_customer_scores (tenant_id, risk_score);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260512203726_AddCrmCustomerScores', '10.0.4');

COMMIT;

START TRANSACTION;
DROP TABLE IF EXISTS crm_ai_insights CASCADE;

CREATE TABLE crm_ai_insights (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    category character varying(50) NOT NULL,
    title character varying(200) NOT NULL,
    description character varying(1000) NOT NULL,
    recommendation character varying(1000),
    data jsonb,
    impact_score numeric(5,2),
    affected_customers integer,
    potential_revenue numeric(18,2),
    status character varying(20) NOT NULL,
    is_actionable boolean NOT NULL,
    priority integer NOT NULL,
    generated_by character varying(50),
    generated_at timestamp with time zone NOT NULL DEFAULT (now()),
    reviewed_at timestamp with time zone,
    reviewed_by uuid,
    dismissed_at timestamp with time zone,
    dismissed_by uuid,
    CONSTRAINT "PK_crm_ai_insights" PRIMARY KEY (id)
);

CREATE INDEX ix_crm_ai_insights_actionable ON crm_ai_insights (is_actionable);

CREATE INDEX ix_crm_ai_insights_tenant_category ON crm_ai_insights (tenant_id, category);

CREATE INDEX ix_crm_ai_insights_tenant_generated ON crm_ai_insights (tenant_id, generated_at);

CREATE INDEX ix_crm_ai_insights_tenant_status_priority ON crm_ai_insights (tenant_id, status, priority);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260512205257_AddCrmAiInsights', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS crm_messages CASCADE;
DROP TABLE IF EXISTS crm_conversations CASCADE;


CREATE TABLE crm_conversations (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    channel character varying(50) NOT NULL,
    phone_number character varying(20) NOT NULL,
    status character varying(50) NOT NULL,
    priority character varying(50) NOT NULL,
    assigned_to_user_id uuid,
    last_message_id uuid,
    message_count integer NOT NULL,
    last_message_at timestamp with time zone NOT NULL,
    last_activity_at timestamp with time zone NOT NULL,
    classification character varying(50),
    estimated_value numeric(18,2),
    created_at timestamp with time zone NOT NULL,
    updated_at timestamp with time zone,
    closed_at timestamp with time zone,
    CONSTRAINT "PK_crm_conversations" PRIMARY KEY (id),
    CONSTRAINT "FK_crm_conversations_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_crm_conversations_users_assigned_to_user_id" FOREIGN KEY (assigned_to_user_id) REFERENCES users (id) ON DELETE SET NULL
);

CREATE TABLE crm_messages (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    conversation_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    direction character varying(50) NOT NULL,
    channel character varying(50) NOT NULL,
    content character varying(5000) NOT NULL,
    external_message_id character varying(255),
    status character varying(50) NOT NULL,
    error_message character varying(500),
    classification character varying(50),
    classification_confidence numeric(5,4),
    is_automated boolean NOT NULL,
    automation_id uuid,
    sent_by_user_id uuid,
    sent_at timestamp with time zone NOT NULL,
    delivered_at timestamp with time zone,
    read_at timestamp with time zone,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_crm_messages" PRIMARY KEY (id),
    CONSTRAINT "FK_crm_messages_crm_conversations_conversation_id" FOREIGN KEY (conversation_id) REFERENCES crm_conversations (id) ON DELETE CASCADE,
    CONSTRAINT "FK_crm_messages_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_crm_messages_users_sent_by_user_id" FOREIGN KEY (sent_by_user_id) REFERENCES users (id) ON DELETE SET NULL
);

CREATE INDEX "IX_crm_conversations_assigned_to_user_id" ON crm_conversations (assigned_to_user_id);

CREATE INDEX "IX_crm_conversations_customer_id" ON crm_conversations (customer_id);

CREATE INDEX ix_crm_conversations_tenant_customer ON crm_conversations (tenant_id, customer_id);

CREATE INDEX ix_crm_conversations_tenant_last_activity ON crm_conversations (tenant_id, last_activity_at);

CREATE INDEX ix_crm_conversations_tenant_phone ON crm_conversations (tenant_id, phone_number);

CREATE INDEX ix_crm_conversations_tenant_status ON crm_conversations (tenant_id, status);

CREATE INDEX "IX_crm_messages_conversation_id" ON crm_messages (conversation_id);

CREATE INDEX "IX_crm_messages_customer_id" ON crm_messages (customer_id);

CREATE INDEX "IX_crm_messages_sent_by_user_id" ON crm_messages (sent_by_user_id);

CREATE INDEX ix_crm_messages_tenant_conversation ON crm_messages (tenant_id, conversation_id);

CREATE INDEX ix_crm_messages_tenant_customer ON crm_messages (tenant_id, customer_id);

CREATE INDEX ix_crm_messages_tenant_external_id ON crm_messages (tenant_id, external_message_id);

CREATE INDEX ix_crm_messages_tenant_sent_at ON crm_messages (tenant_id, sent_at);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260513130538_AddCrmConversationsAndMessages', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS crm_campaign_targets CASCADE;
DROP TABLE IF EXISTS crm_campaign_executions CASCADE;
DROP TABLE IF EXISTS crm_campaigns CASCADE;


CREATE TABLE crm_campaigns (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    name character varying(255) NOT NULL,
    description character varying(1000),
    type character varying(50) NOT NULL,
    status character varying(50) NOT NULL,
    segment_id character varying(100),
    min_days_since_last_purchase integer,
    max_days_since_last_purchase integer,
    min_lifetime_value numeric,
    min_risk_score numeric,
    max_risk_score numeric,
    has_insurance character varying(10),
    start_date timestamp with time zone,
    end_date timestamp with time zone,
    max_daily_sends integer NOT NULL,
    cooldown_days_per_customer integer NOT NULL,
    requires_human_approval boolean NOT NULL,
    quiet_hour_start integer,
    quiet_hour_end integer,
    message_template character varying(5000) NOT NULL,
    channel character varying(50) NOT NULL,
    total_targets integer NOT NULL,
    sent_messages integer NOT NULL,
    delivered_messages integer NOT NULL,
    read_messages integer NOT NULL,
    generated_revenue numeric(18,2),
    created_at timestamp with time zone NOT NULL,
    updated_at timestamp with time zone,
    started_at timestamp with time zone,
    completed_at timestamp with time zone,
    CONSTRAINT "PK_crm_campaigns" PRIMARY KEY (id)
);

CREATE TABLE crm_campaign_executions (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    campaign_id uuid NOT NULL,
    status character varying(50) NOT NULL,
    total_targets integer NOT NULL,
    processed_targets integer NOT NULL,
    sent_messages integer NOT NULL,
    failed_messages integer NOT NULL,
    skipped_targets integer NOT NULL,
    started_at timestamp with time zone NOT NULL,
    completed_at timestamp with time zone,
    error_message character varying(1000),
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_crm_campaign_executions" PRIMARY KEY (id),
    CONSTRAINT "FK_crm_campaign_executions_crm_campaigns_campaign_id" FOREIGN KEY (campaign_id) REFERENCES crm_campaigns (id) ON DELETE CASCADE
);

CREATE TABLE crm_campaign_targets (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    campaign_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    status character varying(50) NOT NULL,
    skip_reason character varying(255),
    phone_number character varying(20) NOT NULL,
    message character varying(5000) NOT NULL,
    external_message_id character varying(255),
    sent_at timestamp with time zone,
    delivered_at timestamp with time zone,
    read_at timestamp with time zone,
    requires_human_approval boolean NOT NULL,
    assigned_to_user_id uuid,
    estimated_value numeric(18,2),
    actual_revenue numeric(18,2),
    retry_count integer NOT NULL,
    next_retry_at timestamp with time zone,
    created_at timestamp with time zone NOT NULL,
    updated_at timestamp with time zone,
    CONSTRAINT "PK_crm_campaign_targets" PRIMARY KEY (id),
    CONSTRAINT "FK_crm_campaign_targets_crm_campaigns_campaign_id" FOREIGN KEY (campaign_id) REFERENCES crm_campaigns (id) ON DELETE CASCADE,
    CONSTRAINT "FK_crm_campaign_targets_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_crm_campaign_targets_users_assigned_to_user_id" FOREIGN KEY (assigned_to_user_id) REFERENCES users (id) ON DELETE SET NULL
);

CREATE INDEX "IX_crm_campaign_executions_campaign_id" ON crm_campaign_executions (campaign_id);

CREATE INDEX ix_crm_campaign_executions_tenant_campaign ON crm_campaign_executions (tenant_id, campaign_id);

CREATE INDEX ix_crm_campaign_executions_tenant_started_at ON crm_campaign_executions (tenant_id, started_at);

CREATE INDEX ix_crm_campaign_executions_tenant_status ON crm_campaign_executions (tenant_id, status);

CREATE INDEX "IX_crm_campaign_targets_assigned_to_user_id" ON crm_campaign_targets (assigned_to_user_id);

CREATE INDEX "IX_crm_campaign_targets_campaign_id" ON crm_campaign_targets (campaign_id);

CREATE INDEX "IX_crm_campaign_targets_customer_id" ON crm_campaign_targets (customer_id);

CREATE INDEX ix_crm_campaign_targets_tenant_campaign ON crm_campaign_targets (tenant_id, campaign_id);

CREATE INDEX ix_crm_campaign_targets_tenant_customer ON crm_campaign_targets (tenant_id, customer_id);

CREATE INDEX ix_crm_campaign_targets_tenant_retry ON crm_campaign_targets (tenant_id, next_retry_at);

CREATE INDEX ix_crm_campaign_targets_tenant_status ON crm_campaign_targets (tenant_id, status);

CREATE INDEX ix_crm_campaigns_tenant_dates ON crm_campaigns (tenant_id, start_date, end_date);

CREATE INDEX ix_crm_campaigns_tenant_status ON crm_campaigns (tenant_id, status);

CREATE INDEX ix_crm_campaigns_tenant_type ON crm_campaigns (tenant_id, type);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260513141100_AddCrmCampaigns', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE crm_campaigns ADD use_nba_message boolean NOT NULL DEFAULT FALSE;

ALTER TABLE crm_campaign_targets ADD conversion_sale_id uuid;

ALTER TABLE crm_campaign_targets ADD conversion_source character varying(50);

ALTER TABLE crm_campaign_targets ADD converted_at timestamp with time zone;

ALTER TABLE crm_campaign_executions ADD conversion_rate numeric(5,4) NOT NULL DEFAULT 0.0;

ALTER TABLE crm_campaign_executions ADD converted_count integer NOT NULL DEFAULT 0;

ALTER TABLE crm_campaign_executions ADD total_revenue_generated numeric(18,2) NOT NULL DEFAULT 0.0;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260513144542_AddCrmRoiFields', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS crm_playbook_step_executions CASCADE;
DROP TABLE IF EXISTS crm_playbook_steps CASCADE;
DROP TABLE IF EXISTS crm_playbook_enrollments CASCADE;
DROP TABLE IF EXISTS crm_playbooks CASCADE;


CREATE TABLE crm_playbooks (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    name character varying(200) NOT NULL,
    description character varying(1000),
    trigger_condition character varying(100) NOT NULL,
    is_active boolean NOT NULL,
    priority integer NOT NULL,
    cooldown_days_per_customer integer NOT NULL,
    requires_human_approval boolean NOT NULL,
    quiet_hour_start integer,
    quiet_hour_end integer,
    pause_on_customer_response boolean NOT NULL,
    total_enrollments integer NOT NULL,
    completed_enrollments integer NOT NULL,
    generated_revenue numeric(18,2),
    created_at timestamp with time zone NOT NULL,
    updated_at timestamp with time zone,
    created_by uuid,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_crm_playbooks" PRIMARY KEY (id)
);

CREATE TABLE crm_playbook_enrollments (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    playbook_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    status character varying(50) NOT NULL,
    current_step_index integer NOT NULL,
    enrolled_at timestamp with time zone NOT NULL,
    started_at timestamp with time zone,
    completed_at timestamp with time zone,
    paused_at timestamp with time zone,
    cancelled_at timestamp with time zone,
    pause_reason character varying(500),
    failure_reason character varying(1000),
    customer_responded boolean NOT NULL,
    first_response_at timestamp with time zone,
    conversion_sale_id uuid,
    generated_revenue numeric(18,2),
    created_at timestamp with time zone NOT NULL,
    updated_at timestamp with time zone,
    CONSTRAINT "PK_crm_playbook_enrollments" PRIMARY KEY (id),
    CONSTRAINT "FK_crm_playbook_enrollments_crm_playbooks_playbook_id" FOREIGN KEY (playbook_id) REFERENCES crm_playbooks (id) ON DELETE CASCADE,
    CONSTRAINT "FK_crm_playbook_enrollments_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE CASCADE
);

CREATE TABLE crm_playbook_steps (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    playbook_id uuid NOT NULL,
    "order" integer NOT NULL,
    day_offset integer NOT NULL,
    type character varying(50) NOT NULL,
    name character varying(200) NOT NULL,
    description character varying(1000),
    message_template character varying(2000),
    use_nba_message boolean NOT NULL,
    channel character varying(50),
    requires_human_action boolean NOT NULL,
    assignment_instruction character varying(1000),
    condition_expression character varying(2000),
    is_active boolean NOT NULL,
    created_at timestamp with time zone NOT NULL,
    updated_at timestamp with time zone,
    created_by uuid,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_crm_playbook_steps" PRIMARY KEY (id),
    CONSTRAINT "FK_crm_playbook_steps_crm_playbooks_playbook_id" FOREIGN KEY (playbook_id) REFERENCES crm_playbooks (id) ON DELETE CASCADE
);

CREATE TABLE crm_playbook_step_executions (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    enrollment_id uuid NOT NULL,
    step_id uuid NOT NULL,
    status character varying(50) NOT NULL,
    message character varying(2000),
    phone_number character varying(50),
    external_message_id character varying(255),
    scheduled_at timestamp with time zone,
    sent_at timestamp with time zone,
    delivered_at timestamp with time zone,
    read_at timestamp with time zone,
    requires_human_action boolean NOT NULL,
    assigned_to_user_id uuid,
    assigned_at timestamp with time zone,
    conversion_sale_id uuid,
    generated_revenue numeric(18,2),
    created_at timestamp with time zone NOT NULL,
    updated_at timestamp with time zone,
    CONSTRAINT "PK_crm_playbook_step_executions" PRIMARY KEY (id),
    CONSTRAINT "FK_crm_playbook_step_executions_crm_playbook_enrollments_enrol~" FOREIGN KEY (enrollment_id) REFERENCES crm_playbook_enrollments (id) ON DELETE CASCADE,
    CONSTRAINT "FK_crm_playbook_step_executions_crm_playbook_steps_step_id" FOREIGN KEY (step_id) REFERENCES crm_playbook_steps (id) ON DELETE CASCADE,
    CONSTRAINT "FK_crm_playbook_step_executions_users_assigned_to_user_id" FOREIGN KEY (assigned_to_user_id) REFERENCES users (id) ON DELETE SET NULL
);

CREATE INDEX "IX_crm_playbook_enrollments_customer_id" ON crm_playbook_enrollments (customer_id);

CREATE INDEX "IX_crm_playbook_enrollments_playbook_id" ON crm_playbook_enrollments (playbook_id);

CREATE INDEX ix_crm_playbook_enrollments_tenant_customer ON crm_playbook_enrollments (tenant_id, customer_id);

CREATE INDEX ix_crm_playbook_enrollments_tenant_playbook ON crm_playbook_enrollments (tenant_id, playbook_id);

CREATE INDEX ix_crm_playbook_enrollments_tenant_status ON crm_playbook_enrollments (tenant_id, status);

CREATE UNIQUE INDEX ux_crm_playbook_enrollments_tenant_customer_playbook ON crm_playbook_enrollments (tenant_id, customer_id, playbook_id);

CREATE INDEX "IX_crm_playbook_step_executions_assigned_to_user_id" ON crm_playbook_step_executions (assigned_to_user_id);

CREATE INDEX "IX_crm_playbook_step_executions_enrollment_id" ON crm_playbook_step_executions (enrollment_id);

CREATE INDEX "IX_crm_playbook_step_executions_step_id" ON crm_playbook_step_executions (step_id);

CREATE INDEX ix_crm_playbook_step_executions_tenant_enrollment ON crm_playbook_step_executions (tenant_id, enrollment_id);

CREATE INDEX ix_crm_playbook_step_executions_tenant_status ON crm_playbook_step_executions (tenant_id, status);

CREATE INDEX ix_crm_playbook_step_executions_tenant_step ON crm_playbook_step_executions (tenant_id, step_id);

CREATE UNIQUE INDEX ux_crm_playbook_step_executions_tenant_enrollment_step ON crm_playbook_step_executions (tenant_id, enrollment_id, step_id);

CREATE INDEX "IX_crm_playbook_steps_playbook_id" ON crm_playbook_steps (playbook_id);

CREATE INDEX ix_crm_playbook_steps_tenant_playbook ON crm_playbook_steps (tenant_id, playbook_id);

CREATE INDEX ix_crm_playbook_steps_tenant_playbook_order ON crm_playbook_steps (tenant_id, playbook_id, "order");

CREATE INDEX ix_crm_playbooks_tenant_active ON crm_playbooks (tenant_id, is_active);

CREATE INDEX ix_crm_playbooks_trigger_condition ON crm_playbooks (trigger_condition);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260513171851_AddCrmPlaybooks', '10.0.4');

COMMIT;

START TRANSACTION;
DROP INDEX "IX_crm_campaign_targets_campaign_id";

ALTER TABLE crm_campaigns ADD idempotency_key text;

ALTER TABLE crm_campaign_targets ADD processing_at timestamp with time zone;

CREATE INDEX ix_crm_playbooks_tenant_created_at ON crm_playbooks (tenant_id, created_at);

CREATE INDEX ix_crm_conversations_tenant_created_at ON crm_conversations (tenant_id, created_at);

CREATE INDEX ix_crm_campaigns_tenant_created_at ON crm_campaigns (tenant_id, created_at);

CREATE UNIQUE INDEX ux_crm_campaign_targets_campaign_customer ON crm_campaign_targets (campaign_id, customer_id);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260514130528_AddCrmHardeningChanges', '10.0.4');

COMMIT;

START TRANSACTION;
UPDATE permissions SET resource = 'dashboard' WHERE code = 'dashboard.view'

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260525135139_UpdateDashboardPermissionResource', '10.0.4');

COMMIT;

START TRANSACTION;
UPDATE permissions SET resource = 'dashboard' WHERE code = 'dashboard.view'

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260525140050_UpdateDashboardPermissionResourceBack', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS customer_tag_links CASCADE;
DROP TABLE IF EXISTS customer_tags CASCADE;


CREATE TABLE customer_tags (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    name character varying(100) NOT NULL,
    color character varying(7) NOT NULL,
    description character varying(500),
    is_active boolean NOT NULL,
    "order" integer NOT NULL,
    created_by uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    updated_by uuid,
    updated_at timestamp with time zone,
    is_deleted boolean NOT NULL,
    deleted_at timestamp with time zone,
    deleted_by uuid,
    CONSTRAINT "PK_customer_tags" PRIMARY KEY (id)
);

CREATE TABLE customer_tag_links (
    customer_tags_id uuid NOT NULL,
    customers_id uuid NOT NULL,
    CONSTRAINT "PK_customer_tag_links" PRIMARY KEY (customer_tags_id, customers_id),
    CONSTRAINT "FK_customer_tag_links_customer_tags_customer_tags_id" FOREIGN KEY (customer_tags_id) REFERENCES customer_tags (id) ON DELETE CASCADE,
    CONSTRAINT "FK_customer_tag_links_customers_customers_id" FOREIGN KEY (customers_id) REFERENCES customers (id) ON DELETE CASCADE
);

CREATE INDEX "IX_customer_tag_links_customers_id" ON customer_tag_links (customers_id);

CREATE INDEX ix_customer_tags_tenant_name_deleted ON customer_tags (tenant_id, name, is_deleted);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260528204929_AddCustomerTags', '10.0.4');

COMMIT;

START TRANSACTION;
DROP TABLE IF EXISTS professions CASCADE;

CREATE TABLE professions (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    name character varying(100) NOT NULL,
    description character varying(500),
    is_active boolean NOT NULL,
    created_by uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    updated_by uuid,
    updated_at timestamp with time zone,
    is_deleted boolean NOT NULL,
    deleted_at timestamp with time zone,
    deleted_by uuid,
    CONSTRAINT "PK_professions" PRIMARY KEY (id)
);

CREATE INDEX ix_professions_tenant_name_deleted ON professions (tenant_id, name, is_deleted);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260529174814_AddProfessionsTable', '10.0.4');

COMMIT;

START TRANSACTION;
DROP TABLE IF EXISTS origins CASCADE;

CREATE TABLE origins (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    name character varying(100) NOT NULL,
    description character varying(500),
    is_active boolean NOT NULL,
    created_by uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    updated_by uuid,
    updated_at timestamp with time zone,
    is_deleted boolean NOT NULL,
    deleted_at timestamp with time zone,
    deleted_by uuid,
    CONSTRAINT "PK_origins" PRIMARY KEY (id)
);

CREATE INDEX ix_origins_tenant_name_deleted ON origins (tenant_id, name, is_deleted);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260529182736_AddOriginsTable', '10.0.4');

COMMIT;

START TRANSACTION;

                DROP INDEX IF EXISTS ix_customer_groups_tenant_active;
                DROP INDEX IF EXISTS ux_customer_groups_tenant_name_not_deleted;
            


                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'customer_group_discount_table_links') THEN
                        ALTER TABLE customer_group_discount_table_links DROP CONSTRAINT IF EXISTS fk_customer_group_discount_table_links_customer_groups_customer_group_id;
                    END IF;
                    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'customer_group_members') THEN
                        ALTER TABLE customer_group_members DROP CONSTRAINT IF EXISTS fk_customer_group_members_customer_groups_group_id;
                    END IF;
                END $$;
            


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
            


                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1 FROM information_schema.columns 
                        WHERE table_name = 'customer_groups' AND column_name = 'is_deleted'
                    ) THEN
                        ALTER TABLE customer_groups ADD COLUMN is_deleted boolean NOT NULL DEFAULT false;
                    END IF;
                END $$;
            


                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1 FROM information_schema.columns 
                        WHERE table_name = 'customer_groups' AND column_name = 'deleted_by'
                    ) THEN
                        ALTER TABLE customer_groups ADD COLUMN deleted_by uuid;
                    END IF;
                END $$;
            

ALTER TABLE customer_groups ALTER COLUMN updated_at DROP NOT NULL;
ALTER TABLE customer_groups ALTER COLUMN updated_at DROP DEFAULT;

ALTER TABLE customer_groups ALTER COLUMN name TYPE character varying(100);

ALTER TABLE customer_groups ALTER COLUMN description TYPE character varying(500);

UPDATE customer_groups SET created_by = '00000000-0000-0000-0000-000000000000' WHERE created_by IS NULL;
ALTER TABLE customer_groups ALTER COLUMN created_by SET NOT NULL;
ALTER TABLE customer_groups ALTER COLUMN created_by SET DEFAULT '00000000-0000-0000-0000-000000000000';

ALTER TABLE customer_groups ALTER COLUMN created_at DROP DEFAULT;

ALTER TABLE customer_groups ALTER COLUMN id DROP DEFAULT;

ALTER TABLE customer_groups ADD CONSTRAINT "PK_customer_groups" PRIMARY KEY (id);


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
            

CREATE INDEX ix_customer_groups_tenant_name_deleted ON customer_groups (tenant_id, name, is_deleted);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260529195003_UpdateCustomerGroupsSchema', '10.0.4');

COMMIT;

START TRANSACTION;
DROP TABLE IF EXISTS conventions CASCADE;

CREATE TABLE conventions (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    name character varying(100) NOT NULL,
    code character varying(50),
    description character varying(500),
    default_discount_percentage numeric(8,4),
    is_active boolean NOT NULL,
    created_by uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    updated_by uuid,
    updated_at timestamp with time zone,
    is_deleted boolean NOT NULL,
    deleted_at timestamp with time zone,
    deleted_by uuid,
    CONSTRAINT "PK_conventions" PRIMARY KEY (id)
);

CREATE INDEX ix_conventions_tenant_name_deleted ON conventions (tenant_id, name, is_deleted);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260601122416_AddConventionsTable', '10.0.4');

COMMIT;

START TRANSACTION;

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


INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260602125723_AddSaleIdempotencyV2', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE tenant_features ADD fiscal_enabled boolean NOT NULL DEFAULT FALSE;

ALTER TABLE tenant_features ADD fiscal_mode text;

ALTER TABLE tenant_features ADD fiscal_provider text;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260605131916_AddFiscalEnabledToTenantFeatures', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE sales ADD cancel_reason text;

ALTER TABLE sales ADD cancelled_at timestamp with time zone;

ALTER TABLE sales ADD cancelled_by uuid;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260605143347_AddSaleCancellationColumns', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE financial_receivables ADD installment_number integer;

ALTER TABLE financial_receivables ADD origin_id uuid;

ALTER TABLE financial_receivables ADD origin_type text;

ALTER TABLE financial_receivables ADD paid_amount numeric NOT NULL DEFAULT 0.0;

ALTER TABLE financial_receivables ADD payment_method text;

ALTER TABLE financial_receivables ADD remaining_amount numeric NOT NULL DEFAULT 0.0;

ALTER TABLE financial_receivables ADD sale_id uuid;

ALTER TABLE financial_receivables ADD total_installments integer;

CREATE INDEX "IX_financial_receivables_sale_id" ON financial_receivables (sale_id);

CREATE INDEX ix_financial_receivables_tenant_origin_id ON financial_receivables (tenant_id, origin_type, origin_id);

CREATE INDEX ix_financial_receivables_tenant_sale_id ON financial_receivables (tenant_id, sale_id);

ALTER TABLE financial_receivables ADD CONSTRAINT "FK_financial_receivables_sales_sale_id" FOREIGN KEY (sale_id) REFERENCES sales (id) ON DELETE CASCADE;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260622193921_AddSaleIdAndFinancialExtensions', '10.0.4');

COMMIT;

START TRANSACTION;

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
            

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260623135314_AddCustomerGroupMembersTable', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE customers ADD cpf_hash text;

ALTER TABLE customers ADD email_normalized_hash text;

ALTER TABLE customers ADD phone_normalized_hash text;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260624132020_AddCustomerEncryptionHashes', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE customers ADD anonymized_at timestamp with time zone;

ALTER TABLE customers ADD anonymized_by uuid;

ALTER TABLE customers ADD is_anonymized boolean NOT NULL DEFAULT FALSE;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260624134634_AddCustomerAnonymizationFields', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE customer_consent ADD change_reason text;

ALTER TABLE customer_consent ADD changed_by_user_id uuid;

ALTER TABLE customer_consent ADD consent_version text NOT NULL DEFAULT '';

ALTER TABLE customer_consent ADD ip_address text NOT NULL DEFAULT '';

ALTER TABLE customer_consent ADD revoked_at timestamp with time zone;

ALTER TABLE customer_consent ADD source_channel text NOT NULL DEFAULT '';

ALTER TABLE customer_consent ADD user_agent text NOT NULL DEFAULT '';

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260624135451_UpdateCustomerConsentLGPDFields', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE users ADD last_failed_login_at timestamp with time zone;

ALTER TABLE users ADD locked_until timestamp with time zone;

ALTER TABLE users ADD mfa_secret_encrypted text;

ALTER TABLE users ADD recovery_codes text;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260624141417_AddUserMfaAndLockoutFields', '10.0.4');

COMMIT;

START TRANSACTION;
DROP TABLE IF EXISTS backup_histories CASCADE;

CREATE TABLE backup_histories (
    id uuid NOT NULL,
    file_name text NOT NULL,
    storage_provider text NOT NULL,
    backup_type text NOT NULL,
    size_bytes bigint NOT NULL,
    sha256_checksum text NOT NULL,
    encrypted boolean NOT NULL,
    started_at timestamp with time zone NOT NULL,
    completed_at timestamp with time zone,
    status text NOT NULL,
    duration_ms bigint NOT NULL,
    created_by uuid,
    error_message text,
    retention_category text NOT NULL,
    CONSTRAINT "PK_backup_histories" PRIMARY KEY (id)
);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260624170519_AddBackupHistoryTable', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE financial_receivables ADD version integer NOT NULL DEFAULT 1;

ALTER TABLE cash_movements ADD category character varying(20) NOT NULL DEFAULT 'cash';

ALTER TABLE cash_movements ADD correlation_id uuid;

ALTER TABLE cash_movements ADD terminal_id uuid;

DROP TABLE IF EXISTS idempotency_records CASCADE;

CREATE TABLE idempotency_records (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    user_id uuid NOT NULL,
    idempotency_key character varying(100) NOT NULL,
    route character varying(250) NOT NULL,
    request_hash character varying(64) NOT NULL,
    response_payload text,
    response_status_code integer NOT NULL,
    status character varying(20) NOT NULL DEFAULT 'processing',
    created_at timestamp with time zone NOT NULL,
    expires_at timestamp with time zone NOT NULL,
    completed_at timestamp with time zone,
    locked_until timestamp with time zone NOT NULL,
    tenant_id uuid NOT NULL,
    CONSTRAINT "PK_idempotency_records" PRIMARY KEY (id)
);


DROP TABLE IF EXISTS receivable_payment_reversals CASCADE;
DROP TABLE IF EXISTS receivable_payment_allocations CASCADE;
DROP TABLE IF EXISTS receivable_payments CASCADE;


CREATE TABLE receivable_payments (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    payment_date timestamp with time zone NOT NULL,
    amount_paid numeric NOT NULL,
    payment_method character varying(50) NOT NULL,
    cash_session_id uuid,
    terminal_id uuid,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_receivable_payments" PRIMARY KEY (id),
    CONSTRAINT "FK_receivable_payments_cash_sessions_cash_session_id" FOREIGN KEY (cash_session_id) REFERENCES cash_sessions (id) ON DELETE SET NULL,
    CONSTRAINT "FK_receivable_payments_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE RESTRICT
);

CREATE TABLE receivable_payment_allocations (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    receivable_payment_id uuid NOT NULL,
    financial_receivable_id uuid NOT NULL,
    allocated_amount numeric NOT NULL,
    previous_remaining_amount numeric NOT NULL,
    new_remaining_amount numeric NOT NULL,
    tenant_id uuid NOT NULL,
    CONSTRAINT "PK_receivable_payment_allocations" PRIMARY KEY (id),
    CONSTRAINT "FK_receivable_payment_allocations_financial_receivables_financ~" FOREIGN KEY (financial_receivable_id) REFERENCES financial_receivables (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_receivable_payment_allocations_receivable_payments_receivab~" FOREIGN KEY (receivable_payment_id) REFERENCES receivable_payments (id) ON DELETE CASCADE
);

CREATE TABLE receivable_payment_reversals (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    receivable_payment_id uuid NOT NULL,
    reversal_date timestamp with time zone NOT NULL,
    reversed_amount numeric NOT NULL,
    reason character varying(500) NOT NULL,
    authorized_by_id uuid,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_receivable_payment_reversals" PRIMARY KEY (id),
    CONSTRAINT "FK_receivable_payment_reversals_receivable_payments_receivable~" FOREIGN KEY (receivable_payment_id) REFERENCES receivable_payments (id) ON DELETE RESTRICT
);

CREATE UNIQUE INDEX ux_idempotency_records_tenant_branch_route_key ON idempotency_records (tenant_id, branch_id, route, idempotency_key);

CREATE INDEX ix_receivable_payment_allocations_payment_id ON receivable_payment_allocations (receivable_payment_id);

CREATE INDEX ix_receivable_payment_allocations_receivable_id ON receivable_payment_allocations (financial_receivable_id);

CREATE INDEX ix_receivable_payment_allocations_tenant_id ON receivable_payment_allocations (tenant_id);

CREATE INDEX ix_receivable_payment_reversals_payment_id ON receivable_payment_reversals (receivable_payment_id);

CREATE INDEX ix_receivable_payment_reversals_tenant_id ON receivable_payment_reversals (tenant_id);

CREATE INDEX "IX_receivable_payments_cash_session_id" ON receivable_payments (cash_session_id);

CREATE INDEX "IX_receivable_payments_customer_id" ON receivable_payments (customer_id);

CREATE INDEX ix_receivable_payments_tenant_branch_id ON receivable_payments (tenant_id, branch_id);

CREATE INDEX ix_receivable_payments_tenant_customer_id ON receivable_payments (tenant_id, customer_id);

CREATE INDEX ix_receivable_payments_tenant_id ON receivable_payments (tenant_id);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260625132310_AddSprint1ReceivablesAndIdempotency', '10.0.4');

COMMIT;

START TRANSACTION;
DROP INDEX ix_fiscal_documents_tenant_branch_model_series_number;

DROP INDEX ix_fiscal_documents_tenant_branch_status;

DROP INDEX ux_fiscal_documents_tenant_access_key;

ALTER TABLE sales ADD fiscal_status text NOT NULL DEFAULT '';

ALTER TABLE fiscal_documents ADD authorized_by_id uuid;

ALTER TABLE fiscal_documents ADD cancellation_reason character varying(256);

ALTER TABLE fiscal_documents ADD correlation_id uuid;

ALTER TABLE fiscal_documents ADD danfe_content bytea;

ALTER TABLE fiscal_documents ADD idempotency_key character varying(128);

ALTER TABLE fiscal_documents ADD last_error text;

ALTER TABLE fiscal_documents ADD last_transmission_attempt_at timestamp with time zone;

ALTER TABLE fiscal_documents ADD max_retries integer NOT NULL DEFAULT 0;

ALTER TABLE fiscal_documents ADD next_retry_at timestamp with time zone;

ALTER TABLE fiscal_documents ADD provider_name character varying(64);

ALTER TABLE fiscal_documents ADD terminal_id uuid;

ALTER TABLE fiscal_documents ADD transmission_attempts integer NOT NULL DEFAULT 0;

ALTER TABLE fiscal_documents ADD xml_content text;

DROP TABLE IF EXISTS fiscal_transmission_logs CASCADE;

CREATE TABLE fiscal_transmission_logs (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    fiscal_document_id uuid NOT NULL,
    attempt_number integer NOT NULL,
    status_before character varying(32) NOT NULL,
    status_after character varying(32) NOT NULL,
    request_payload text,
    response_payload text,
    error_message text,
    duration_ms integer NOT NULL,
    provider_name character varying(64) NOT NULL,
    correlation_id uuid,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_fiscal_transmission_logs" PRIMARY KEY (id),
    CONSTRAINT fk_fiscal_transmission_logs_fiscal_documents_doc_id FOREIGN KEY (fiscal_document_id) REFERENCES fiscal_documents (id) ON DELETE CASCADE
);

CREATE UNIQUE INDEX ux_fiscal_documents_tenant_branch_idempotency ON fiscal_documents (tenant_id, branch_id, idempotency_key) WHERE "idempotency_key" IS NOT NULL AND "deleted_at" IS NULL;

CREATE UNIQUE INDEX ux_fiscal_documents_tenant_branch_sale ON fiscal_documents (tenant_id, branch_id, sale_id) WHERE "sale_id" IS NOT NULL AND "deleted_at" IS NULL;

CREATE INDEX "IX_fiscal_transmission_logs_fiscal_document_id" ON fiscal_transmission_logs (fiscal_document_id);

CREATE INDEX ix_fiscal_transmission_logs_tenant_branch_doc ON fiscal_transmission_logs (tenant_id, branch_id, fiscal_document_id);

CREATE INDEX ix_fiscal_transmission_logs_tenant_id ON fiscal_transmission_logs (tenant_id);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260625180813_AddSprint2SimulatedFiscalSchema', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE suppliers DROP COLUMN contact;

ALTER TABLE laboratories DROP COLUMN contact;

ALTER TABLE suppliers ALTER COLUMN address TYPE character varying(250);

ALTER TABLE suppliers ADD active boolean NOT NULL DEFAULT FALSE;

ALTER TABLE suppliers ADD contact_name text;

ALTER TABLE suppliers ADD email text;

ALTER TABLE suppliers ADD phone text;

ALTER TABLE suppliers ADD state_registration text;

ALTER TABLE suppliers ADD supplier_type text;

ALTER TABLE products ADD product_type text NOT NULL DEFAULT 'accessory';

UPDATE products SET product_type = 'accessory' WHERE product_type IS NULL OR product_type = '';

ALTER TABLE laboratories ALTER COLUMN address TYPE character varying(250);

ALTER TABLE laboratories ADD active boolean NOT NULL DEFAULT FALSE;

ALTER TABLE laboratories ADD city text;

ALTER TABLE laboratories ADD contact_name text;

ALTER TABLE laboratories ADD default_deadline_days integer NOT NULL DEFAULT 0;

ALTER TABLE laboratories ADD document text;

ALTER TABLE laboratories ADD email text;

ALTER TABLE laboratories ADD phone text;

ALTER TABLE laboratories ADD state text;

ALTER TABLE laboratories ADD whatsapp text;


DROP TABLE IF EXISTS optical_work_order_status_histories CASCADE;
DROP TABLE IF EXISTS optical_work_order_items CASCADE;
DROP TABLE IF EXISTS contact_lenses CASCADE;
DROP TABLE IF EXISTS frames CASCADE;
DROP TABLE IF EXISTS lenses CASCADE;
DROP TABLE IF EXISTS prescriptions CASCADE;
DROP TABLE IF EXISTS optical_work_orders CASCADE;


CREATE TABLE frames (
    product_id uuid NOT NULL,
    model text NOT NULL,
    color text,
    material text,
    gender text,
    shape text,
    bridge integer,
    temple integer,
    eye_size integer,
    manufacturer_code text,
    internal_code text,
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_frames" PRIMARY KEY (product_id),
    CONSTRAINT "FK_frames_products_product_id" FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE CASCADE
);

CREATE TABLE lenses (
    product_id uuid NOT NULL,
    manufacturer text NOT NULL,
    line text,
    lens_type text,
    index numeric,
    material text,
    blue_light boolean NOT NULL,
    photosensitive boolean NOT NULL,
    polarized boolean NOT NULL,
    anti_reflective boolean NOT NULL,
    warranty_months integer,
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_lenses" PRIMARY KEY (product_id),
    CONSTRAINT "FK_lenses_products_product_id" FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE CASCADE
);

CREATE TABLE prescriptions (
    id uuid NOT NULL,
    customer_id uuid NOT NULL,
    doctor_id uuid NOT NULL,
    exam_date timestamp with time zone NOT NULL,
    expiry_date timestamp with time zone,
    od_spherical numeric,
    od_cylinder numeric,
    od_axis integer,
    od_addition numeric,
    od_prism numeric,
    oe_spherical numeric,
    oe_cylinder numeric,
    oe_axis integer,
    oe_addition numeric,
    oe_prism numeric,
    dnp_od numeric,
    dnp_oe numeric,
    height_od numeric,
    height_oe numeric,
    notes text,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_prescriptions" PRIMARY KEY (id),
    CONSTRAINT "FK_prescriptions_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE CASCADE,
    CONSTRAINT "FK_prescriptions_doctors_doctor_id" FOREIGN KEY (doctor_id) REFERENCES doctors (id) ON DELETE CASCADE
);

CREATE TABLE optical_work_orders (
    id uuid NOT NULL,
    sale_id uuid,
    prescription_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    status text NOT NULL,
    notes text,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_optical_work_orders" PRIMARY KEY (id),
    CONSTRAINT "FK_optical_work_orders_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE CASCADE,
    CONSTRAINT "FK_optical_work_orders_prescriptions_prescription_id" FOREIGN KEY (prescription_id) REFERENCES prescriptions (id) ON DELETE CASCADE,
    CONSTRAINT "FK_optical_work_orders_sales_sale_id" FOREIGN KEY (sale_id) REFERENCES sales (id)
);

CREATE TABLE optical_work_order_items (
    id uuid NOT NULL,
    optical_work_order_id uuid NOT NULL,
    product_id uuid,
    description text NOT NULL,
    quantity numeric NOT NULL,
    unit_price numeric NOT NULL,
    item_type text NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_optical_work_order_items" PRIMARY KEY (id),
    CONSTRAINT "FK_optical_work_order_items_optical_work_orders_optical_work_o~" FOREIGN KEY (optical_work_order_id) REFERENCES optical_work_orders (id) ON DELETE CASCADE,
    CONSTRAINT "FK_optical_work_order_items_products_product_id" FOREIGN KEY (product_id) REFERENCES products (id)
);

CREATE TABLE optical_work_order_status_histories (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    optical_work_order_id uuid NOT NULL,
    previous_status text,
    new_status text NOT NULL,
    changed_by uuid NOT NULL,
    changed_at timestamp with time zone NOT NULL,
    reason text,
    notes text,
    CONSTRAINT "PK_optical_work_order_status_histories" PRIMARY KEY (id),
    CONSTRAINT "FK_optical_work_order_status_histories_optical_work_orders_opt~" FOREIGN KEY (optical_work_order_id) REFERENCES optical_work_orders (id) ON DELETE CASCADE
);

CREATE UNIQUE INDEX "IX_products_tenant_id_sku" ON products (tenant_id, sku);

ALTER TABLE products ADD CONSTRAINT "CK_Product_ProductType" CHECK (product_type IN ('frame', 'lens', 'contact_lens', 'accessory', 'service', 'assembled_glasses'));

CREATE INDEX "IX_frames_tenant_id_manufacturer_code" ON frames (tenant_id, manufacturer_code);

CREATE INDEX "IX_optical_work_order_items_optical_work_order_id" ON optical_work_order_items (optical_work_order_id);

CREATE INDEX "IX_optical_work_order_items_product_id" ON optical_work_order_items (product_id);

CREATE INDEX "IX_optical_work_order_status_histories_optical_work_order_id" ON optical_work_order_status_histories (optical_work_order_id);

CREATE INDEX "IX_optical_work_orders_customer_id" ON optical_work_orders (customer_id);

CREATE INDEX "IX_optical_work_orders_prescription_id" ON optical_work_orders (prescription_id);

CREATE INDEX "IX_optical_work_orders_sale_id" ON optical_work_orders (sale_id);

CREATE INDEX "IX_prescriptions_customer_id" ON prescriptions (customer_id);

CREATE INDEX "IX_prescriptions_doctor_id" ON prescriptions (doctor_id);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260626173742_AddSprint30AOpticalCatalogAndPrescriptions', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS stock_import_discrepancies CASCADE;
DROP TABLE IF EXISTS supplier_invoices CASCADE;
DROP TABLE IF EXISTS purchase_order_items CASCADE;
DROP TABLE IF EXISTS purchase_orders CASCADE;


CREATE TABLE purchase_orders (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    supplier_id uuid NOT NULL,
    status character varying(50) NOT NULL,
    total_amount numeric(18,2) NOT NULL,
    notes text,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_purchase_orders" PRIMARY KEY (id),
    CONSTRAINT "FK_purchase_orders_suppliers_supplier_id" FOREIGN KEY (supplier_id) REFERENCES suppliers (id) ON DELETE RESTRICT
);

CREATE TABLE purchase_order_items (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    purchase_order_id uuid NOT NULL,
    product_id uuid,
    description character varying(250) NOT NULL,
    quantity_ordered numeric(18,4) NOT NULL,
    quantity_received numeric(18,4) NOT NULL,
    unit_cost numeric(18,2) NOT NULL,
    total_cost numeric(18,2) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_purchase_order_items" PRIMARY KEY (id),
    CONSTRAINT "FK_purchase_order_items_products_product_id" FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_purchase_order_items_purchase_orders_purchase_order_id" FOREIGN KEY (purchase_order_id) REFERENCES purchase_orders (id) ON DELETE CASCADE
);

CREATE TABLE supplier_invoices (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    supplier_id uuid NOT NULL,
    purchase_order_id uuid,
    invoice_number character varying(50) NOT NULL,
    access_key character varying(44) NOT NULL,
    issue_date timestamp with time zone NOT NULL,
    total_amount numeric(18,2) NOT NULL,
    xml_content text NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_supplier_invoices" PRIMARY KEY (id),
    CONSTRAINT "CK_SupplierInvoice_AccessKey_Length" CHECK (length(access_key) = 44),
    CONSTRAINT "FK_supplier_invoices_purchase_orders_purchase_order_id" FOREIGN KEY (purchase_order_id) REFERENCES purchase_orders (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_supplier_invoices_suppliers_supplier_id" FOREIGN KEY (supplier_id) REFERENCES suppliers (id) ON DELETE RESTRICT
);

CREATE TABLE stock_import_discrepancies (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    supplier_invoice_id uuid,
    purchase_order_item_id uuid,
    product_id uuid,
    type character varying(50) NOT NULL,
    expected_value character varying(250) NOT NULL,
    received_value character varying(250) NOT NULL,
    description character varying(500) NOT NULL,
    resolved boolean NOT NULL,
    resolved_by uuid,
    resolved_at timestamp with time zone,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_stock_import_discrepancies" PRIMARY KEY (id),
    CONSTRAINT "FK_stock_import_discrepancies_products_product_id" FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_stock_import_discrepancies_supplier_invoices_supplier_invoi~" FOREIGN KEY (supplier_invoice_id) REFERENCES supplier_invoices (id) ON DELETE CASCADE
);

CREATE INDEX "IX_purchase_order_items_product_id" ON purchase_order_items (product_id);

CREATE INDEX "IX_purchase_order_items_purchase_order_id" ON purchase_order_items (purchase_order_id);

CREATE INDEX ix_purchase_order_items_tenant_id ON purchase_order_items (tenant_id);

CREATE INDEX "IX_purchase_orders_supplier_id" ON purchase_orders (supplier_id);

CREATE INDEX ix_purchase_orders_tenant_branch ON purchase_orders (tenant_id, branch_id);

CREATE INDEX ix_purchase_orders_tenant_id ON purchase_orders (tenant_id);

CREATE INDEX "IX_stock_import_discrepancies_product_id" ON stock_import_discrepancies (product_id);

CREATE INDEX "IX_stock_import_discrepancies_supplier_invoice_id" ON stock_import_discrepancies (supplier_invoice_id);

CREATE INDEX ix_stock_import_discrepancies_tenant_branch ON stock_import_discrepancies (tenant_id, branch_id);

CREATE INDEX ix_stock_import_discrepancies_tenant_id ON stock_import_discrepancies (tenant_id);

CREATE INDEX "IX_supplier_invoices_purchase_order_id" ON supplier_invoices (purchase_order_id);

CREATE INDEX "IX_supplier_invoices_supplier_id" ON supplier_invoices (supplier_id);

CREATE UNIQUE INDEX ux_supplier_invoices_tenant_branch_access_key ON supplier_invoices (tenant_id, branch_id, access_key);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260626180854_AddSprint30BPurchaseAndStockImport', '10.0.4');

COMMIT;

START TRANSACTION;
DROP TABLE IF EXISTS optical_work_order_timelines CASCADE;

ALTER TABLE optical_work_orders ADD actual_delivery_date timestamp with time zone;

ALTER TABLE optical_work_orders ADD expected_delivery_date timestamp with time zone;

ALTER TABLE optical_work_orders ADD laboratory_id uuid;

ALTER TABLE optical_work_orders ADD promised_date timestamp with time zone;

ALTER TABLE optical_work_orders ADD received_from_lab_at timestamp with time zone;

ALTER TABLE optical_work_orders ADD sent_to_lab_at timestamp with time zone;

ALTER TABLE laboratories ADD branch_id uuid;

CREATE TABLE optical_work_order_timelines (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    optical_work_order_id uuid NOT NULL,
    event_type text NOT NULL,
    previous_status text,
    new_status text,
    description text NOT NULL,
    user_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    metadata_json text,
    CONSTRAINT "PK_optical_work_order_timelines" PRIMARY KEY (id),
    CONSTRAINT "FK_optical_work_order_timelines_optical_work_orders_optical_wo~" FOREIGN KEY (optical_work_order_id) REFERENCES optical_work_orders (id) ON DELETE CASCADE
);

CREATE INDEX "IX_optical_work_orders_laboratory_id" ON optical_work_orders (laboratory_id);

CREATE INDEX ix_laboratories_branch_id ON laboratories (branch_id);

CREATE INDEX "IX_optical_work_order_timelines_branch_id" ON optical_work_order_timelines (branch_id);

CREATE INDEX "IX_optical_work_order_timelines_optical_work_order_id" ON optical_work_order_timelines (optical_work_order_id);

CREATE INDEX "IX_optical_work_order_timelines_tenant_id" ON optical_work_order_timelines (tenant_id);

ALTER TABLE optical_work_orders ADD CONSTRAINT "FK_optical_work_orders_laboratories_laboratory_id" FOREIGN KEY (laboratory_id) REFERENCES laboratories (id);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260626183742_AddSprint40AWorkOrderWorkflow', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE optical_work_orders ADD assembled_at timestamp with time zone;

ALTER TABLE optical_work_orders ADD assembled_product_id uuid;

CREATE INDEX "IX_optical_work_orders_assembled_product_id" ON optical_work_orders (assembled_product_id);

ALTER TABLE optical_work_orders ADD CONSTRAINT "FK_optical_work_orders_products_assembled_product_id" FOREIGN KEY (assembled_product_id) REFERENCES products (id);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260626185033_AddSprint40BWorkOrderProductionAndStock', '10.0.4');

COMMIT;

START TRANSACTION;
DROP INDEX "IX_customer_consent_tenant_id_accepts_marketing";

DROP INDEX "IX_customer_consent_tenant_id_accepts_post_sale_transactional";

DROP INDEX "IX_customer_consent_tenant_id_customer_id";

DROP INDEX "IX_customer_consent_tenant_id_opt_out_general";

ALTER TABLE customer_consent DROP COLUMN accepts_email;

ALTER TABLE customer_consent DROP COLUMN accepts_marketing;

ALTER TABLE customer_consent DROP COLUMN accepts_post_sale_transactional;

ALTER TABLE customer_consent DROP COLUMN accepts_sms;

ALTER TABLE customer_consent DROP COLUMN accepts_whatsapp;

ALTER TABLE customer_consent DROP COLUMN change_reason;

ALTER TABLE customer_consent DROP COLUMN changed_by_user_id;

ALTER TABLE customer_consent DROP COLUMN consent_version;

ALTER TABLE customer_consent DROP COLUMN ip_address;

ALTER TABLE customer_consent DROP COLUMN opt_out_general;

ALTER TABLE customer_consent DROP COLUMN source_channel;

ALTER TABLE customer_consent DROP COLUMN updated_at;

ALTER TABLE customer_consent DROP COLUMN updated_by;

ALTER TABLE customer_consent DROP COLUMN user_agent;

ALTER TABLE customer_consent RENAME COLUMN consent_date TO accepted_at;

ALTER TABLE tenants ADD pilot_tenant_status text NOT NULL DEFAULT '';

ALTER TABLE tenant_features ADD allow_delivery_with_debt boolean NOT NULL DEFAULT FALSE;

ALTER TABLE subscription_invoices ADD billing_cycle character varying(50) NOT NULL DEFAULT '';

ALTER TABLE subscription_invoices ADD cancelled_at timestamp with time zone;

ALTER TABLE subscription_invoices ADD external_invoice_id character varying(100);

ALTER TABLE subscription_invoices ADD grace_period_end timestamp with time zone;

ALTER TABLE subscription_invoices ADD invoice_number character varying(50) NOT NULL DEFAULT '';

ALTER TABLE subscription_invoices ADD last_notification_sent_at timestamp with time zone;

ALTER TABLE subscription_invoices ADD payment_link text;

ALTER TABLE subscription_invoices ADD payment_provider character varying(50);

ALTER TABLE subscription_invoices ADD pix_qr_code text;

ALTER TABLE optical_work_orders ADD branch_id uuid;

ALTER TABLE optical_work_orders ADD customer_signature_url text;

ALTER TABLE optical_work_orders ADD delivered_at timestamp with time zone;

ALTER TABLE optical_work_orders ADD delivered_by uuid;

ALTER TABLE optical_work_orders ADD delivery_document text;

ALTER TABLE optical_work_orders ADD delivery_notes text;

ALTER TABLE optical_work_orders ADD delivery_recipient_name text;

ALTER TABLE optical_work_orders ADD quality_checked_at timestamp with time zone;

ALTER TABLE optical_work_orders ADD quality_checked_by uuid;

ALTER TABLE optical_work_orders ADD quality_notes text;

ALTER TABLE optical_work_orders ADD quality_status text;

ALTER TABLE optical_work_orders ADD tracking_code text NOT NULL DEFAULT '';

ALTER TABLE optical_work_order_timelines ADD created_by uuid;

ALTER TABLE optical_work_order_timelines ADD deleted_at timestamp with time zone;

ALTER TABLE optical_work_order_timelines ADD updated_at timestamp with time zone NOT NULL DEFAULT TIMESTAMPTZ '-infinity';

ALTER TABLE optical_work_order_timelines ADD updated_by uuid;

ALTER TABLE customer_consent ADD consent_type integer NOT NULL DEFAULT 0;

ALTER TABLE branches ADD appointment_slot_minutes integer NOT NULL DEFAULT 0;

ALTER TABLE branches ADD max_appointments_per_slot integer NOT NULL DEFAULT 0;

ALTER TABLE branches ADD min_reschedule_hours integer NOT NULL DEFAULT 0;


DROP TABLE IF EXISTS webhook_subscriptions CASCADE;
DROP TABLE IF EXISTS tenant_subscriptions CASCADE;
DROP TABLE IF EXISTS subscription_add_ons CASCADE;
DROP TABLE IF EXISTS partner_representatives CASCADE;
DROP TABLE IF EXISTS customer_portal_accounts CASCADE;
DROP TABLE IF EXISTS communication_messages CASCADE;
DROP TABLE IF EXISTS internal_admin_users CASCADE;
DROP TABLE IF EXISTS marketplace_apps CASCADE;
DROP TABLE IF EXISTS customer_support_conversations CASCADE;
DROP TABLE IF EXISTS webhook_delivery_logs CASCADE;
DROP TABLE IF EXISTS warranty_certificates CASCADE;
DROP TABLE IF EXISTS tenant_subscription_add_ons CASCADE;
DROP TABLE IF EXISTS tenant_communication_settings CASCADE;
DROP TABLE IF EXISTS system_metric_logs CASCADE;
DROP TABLE IF EXISTS security_settings CASCADE;
DROP TABLE IF EXISTS security_audit_events CASCADE;
DROP TABLE IF EXISTS representative_commission_logs CASCADE;
DROP TABLE IF EXISTS push_subscriptions CASCADE;
DROP TABLE IF EXISTS provider_health_statuses CASCADE;
DROP TABLE IF EXISTS pilot_feature_flags CASCADE;
DROP TABLE IF EXISTS observability_settings CASCADE;
DROP TABLE IF EXISTS message_analytics CASCADE;
DROP TABLE IF EXISTS marketplace_catalog_items CASCADE;
DROP TABLE IF EXISTS link_trackings CASCADE;
DROP TABLE IF EXISTS internal_admin_user_permissions CASCADE;
DROP TABLE IF EXISTS internal_admin_roles CASCADE;
DROP TABLE IF EXISTS internal_admin_permissions CASCADE;
DROP TABLE IF EXISTS internal_admin_audit_logs CASCADE;
DROP TABLE IF EXISTS installed_marketplace_apps CASCADE;
DROP TABLE IF EXISTS download_audit_logs CASCADE;
DROP TABLE IF EXISTS customer_support_messages CASCADE;
DROP TABLE IF EXISTS customer_portal_refresh_tokens CASCADE;
DROP TABLE IF EXISTS customer_dependents CASCADE;
DROP TABLE IF EXISTS customer_appointments CASCADE;
DROP TABLE IF EXISTS communication_templates CASCADE;
DROP TABLE IF EXISTS communication_preferences CASCADE;
DROP TABLE IF EXISTS communication_outbox_events CASCADE;
DROP TABLE IF EXISTS communication_dead_letters CASCADE;
DROP TABLE IF EXISTS chaos_simulation_logs CASCADE;
DROP TABLE IF EXISTS campaign_approvals CASCADE;
DROP TABLE IF EXISTS api_keys CASCADE;
DROP TABLE IF EXISTS system_audit_logs CASCADE;
DROP TABLE IF EXISTS partner_commissions CASCADE;
DROP TABLE IF EXISTS partner_optins CASCADE;
DROP TABLE IF EXISTS trust_account_transactions CASCADE;
DROP TABLE IF EXISTS system_alerts CASCADE;
DROP TABLE IF EXISTS tenant_lifecycle_events CASCADE;
DROP TABLE IF EXISTS billing_plans CASCADE;
DROP TABLE IF EXISTS webhook_delivery_attempts CASCADE;
DROP TABLE IF EXISTS system_incidents CASCADE;
DROP TABLE IF EXISTS support_tickets CASCADE;
DROP TABLE IF EXISTS platform_security_events CASCADE;
DROP TABLE IF EXISTS platform_health_metrics CASCADE;
DROP TABLE IF EXISTS onboarding_funnel_steps CASCADE;
DROP TABLE IF EXISTS feature_flag_audit_logs CASCADE;
DROP TABLE IF EXISTS feature_flags CASCADE;
DROP TABLE IF EXISTS developer_apps CASCADE;
DROP TABLE IF EXISTS developer_accounts CASCADE;
DROP TABLE IF EXISTS internal_admins CASCADE;
DROP TABLE IF EXISTS optin_history CASCADE;
DROP TABLE IF EXISTS message_templates CASCADE;
DROP TABLE IF EXISTS communication_consents CASCADE;
DROP TABLE IF EXISTS subscription_plans CASCADE;


CREATE TABLE api_keys (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    name character varying(100) NOT NULL,
    key_hash text NOT NULL,
    scopes text NOT NULL,
    is_active boolean NOT NULL,
    created_at timestamp with time zone NOT NULL,
    expires_at timestamp with time zone,
    last_used_at timestamp with time zone,
    last_used_ip character varying(45),
    revoked_at timestamp with time zone,
    created_by_user_id uuid,
    CONSTRAINT "PK_api_keys" PRIMARY KEY (id),
    CONSTRAINT "FK_api_keys_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE campaign_approvals (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    campaign_name character varying(150) NOT NULL,
    created_by uuid NOT NULL,
    approved_by uuid,
    approved_at timestamp with time zone,
    status character varying(20) NOT NULL,
    rejection_reason text,
    CONSTRAINT "PK_campaign_approvals" PRIMARY KEY (id),
    CONSTRAINT "FK_campaign_approvals_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE chaos_simulation_logs (
    id uuid NOT NULL,
    simulated_component character varying(100) NOT NULL,
    status character varying(50) NOT NULL,
    duration_ms bigint NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_chaos_simulation_logs" PRIMARY KEY (id)
);

CREATE TABLE communication_messages (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    channel character varying(20) NOT NULL,
    recipient character varying(150) NOT NULL,
    event_type character varying(100) NOT NULL,
    status character varying(20) NOT NULL,
    provider_message_id text,
    scheduled_at timestamp with time zone,
    sent_at timestamp with time zone,
    delivered_at timestamp with time zone,
    failed_at timestamp with time zone,
    error_message text,
    retries integer NOT NULL,
    payload_json text NOT NULL,
    created_at timestamp with time zone NOT NULL,
    correlation_id uuid,
    parent_message_id uuid,
    priority character varying(20) NOT NULL,
    next_retry_at timestamp with time zone,
    last_attempt_at timestamp with time zone,
    provider_response_json text,
    CONSTRAINT "PK_communication_messages" PRIMARY KEY (id),
    CONSTRAINT "FK_communication_messages_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE CASCADE,
    CONSTRAINT "FK_communication_messages_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE communication_outbox_events (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    event_type character varying(100) NOT NULL,
    payload_json text NOT NULL,
    status character varying(20) NOT NULL,
    attempts integer NOT NULL,
    created_at timestamp with time zone NOT NULL,
    processed_at timestamp with time zone,
    last_error text,
    CONSTRAINT "PK_communication_outbox_events" PRIMARY KEY (id),
    CONSTRAINT "FK_communication_outbox_events_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE communication_preferences (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    allow_whatsapp boolean NOT NULL,
    allow_email boolean NOT NULL,
    allow_sms boolean NOT NULL,
    allow_push boolean NOT NULL,
    quiet_hours_start time without time zone,
    quiet_hours_end time without time zone,
    CONSTRAINT "PK_communication_preferences" PRIMARY KEY (id),
    CONSTRAINT "FK_communication_preferences_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE CASCADE,
    CONSTRAINT "FK_communication_preferences_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE communication_templates (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    name character varying(100) NOT NULL,
    channel character varying(20) NOT NULL,
    event_type character varying(100) NOT NULL,
    subject character varying(200),
    body text NOT NULL,
    variables_json text NOT NULL,
    is_active boolean NOT NULL,
    version integer NOT NULL,
    is_approved boolean NOT NULL,
    variant text NOT NULL,
    abtest_active boolean NOT NULL,
    traffic_split_ratio double precision NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_communication_templates" PRIMARY KEY (id),
    CONSTRAINT "FK_communication_templates_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE customer_appointments (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    doctor_id uuid,
    work_order_id uuid,
    appointment_type character varying(50) NOT NULL,
    scheduled_at timestamp with time zone NOT NULL,
    duration_minutes integer NOT NULL,
    status character varying(20) NOT NULL,
    notes text,
    cancelled_at timestamp with time zone,
    cancelled_by_customer_id uuid,
    cancellation_reason text,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_customer_appointments" PRIMARY KEY (id),
    CONSTRAINT "FK_customer_appointments_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE CASCADE,
    CONSTRAINT "FK_customer_appointments_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE CASCADE,
    CONSTRAINT "FK_customer_appointments_doctors_doctor_id" FOREIGN KEY (doctor_id) REFERENCES doctors (id),
    CONSTRAINT "FK_customer_appointments_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE customer_dependents (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    responsible_customer_id uuid NOT NULL,
    dependent_customer_id uuid NOT NULL,
    relationship text NOT NULL,
    CONSTRAINT "PK_customer_dependents" PRIMARY KEY (id),
    CONSTRAINT "FK_customer_dependents_customers_dependent_customer_id" FOREIGN KEY (dependent_customer_id) REFERENCES customers (id) ON DELETE CASCADE,
    CONSTRAINT "FK_customer_dependents_customers_responsible_customer_id" FOREIGN KEY (responsible_customer_id) REFERENCES customers (id) ON DELETE CASCADE,
    CONSTRAINT "FK_customer_dependents_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE customer_portal_accounts (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    email text NOT NULL,
    password_hash text NOT NULL,
    is_active boolean NOT NULL,
    last_login_at timestamp with time zone,
    email_confirmed boolean NOT NULL,
    password_reset_token_hash text,
    password_reset_requested_at timestamp with time zone,
    password_reset_expires_at timestamp with time zone,
    personal_qr_code text,
    failed_login_attempts integer NOT NULL,
    lockout_end timestamp with time zone,
    last_failed_login_at timestamp with time zone,
    last_successful_login_at timestamp with time zone,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_customer_portal_accounts" PRIMARY KEY (id),
    CONSTRAINT "FK_customer_portal_accounts_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE CASCADE,
    CONSTRAINT "FK_customer_portal_accounts_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE customer_support_conversations (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    status character varying(20) NOT NULL,
    assigned_user_id uuid,
    last_message_at timestamp with time zone NOT NULL,
    created_at timestamp with time zone NOT NULL,
    closed_at timestamp with time zone,
    CONSTRAINT "PK_customer_support_conversations" PRIMARY KEY (id),
    CONSTRAINT "FK_customer_support_conversations_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE CASCADE,
    CONSTRAINT "FK_customer_support_conversations_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE,
    CONSTRAINT "FK_customer_support_conversations_users_assigned_user_id" FOREIGN KEY (assigned_user_id) REFERENCES users (id)
);

CREATE TABLE download_audit_logs (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_id uuid,
    document_type character varying(50) NOT NULL,
    ip_address character varying(45) NOT NULL,
    user_agent text NOT NULL,
    downloaded_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_download_audit_logs" PRIMARY KEY (id),
    CONSTRAINT "FK_download_audit_logs_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id),
    CONSTRAINT "FK_download_audit_logs_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE internal_admin_audit_logs (
    id uuid NOT NULL,
    internal_admin_user_id uuid,
    action text NOT NULL,
    target_entity text NOT NULL,
    target_id text NOT NULL,
    description text NOT NULL,
    ip_address text NOT NULL,
    user_agent text NOT NULL,
    created_at timestamp with time zone NOT NULL,
    old_values text NOT NULL,
    new_values text NOT NULL,
    CONSTRAINT "PK_internal_admin_audit_logs" PRIMARY KEY (id)
);

CREATE TABLE internal_admin_permissions (
    id uuid NOT NULL,
    key text NOT NULL,
    description text NOT NULL,
    CONSTRAINT "PK_internal_admin_permissions" PRIMARY KEY (id)
);

CREATE TABLE internal_admin_roles (
    id uuid NOT NULL,
    name text NOT NULL,
    description text NOT NULL,
    CONSTRAINT "PK_internal_admin_roles" PRIMARY KEY (id)
);

CREATE TABLE internal_admin_users (
    id uuid NOT NULL,
    name text NOT NULL,
    email text NOT NULL,
    password_hash text NOT NULL,
    status text NOT NULL,
    mfa_enabled boolean NOT NULL,
    mfa_secret text,
    created_at timestamp with time zone NOT NULL,
    last_login_at timestamp with time zone,
    CONSTRAINT "PK_internal_admin_users" PRIMARY KEY (id)
);

CREATE TABLE marketplace_apps (
    id uuid NOT NULL,
    name character varying(100) NOT NULL,
    description text NOT NULL,
    publisher character varying(100) NOT NULL,
    version character varying(20) NOT NULL,
    icon_url text,
    website_url text,
    support_url text,
    category character varying(50) NOT NULL,
    is_verified boolean NOT NULL,
    is_active boolean NOT NULL,
    client_id character varying(100) NOT NULL,
    client_secret_hash text NOT NULL,
    redirect_uris text,
    grant_types text,
    CONSTRAINT "PK_marketplace_apps" PRIMARY KEY (id)
);

CREATE TABLE marketplace_catalog_items (
    id uuid NOT NULL,
    name character varying(100) NOT NULL,
    description text NOT NULL,
    unit_price numeric NOT NULL,
    feature_key character varying(50) NOT NULL,
    is_active boolean NOT NULL,
    CONSTRAINT "PK_marketplace_catalog_items" PRIMARY KEY (id)
);

CREATE TABLE message_analytics (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    channel character varying(20) NOT NULL,
    opened_count integer NOT NULL,
    clicked_count integer NOT NULL,
    delivered_count integer NOT NULL,
    conversion_count integer NOT NULL,
    event_type character varying(100) NOT NULL,
    recorded_date date NOT NULL,
    CONSTRAINT "PK_message_analytics" PRIMARY KEY (id),
    CONSTRAINT "FK_message_analytics_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE observability_settings (
    id uuid NOT NULL,
    tenant_id uuid,
    max_queue_latency_ms integer NOT NULL,
    max_dlq_count integer NOT NULL,
    max_error_rate_percent double precision NOT NULL,
    max_database_latency_ms integer NOT NULL,
    CONSTRAINT "PK_observability_settings" PRIMARY KEY (id),
    CONSTRAINT "FK_observability_settings_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id)
);

CREATE TABLE partner_representatives (
    id uuid NOT NULL,
    name character varying(100) NOT NULL,
    commission_rate double precision NOT NULL,
    CONSTRAINT "PK_partner_representatives" PRIMARY KEY (id)
);

CREATE TABLE pilot_feature_flags (
    id uuid NOT NULL,
    feature_key character varying(100) NOT NULL,
    is_enabled boolean NOT NULL,
    enabled_for_tenant uuid,
    enabled_for_branch uuid,
    enabled_by uuid,
    enabled_at timestamp with time zone NOT NULL,
    expiration_date timestamp with time zone,
    notes text,
    rollout_percentage double precision NOT NULL,
    CONSTRAINT "PK_pilot_feature_flags" PRIMARY KEY (id),
    CONSTRAINT "FK_pilot_feature_flags_tenants_enabled_for_tenant" FOREIGN KEY (enabled_for_tenant) REFERENCES tenants (id)
);

CREATE TABLE provider_health_statuses (
    id uuid NOT NULL,
    provider_name character varying(50) NOT NULL,
    is_available boolean NOT NULL,
    latency_ms bigint NOT NULL,
    last_checked_at timestamp with time zone NOT NULL,
    error_message text,
    CONSTRAINT "PK_provider_health_statuses" PRIMARY KEY (id)
);

CREATE TABLE security_audit_events (
    id uuid NOT NULL,
    tenant_id uuid,
    event_name character varying(100) NOT NULL,
    ip_address character varying(45) NOT NULL,
    user_agent text NOT NULL,
    details text,
    severity character varying(20) NOT NULL,
    correlation_id uuid,
    resolved_at timestamp with time zone,
    resolved_by uuid,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_security_audit_events" PRIMARY KEY (id),
    CONSTRAINT "FK_security_audit_events_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id)
);

CREATE TABLE security_settings (
    id uuid NOT NULL,
    tenant_id uuid,
    max_failed_login_attempts integer NOT NULL,
    lockout_duration_minutes integer NOT NULL,
    max_requests_per_minute integer NOT NULL,
    enable_device_fingerprinting boolean NOT NULL,
    enable_session_anomaly_detection boolean NOT NULL,
    enable_ip_reputation boolean NOT NULL,
    enable_geo_detection boolean NOT NULL,
    CONSTRAINT "PK_security_settings" PRIMARY KEY (id),
    CONSTRAINT "FK_security_settings_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id)
);

CREATE TABLE subscription_add_ons (
    id uuid NOT NULL,
    name character varying(100) NOT NULL,
    price numeric NOT NULL,
    feature_key character varying(50) NOT NULL,
    CONSTRAINT "PK_subscription_add_ons" PRIMARY KEY (id)
);

CREATE TABLE subscription_plans (
    id uuid NOT NULL,
    name character varying(100) NOT NULL,
    code character varying(50) NOT NULL,
    description text NOT NULL,
    monthly_price numeric NOT NULL,
    yearly_price numeric NOT NULL,
    user_limit integer NOT NULL,
    branch_limit integer NOT NULL,
    storage_limit_gb integer NOT NULL,
    is_active boolean NOT NULL,
    supports_ai_agents boolean NOT NULL,
    supports_whatsapp boolean NOT NULL,
    supports_fiscal boolean NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_subscription_plans" PRIMARY KEY (id)
);

CREATE TABLE system_metric_logs (
    id uuid NOT NULL,
    tenant_id uuid,
    metric_name character varying(100) NOT NULL,
    value double precision NOT NULL,
    timestamp timestamp with time zone NOT NULL,
    is_alert boolean NOT NULL,
    alert_message text,
    CONSTRAINT "PK_system_metric_logs" PRIMARY KEY (id),
    CONSTRAINT "FK_system_metric_logs_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id)
);

CREATE TABLE tenant_communication_settings (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    default_quiet_hours_start time without time zone NOT NULL,
    default_quiet_hours_end time without time zone NOT NULL,
    enable_whatsapp boolean NOT NULL,
    enable_email boolean NOT NULL,
    enable_sms boolean NOT NULL,
    enable_fallback boolean NOT NULL,
    max_retries integer NOT NULL,
    retry_interval_minutes integer NOT NULL,
    CONSTRAINT "PK_tenant_communication_settings" PRIMARY KEY (id),
    CONSTRAINT "FK_tenant_communication_settings_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE warranty_certificates (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    sale_id uuid NOT NULL,
    product_id uuid NOT NULL,
    warranty_start_date date NOT NULL,
    warranty_end_date date NOT NULL,
    terms text NOT NULL,
    status text NOT NULL,
    warranty_claimed_at timestamp with time zone,
    warranty_claim_reason text,
    claim_status text,
    CONSTRAINT "PK_warranty_certificates" PRIMARY KEY (id),
    CONSTRAINT "FK_warranty_certificates_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE CASCADE,
    CONSTRAINT "FK_warranty_certificates_products_product_id" FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE CASCADE,
    CONSTRAINT "FK_warranty_certificates_sales_sale_id" FOREIGN KEY (sale_id) REFERENCES sales (id) ON DELETE CASCADE,
    CONSTRAINT "FK_warranty_certificates_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE webhook_subscriptions (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    target_url text NOT NULL,
    secret character varying(100) NOT NULL,
    subscribed_events text NOT NULL,
    is_active boolean NOT NULL,
    max_retry_attempts integer NOT NULL,
    last_delivery_at timestamp with time zone,
    failure_count integer NOT NULL,
    CONSTRAINT "PK_webhook_subscriptions" PRIMARY KEY (id),
    CONSTRAINT "FK_webhook_subscriptions_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE communication_dead_letters (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    communication_message_id uuid NOT NULL,
    channel character varying(20) NOT NULL,
    event_type character varying(100) NOT NULL,
    recipient character varying(150) NOT NULL,
    payload_json text NOT NULL,
    failure_reason text,
    provider_name character varying(50),
    retry_count integer NOT NULL,
    last_error text,
    moved_at timestamp with time zone NOT NULL,
    reprocessed_at timestamp with time zone,
    repprocessed_by uuid,
    status character varying(20) NOT NULL,
    ignore_reason text,
    CONSTRAINT "PK_communication_dead_letters" PRIMARY KEY (id),
    CONSTRAINT "FK_communication_dead_letters_communication_messages_communica~" FOREIGN KEY (communication_message_id) REFERENCES communication_messages (id) ON DELETE CASCADE,
    CONSTRAINT "FK_communication_dead_letters_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE link_trackings (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    communication_message_id uuid NOT NULL,
    original_url text NOT NULL,
    tracking_token character varying(50) NOT NULL,
    click_count integer NOT NULL,
    first_clicked_at timestamp with time zone,
    last_clicked_at timestamp with time zone,
    CONSTRAINT "PK_link_trackings" PRIMARY KEY (id),
    CONSTRAINT "FK_link_trackings_communication_messages_communication_message~" FOREIGN KEY (communication_message_id) REFERENCES communication_messages (id) ON DELETE CASCADE,
    CONSTRAINT "FK_link_trackings_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE customer_portal_refresh_tokens (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_portal_account_id uuid NOT NULL,
    token_hash text NOT NULL,
    expires_at timestamp with time zone NOT NULL,
    revoked_at timestamp with time zone,
    created_at timestamp with time zone NOT NULL,
    replaced_by_token_id uuid,
    device_info text,
    ip_address text,
    device_fingerprint text,
    last_seen_at timestamp with time zone,
    CONSTRAINT "PK_customer_portal_refresh_tokens" PRIMARY KEY (id),
    CONSTRAINT "FK_customer_portal_refresh_tokens_customer_portal_accounts_cus~" FOREIGN KEY (customer_portal_account_id) REFERENCES customer_portal_accounts (id) ON DELETE CASCADE,
    CONSTRAINT "FK_customer_portal_refresh_tokens_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE push_subscriptions (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_portal_account_id uuid NOT NULL,
    endpoint text NOT NULL,
    p256dh text NOT NULL,
    auth text NOT NULL,
    is_active boolean NOT NULL,
    last_used_at timestamp with time zone,
    user_agent text NOT NULL,
    device_type character varying(50) NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_push_subscriptions" PRIMARY KEY (id),
    CONSTRAINT "FK_push_subscriptions_customer_portal_accounts_customer_portal~" FOREIGN KEY (customer_portal_account_id) REFERENCES customer_portal_accounts (id) ON DELETE CASCADE,
    CONSTRAINT "FK_push_subscriptions_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE customer_support_messages (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    conversation_id uuid NOT NULL,
    sender character varying(20) NOT NULL,
    message_text text NOT NULL,
    read_at timestamp with time zone,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_customer_support_messages" PRIMARY KEY (id),
    CONSTRAINT "FK_customer_support_messages_customer_support_conversations_co~" FOREIGN KEY (conversation_id) REFERENCES customer_support_conversations (id) ON DELETE CASCADE,
    CONSTRAINT "FK_customer_support_messages_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE internal_admin_user_permissions (
    id uuid NOT NULL,
    internal_admin_user_id uuid NOT NULL,
    permission_key text NOT NULL,
    CONSTRAINT "PK_internal_admin_user_permissions" PRIMARY KEY (id),
    CONSTRAINT "FK_internal_admin_user_permissions_internal_admin_users_intern~" FOREIGN KEY (internal_admin_user_id) REFERENCES internal_admin_users (id) ON DELETE CASCADE
);

CREATE TABLE installed_marketplace_apps (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    marketplace_app_id uuid NOT NULL,
    installed_at timestamp with time zone NOT NULL,
    installed_by uuid NOT NULL,
    status character varying(20) NOT NULL,
    scopes_granted text,
    CONSTRAINT "PK_installed_marketplace_apps" PRIMARY KEY (id),
    CONSTRAINT "FK_installed_marketplace_apps_marketplace_apps_marketplace_app~" FOREIGN KEY (marketplace_app_id) REFERENCES marketplace_apps (id) ON DELETE CASCADE,
    CONSTRAINT "FK_installed_marketplace_apps_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE representative_commission_logs (
    id uuid NOT NULL,
    partner_representative_id uuid NOT NULL,
    subscription_invoice_id uuid NOT NULL,
    commission_amount numeric NOT NULL,
    paid_at timestamp with time zone,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_representative_commission_logs" PRIMARY KEY (id),
    CONSTRAINT "FK_representative_commission_logs_partner_representatives_part~" FOREIGN KEY (partner_representative_id) REFERENCES partner_representatives (id) ON DELETE CASCADE,
    CONSTRAINT "FK_representative_commission_logs_subscription_invoices_subscr~" FOREIGN KEY (subscription_invoice_id) REFERENCES subscription_invoices (id) ON DELETE CASCADE
);

CREATE TABLE tenant_subscriptions (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    subscription_plan_id uuid NOT NULL,
    status character varying(20) NOT NULL,
    period_start timestamp with time zone NOT NULL,
    period_end timestamp with time zone NOT NULL,
    last_billed_at timestamp with time zone,
    CONSTRAINT "PK_tenant_subscriptions" PRIMARY KEY (id),
    CONSTRAINT "FK_tenant_subscriptions_subscription_plans_subscription_plan_id" FOREIGN KEY (subscription_plan_id) REFERENCES subscription_plans (id) ON DELETE CASCADE,
    CONSTRAINT "FK_tenant_subscriptions_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE webhook_delivery_logs (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    webhook_subscription_id uuid NOT NULL,
    event_name character varying(100) NOT NULL,
    payload_json text NOT NULL,
    status_code integer,
    is_success boolean NOT NULL,
    attempt_count integer NOT NULL,
    created_at timestamp with time zone NOT NULL,
    correlation_id uuid,
    duration_ms bigint NOT NULL,
    response_body text,
    next_retry_at timestamp with time zone,
    CONSTRAINT "PK_webhook_delivery_logs" PRIMARY KEY (id),
    CONSTRAINT "FK_webhook_delivery_logs_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE,
    CONSTRAINT "FK_webhook_delivery_logs_webhook_subscriptions_webhook_subscri~" FOREIGN KEY (webhook_subscription_id) REFERENCES webhook_subscriptions (id) ON DELETE CASCADE
);

CREATE TABLE tenant_subscription_add_ons (
    id uuid NOT NULL,
    tenant_subscription_id uuid NOT NULL,
    subscription_add_on_id uuid NOT NULL,
    quantity integer NOT NULL,
    unit_price numeric NOT NULL,
    activated_at timestamp with time zone NOT NULL,
    expires_at timestamp with time zone,
    CONSTRAINT "PK_tenant_subscription_add_ons" PRIMARY KEY (id),
    CONSTRAINT "FK_tenant_subscription_add_ons_subscription_add_ons_subscripti~" FOREIGN KEY (subscription_add_on_id) REFERENCES subscription_add_ons (id) ON DELETE CASCADE,
    CONSTRAINT "FK_tenant_subscription_add_ons_tenant_subscriptions_tenant_sub~" FOREIGN KEY (tenant_subscription_id) REFERENCES tenant_subscriptions (id) ON DELETE CASCADE
);

CREATE INDEX "IX_subscription_invoices_tenant_id_status" ON subscription_invoices (tenant_id, status);

CREATE INDEX "IX_optical_work_orders_branch_id" ON optical_work_orders (branch_id);

CREATE UNIQUE INDEX "IX_optical_work_orders_tracking_code" ON optical_work_orders (tracking_code);

CREATE INDEX "IX_customer_consent_tenant_id_consent_type" ON customer_consent (tenant_id, consent_type);

CREATE INDEX "IX_customer_consent_tenant_id_customer_id" ON customer_consent (tenant_id, customer_id);

CREATE UNIQUE INDEX "IX_api_keys_key_hash" ON api_keys (key_hash);

CREATE INDEX "IX_api_keys_tenant_id" ON api_keys (tenant_id);

CREATE INDEX "IX_campaign_approvals_tenant_id_status" ON campaign_approvals (tenant_id, status);

CREATE INDEX "IX_chaos_simulation_logs_simulated_component" ON chaos_simulation_logs (simulated_component);

CREATE INDEX "IX_communication_dead_letters_communication_message_id" ON communication_dead_letters (communication_message_id);

CREATE INDEX "IX_communication_dead_letters_tenant_id_status" ON communication_dead_letters (tenant_id, status);

CREATE INDEX "IX_communication_messages_correlation_id" ON communication_messages (correlation_id);

CREATE INDEX "IX_communication_messages_customer_id" ON communication_messages (customer_id);

CREATE INDEX "IX_communication_messages_tenant_id_status" ON communication_messages (tenant_id, status);

CREATE INDEX "IX_communication_outbox_events_tenant_id_status" ON communication_outbox_events (tenant_id, status);

CREATE INDEX "IX_communication_preferences_customer_id" ON communication_preferences (customer_id);

CREATE UNIQUE INDEX "IX_communication_preferences_tenant_id_customer_id" ON communication_preferences (tenant_id, customer_id);

CREATE INDEX "IX_communication_templates_tenant_id_event_type" ON communication_templates (tenant_id, event_type);

CREATE INDEX "IX_customer_appointments_branch_id" ON customer_appointments (branch_id);

CREATE INDEX "IX_customer_appointments_customer_id" ON customer_appointments (customer_id);

CREATE INDEX "IX_customer_appointments_doctor_id" ON customer_appointments (doctor_id);

CREATE INDEX "IX_customer_appointments_tenant_id_branch_id_scheduled_at" ON customer_appointments (tenant_id, branch_id, scheduled_at);

CREATE INDEX "IX_customer_dependents_dependent_customer_id" ON customer_dependents (dependent_customer_id);

CREATE INDEX "IX_customer_dependents_responsible_customer_id" ON customer_dependents (responsible_customer_id);

CREATE UNIQUE INDEX "IX_customer_dependents_tenant_id_dependent_customer_id" ON customer_dependents (tenant_id, dependent_customer_id);

CREATE INDEX "IX_customer_portal_accounts_customer_id" ON customer_portal_accounts (customer_id);

CREATE UNIQUE INDEX "IX_customer_portal_accounts_personal_qr_code" ON customer_portal_accounts (personal_qr_code);

CREATE UNIQUE INDEX "IX_customer_portal_accounts_tenant_id_email" ON customer_portal_accounts (tenant_id, email);

CREATE INDEX "IX_customer_portal_refresh_tokens_customer_portal_account_id" ON customer_portal_refresh_tokens (customer_portal_account_id);

CREATE INDEX "IX_customer_portal_refresh_tokens_tenant_id" ON customer_portal_refresh_tokens (tenant_id);

CREATE UNIQUE INDEX "IX_customer_portal_refresh_tokens_token_hash" ON customer_portal_refresh_tokens (token_hash);

CREATE INDEX "IX_customer_support_conversations_assigned_user_id" ON customer_support_conversations (assigned_user_id);

CREATE INDEX "IX_customer_support_conversations_customer_id" ON customer_support_conversations (customer_id);

CREATE INDEX "IX_customer_support_conversations_tenant_id_customer_id" ON customer_support_conversations (tenant_id, customer_id);

CREATE INDEX "IX_customer_support_messages_conversation_id" ON customer_support_messages (conversation_id);

CREATE INDEX "IX_customer_support_messages_tenant_id" ON customer_support_messages (tenant_id);

CREATE INDEX "IX_download_audit_logs_customer_id" ON download_audit_logs (customer_id);

CREATE INDEX "IX_download_audit_logs_tenant_id" ON download_audit_logs (tenant_id);

CREATE INDEX "IX_installed_marketplace_apps_marketplace_app_id" ON installed_marketplace_apps (marketplace_app_id);

CREATE INDEX "IX_installed_marketplace_apps_tenant_id" ON installed_marketplace_apps (tenant_id);

CREATE UNIQUE INDEX "IX_internal_admin_user_permissions_internal_admin_user_id_perm~" ON internal_admin_user_permissions (internal_admin_user_id, permission_key);

CREATE INDEX "IX_link_trackings_communication_message_id" ON link_trackings (communication_message_id);

CREATE INDEX "IX_link_trackings_tenant_id" ON link_trackings (tenant_id);

CREATE UNIQUE INDEX "IX_link_trackings_tracking_token" ON link_trackings (tracking_token);

CREATE INDEX "IX_message_analytics_tenant_id_recorded_date" ON message_analytics (tenant_id, recorded_date);

CREATE UNIQUE INDEX "IX_observability_settings_tenant_id" ON observability_settings (tenant_id);

CREATE INDEX "IX_pilot_feature_flags_enabled_for_tenant_feature_key" ON pilot_feature_flags (enabled_for_tenant, feature_key);

CREATE UNIQUE INDEX "IX_provider_health_statuses_provider_name" ON provider_health_statuses (provider_name);

CREATE INDEX "IX_push_subscriptions_customer_portal_account_id" ON push_subscriptions (customer_portal_account_id);

CREATE UNIQUE INDEX "IX_push_subscriptions_tenant_id_endpoint" ON push_subscriptions (tenant_id, endpoint);

CREATE INDEX "IX_representative_commission_logs_partner_representative_id" ON representative_commission_logs (partner_representative_id);

CREATE INDEX "IX_representative_commission_logs_subscription_invoice_id" ON representative_commission_logs (subscription_invoice_id);

CREATE INDEX "IX_security_audit_events_tenant_id_event_name" ON security_audit_events (tenant_id, event_name);

CREATE UNIQUE INDEX "IX_security_settings_tenant_id" ON security_settings (tenant_id);

CREATE INDEX "IX_system_metric_logs_tenant_id_metric_name" ON system_metric_logs (tenant_id, metric_name);

CREATE UNIQUE INDEX "IX_tenant_communication_settings_tenant_id" ON tenant_communication_settings (tenant_id);

CREATE INDEX "IX_tenant_subscription_add_ons_subscription_add_on_id" ON tenant_subscription_add_ons (subscription_add_on_id);

CREATE INDEX "IX_tenant_subscription_add_ons_tenant_subscription_id" ON tenant_subscription_add_ons (tenant_subscription_id);

CREATE INDEX "IX_tenant_subscriptions_subscription_plan_id" ON tenant_subscriptions (subscription_plan_id);

CREATE UNIQUE INDEX "IX_tenant_subscriptions_tenant_id" ON tenant_subscriptions (tenant_id);

CREATE INDEX "IX_warranty_certificates_customer_id" ON warranty_certificates (customer_id);

CREATE INDEX "IX_warranty_certificates_product_id" ON warranty_certificates (product_id);

CREATE INDEX "IX_warranty_certificates_sale_id" ON warranty_certificates (sale_id);

CREATE INDEX "IX_warranty_certificates_tenant_id" ON warranty_certificates (tenant_id);

CREATE INDEX "IX_webhook_delivery_logs_tenant_id_is_success" ON webhook_delivery_logs (tenant_id, is_success);

CREATE INDEX "IX_webhook_delivery_logs_webhook_subscription_id" ON webhook_delivery_logs (webhook_subscription_id);

CREATE INDEX "IX_webhook_subscriptions_tenant_id" ON webhook_subscriptions (tenant_id);

ALTER TABLE optical_work_orders ADD CONSTRAINT "FK_optical_work_orders_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id);

ALTER TABLE subscription_invoices ADD CONSTRAINT "FK_subscription_invoices_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260629142712_AddInternalAdminAuthAndAudit', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS trust_releases CASCADE;
DROP TABLE IF EXISTS tenant_internal_notes CASCADE;
DROP TABLE IF EXISTS tenant_financial_ledgers CASCADE;
DROP TABLE IF EXISTS tenant_financial_alerts CASCADE;
DROP TABLE IF EXISTS tenant_billing_settings CASCADE;
DROP TABLE IF EXISTS outbox_messages CASCADE;


ALTER TABLE tenants ADD access_restriction_mode text NOT NULL DEFAULT '';

ALTER TABLE tenants ADD grace_period_days integer NOT NULL DEFAULT 0;

CREATE TABLE outbox_messages (
    id uuid NOT NULL,
    event_type character varying(100) NOT NULL,
    payload text NOT NULL,
    created_at timestamp with time zone NOT NULL,
    processed_at timestamp with time zone,
    error text,
    status character varying(20) NOT NULL,
    CONSTRAINT "PK_outbox_messages" PRIMARY KEY (id)
);

CREATE TABLE tenant_billing_settings (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    grace_period_days integer NOT NULL,
    auto_block_enabled boolean NOT NULL,
    auto_reactivate_enabled boolean NOT NULL,
    send_email_notifications boolean NOT NULL,
    send_whatsapp_notifications boolean NOT NULL,
    trust_release_max_days integer NOT NULL,
    read_only_before_block_days integer NOT NULL,
    CONSTRAINT "PK_tenant_billing_settings" PRIMARY KEY (id),
    CONSTRAINT "FK_tenant_billing_settings_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE tenant_financial_alerts (
    id uuid NOT NULL,
    tenant_id uuid,
    severity character varying(20) NOT NULL,
    code character varying(50) NOT NULL,
    message text NOT NULL,
    occurred_at timestamp with time zone NOT NULL,
    resolved boolean NOT NULL,
    CONSTRAINT "PK_tenant_financial_alerts" PRIMARY KEY (id),
    CONSTRAINT "FK_tenant_financial_alerts_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id)
);

CREATE TABLE tenant_financial_ledgers (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    branch_id uuid,
    transaction_type character varying(50) NOT NULL,
    reference_type character varying(50) NOT NULL,
    reference_id uuid NOT NULL,
    previous_balance numeric NOT NULL,
    amount numeric NOT NULL,
    new_balance numeric NOT NULL,
    performed_by uuid NOT NULL,
    performed_at timestamp with time zone NOT NULL,
    description text NOT NULL,
    metadata_json text,
    CONSTRAINT "PK_tenant_financial_ledgers" PRIMARY KEY (id),
    CONSTRAINT "FK_tenant_financial_ledgers_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id),
    CONSTRAINT "FK_tenant_financial_ledgers_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE tenant_internal_notes (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    category character varying(50) NOT NULL,
    note text NOT NULL,
    created_by uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    is_pinned boolean NOT NULL,
    CONSTRAINT "PK_tenant_internal_notes" PRIMARY KEY (id),
    CONSTRAINT "FK_tenant_internal_notes_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE TABLE trust_releases (
    id uuid NOT NULL,
    reason text NOT NULL,
    start_date timestamp with time zone NOT NULL,
    end_date timestamp with time zone NOT NULL,
    requested_by_user_id uuid NOT NULL,
    approved_by_user_id uuid NOT NULL,
    previous_billing_status character varying(50) NOT NULL,
    previous_access_status character varying(50) NOT NULL,
    maximum_days_allowed integer NOT NULL,
    is_expired_automatically boolean NOT NULL,
    expiration_reason text,
    expired_at timestamp with time zone,
    status character varying(20) NOT NULL,
    observations text,
    branch_id uuid,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_trust_releases" PRIMARY KEY (id),
    CONSTRAINT "FK_trust_releases_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id),
    CONSTRAINT "FK_trust_releases_tenants_tenant_id" FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE
);

CREATE INDEX "IX_tenant_billing_settings_tenant_id" ON tenant_billing_settings (tenant_id);

CREATE INDEX "IX_tenant_financial_alerts_tenant_id" ON tenant_financial_alerts (tenant_id);

CREATE INDEX "IX_tenant_financial_ledgers_branch_id" ON tenant_financial_ledgers (branch_id);

CREATE INDEX "IX_tenant_financial_ledgers_tenant_id" ON tenant_financial_ledgers (tenant_id);

CREATE INDEX "IX_tenant_internal_notes_tenant_id" ON tenant_internal_notes (tenant_id);

CREATE INDEX "IX_trust_releases_branch_id" ON trust_releases (branch_id);

CREATE INDEX "IX_trust_releases_tenant_id" ON trust_releases (tenant_id);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260630122502_AddSaaSFinanceAndTrustRelease', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE backup_histories ADD is_protected boolean NOT NULL DEFAULT FALSE;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260630140702_AddBackupHistoryProtection', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS schema_semantic_dictionaries CASCADE;
DROP TABLE IF EXISTS migration_rollback_points CASCADE;
DROP TABLE IF EXISTS migration_quarantine_records CASCADE;
DROP TABLE IF EXISTS migration_projects CASCADE;


ALTER TABLE migration_column_mappings DROP CONSTRAINT "FK_migration_column_mappings_migration_source_columns_migratio~";

ALTER TABLE migration_column_mappings DROP CONSTRAINT "FK_migration_column_mappings_migration_table_mappings_migratio~";

ALTER TABLE migration_table_mappings DROP CONSTRAINT "FK_migration_table_mappings_migration_jobs_migration_job_id";

ALTER TABLE migration_table_mappings DROP CONSTRAINT "FK_migration_table_mappings_migration_source_tables_migration_~";

DROP INDEX ix_migration_table_mappings_job_id;

DROP INDEX ix_migration_table_mappings_source_table_id;

DROP INDEX ux_migration_table_mappings_job_source_table;

ALTER TABLE migration_table_mappings DROP CONSTRAINT ck_migration_table_mappings_confidence;

ALTER TABLE migration_table_mappings DROP CONSTRAINT ck_migration_table_mappings_status;

DROP INDEX ix_migration_column_mappings_source_column_id;

DROP INDEX ix_migration_column_mappings_table_mapping_id;

DROP INDEX ux_migration_column_mappings_table_source_column;

ALTER TABLE migration_column_mappings DROP CONSTRAINT ck_migration_column_mappings_confidence;

ALTER TABLE migration_column_mappings DROP CONSTRAINT ck_migration_column_mappings_status;

ALTER TABLE migration_table_mappings DROP COLUMN created_at;

ALTER TABLE migration_table_mappings DROP COLUMN created_by_user_id;

ALTER TABLE migration_table_mappings DROP COLUMN migration_job_id;

ALTER TABLE migration_column_mappings DROP COLUMN confidence;

ALTER TABLE migration_column_mappings DROP COLUMN migration_source_column_id;

ALTER TABLE migration_table_mappings RENAME COLUMN target_table TO target_table_name;

ALTER TABLE migration_table_mappings RENAME COLUMN migration_source_table_id TO migration_project_id;

ALTER TABLE migration_column_mappings RENAME COLUMN target_column TO target_column_name;

ALTER TABLE migration_table_mappings DROP COLUMN confidence;

ALTER TABLE migration_table_mappings ADD confidence double precision NOT NULL DEFAULT 0.0;

ALTER TABLE migration_table_mappings ADD risk_level text NOT NULL DEFAULT 'low';

ALTER TABLE migration_table_mappings ADD source_table_name text NOT NULL DEFAULT '';

ALTER TABLE migration_column_mappings ADD source_column_name text NOT NULL DEFAULT '';

CREATE TABLE migration_projects (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    title text NOT NULL,
    legacy_system_name text NOT NULL,
    status text NOT NULL,
    created_by_user_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_migration_projects" PRIMARY KEY (id)
);

CREATE TABLE migration_quarantine_records (
    id uuid NOT NULL,
    migration_project_id uuid NOT NULL,
    source_table_name text NOT NULL,
    raw_json_data text NOT NULL,
    reason text NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_migration_quarantine_records" PRIMARY KEY (id)
);

CREATE TABLE migration_rollback_points (
    id uuid NOT NULL,
    migration_project_id uuid NOT NULL,
    backup_history_id uuid NOT NULL,
    reason text NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_migration_rollback_points" PRIMARY KEY (id)
);

CREATE TABLE schema_semantic_dictionaries (
    id uuid NOT NULL,
    legacy_term text NOT NULL,
    standard_term text NOT NULL,
    category text NOT NULL,
    synonyms_json text NOT NULL,
    CONSTRAINT "PK_schema_semantic_dictionaries" PRIMARY KEY (id)
);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260630143804_AddTransferEngineEntities', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS system_feature_flags CASCADE;
DROP TABLE IF EXISTS system_error_events CASCADE;
DROP TABLE IF EXISTS operational_score_snapshots CASCADE;
DROP TABLE IF EXISTS feature_flag_audit_logs CASCADE;


CREATE TABLE feature_flag_audit_logs (
    id uuid NOT NULL,
    feature_flag_key text NOT NULL,
    changed_by text NOT NULL,
    old_value text NOT NULL,
    new_value text NOT NULL,
    reason text NOT NULL,
    ip_address text NOT NULL,
    correlation_id text NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_feature_flag_audit_logs" PRIMARY KEY (id)
);

CREATE TABLE operational_score_snapshots (
    id uuid NOT NULL,
    score double precision NOT NULL,
    availability_score double precision NOT NULL,
    error_rate_score double precision NOT NULL,
    db_health_score double precision NOT NULL,
    queue_health_score double precision NOT NULL,
    billing_health_score double precision NOT NULL,
    backup_health_score double precision NOT NULL,
    migration_health_score double precision NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_operational_score_snapshots" PRIMARY KEY (id)
);

CREATE TABLE system_error_events (
    id uuid NOT NULL,
    severity text NOT NULL,
    source text NOT NULL,
    exception_type text NOT NULL,
    message_sanitized text NOT NULL,
    stack_trace_hash text NOT NULL,
    tenant_id uuid,
    user_id uuid,
    correlation_id text NOT NULL,
    trace_id text NOT NULL,
    created_at timestamp with time zone NOT NULL,
    is_resolved boolean NOT NULL,
    resolved_by text,
    resolved_at timestamp with time zone,
    CONSTRAINT "PK_system_error_events" PRIMARY KEY (id)
);

CREATE TABLE system_feature_flags (
    id uuid NOT NULL,
    key text NOT NULL,
    is_enabled boolean NOT NULL,
    description text NOT NULL,
    rollout_strategy text NOT NULL,
    CONSTRAINT "PK_system_feature_flags" PRIMARY KEY (id)
);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260630174411_AddObservabilityEntities', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE customers DROP CONSTRAINT IF EXISTS ck_customers_cpf_cnpj_digits;

ALTER TABLE customers DROP CONSTRAINT IF EXISTS ck_customers_cpf_11_digits;

ALTER TABLE customers ALTER COLUMN cpf TYPE character varying(250);

ALTER TABLE customers ADD CONSTRAINT ck_customers_cpf_cnpj_digits CHECK ("cpf" IS NULL OR "cpf" ~ '^\\d{11}$' OR "cpf" ~ '^\\d{14}$' OR "cpf" LIKE 'v1:%');

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260713131955_SupportEncryptedCpf', '10.0.4');

COMMIT;

START TRANSACTION;
DROP TABLE IF EXISTS product_variants CASCADE;

CREATE TABLE product_variants (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    product_id uuid NOT NULL,
    sku text NOT NULL,
    ean text,
    color text,
    size text,
    attributes jsonb,
    is_active boolean NOT NULL DEFAULT TRUE,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    deleted_at timestamp with time zone,
    created_by uuid,
    updated_by uuid,
    CONSTRAINT pk_product_variants PRIMARY KEY (id),
    CONSTRAINT fk_product_variants_products_product_id FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE CASCADE
);

ALTER TABLE product_barcodes ADD product_variant_id uuid;

ALTER TABLE stock_balances ADD product_variant_id uuid;

ALTER TABLE stock_movements ADD product_variant_id uuid;

CREATE UNIQUE INDEX ux_product_variants_tenant_sku ON product_variants (tenant_id, sku);

CREATE UNIQUE INDEX ux_product_variants_tenant_ean ON product_variants (tenant_id, ean) WHERE ean IS NOT NULL AND ean <> '';

CREATE INDEX ix_product_variants_tenant_product_id ON product_variants (tenant_id, product_id);

CREATE INDEX ix_product_variants_tenant_product_active ON product_variants (tenant_id, product_id, is_active);

CREATE INDEX ix_product_barcodes_product_variant_id ON product_barcodes (product_variant_id);

CREATE INDEX ix_stock_balances_product_variant_id ON stock_balances (product_variant_id);

CREATE INDEX ix_stock_movements_product_variant_id ON stock_movements (product_variant_id);

ALTER TABLE product_barcodes ADD CONSTRAINT fk_product_barcodes_product_variants_product_variant_id FOREIGN KEY (product_variant_id) REFERENCES product_variants (id) ON DELETE CASCADE;

ALTER TABLE stock_balances ADD CONSTRAINT fk_stock_balances_product_variants_product_variant_id FOREIGN KEY (product_variant_id) REFERENCES product_variants (id) ON DELETE RESTRICT;

ALTER TABLE stock_movements ADD CONSTRAINT fk_stock_movements_product_variants_product_variant_id FOREIGN KEY (product_variant_id) REFERENCES product_variants (id) ON DELETE RESTRICT;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260721150000_AddProductVariants', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE sale_items ADD product_variant_id uuid;

CREATE INDEX ix_sale_items_product_variant_id ON sale_items (product_variant_id);

ALTER TABLE sale_items ADD CONSTRAINT fk_sale_items_product_variants_product_variant_id FOREIGN KEY (product_variant_id) REFERENCES product_variants (id) ON DELETE SET NULL;

ALTER TABLE migration_imported_entities ADD imported_hash text;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260721162000_AddSaleItemProductVariant', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS purchase_order_status_histories CASCADE;
DROP TABLE IF EXISTS purchase_order_approvals CASCADE;
DROP TABLE IF EXISTS purchase_approval_policies CASCADE;
DROP TABLE IF EXISTS purchase_order_sequences CASCADE;


ALTER TABLE purchase_orders ADD order_number character varying(50) NOT NULL DEFAULT '';

ALTER TABLE purchase_orders ADD version bigint NOT NULL DEFAULT 1;

ALTER TABLE purchase_orders ADD order_type character varying(30) NOT NULL DEFAULT 'STOCK_PRODUCT';

ALTER TABLE purchase_orders ADD priority character varying(20) NOT NULL DEFAULT 'NORMAL';

ALTER TABLE purchase_orders ADD issued_at timestamp with time zone NOT NULL DEFAULT TIMESTAMPTZ '2026-09-03T19:34:48.775438+00:00';

ALTER TABLE purchase_orders ADD estimated_delivery_date date;

ALTER TABLE purchase_orders ADD buyer_id uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';

ALTER TABLE purchase_orders ADD cost_center_id uuid;

ALTER TABLE purchase_orders ADD payment_condition text;

ALTER TABLE purchase_orders ADD external_reference character varying(100);

ALTER TABLE purchase_orders ADD subtotal_amount numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_orders ADD items_discount_amount numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_orders ADD general_discount_amount numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_orders ADD freight_amount numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_orders ADD insurance_amount numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_orders ADD other_expenses_amount numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_orders ADD estimated_taxes_amount numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_orders ADD internal_notes text;

ALTER TABLE purchase_orders ADD supplier_notes text;

ALTER TABLE purchase_orders ADD rejection_reason text;

ALTER TABLE purchase_orders ADD cancellation_reason text;

ALTER TABLE purchase_orders ADD correction_notes text;

ALTER TABLE purchase_orders ADD order_snapshot_hash character varying(64);

ALTER TABLE purchase_orders ADD approval_cycle_id uuid;

ALTER TABLE purchase_order_items ADD product_variant_id uuid;

ALTER TABLE purchase_order_items ADD supplier_product_code character varying(50);

ALTER TABLE purchase_order_items ADD unit_of_measure character varying(10) NOT NULL DEFAULT 'UN';

ALTER TABLE purchase_order_items ADD discount_amount numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_order_items ADD additional_amount numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_order_items ADD quantity_canceled numeric(18,4) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_order_items ADD item_notes text;

ALTER TABLE purchase_order_items ALTER COLUMN unit_cost TYPE numeric(18,6);

CREATE TABLE purchase_order_sequences (
    tenant_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    year integer NOT NULL,
    last_number integer NOT NULL,
    updated_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_purchase_order_sequences" PRIMARY KEY (tenant_id, branch_id, year)
);

CREATE TABLE purchase_approval_policies (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid,
    role_id uuid,
    user_id uuid,
    minimum_amount numeric(18,2) NOT NULL,
    maximum_amount numeric(18,2) NOT NULL,
    approval_level integer NOT NULL,
    sequence integer NOT NULL,
    requires_distinct_approver boolean NOT NULL,
    allows_own_approval boolean NOT NULL,
    is_active boolean NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_purchase_approval_policies" PRIMARY KEY (id)
);

CREATE TABLE purchase_order_approvals (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    purchase_order_id uuid NOT NULL,
    decision character varying(30) NOT NULL,
    approval_level integer NOT NULL,
    sequence integer NOT NULL,
    required_role character varying(100),
    approval_limit numeric(18,2) NOT NULL,
    order_version bigint NOT NULL,
    order_snapshot_hash character varying(64) NOT NULL,
    decided_by uuid NOT NULL,
    decided_at timestamp with time zone NOT NULL,
    reason text,
    is_override boolean NOT NULL,
    invalidated_at timestamp with time zone,
    invalidated_by uuid,
    invalidation_reason text,
    requires_distinct_approver boolean NOT NULL DEFAULT TRUE,
    allows_own_approval boolean NOT NULL DEFAULT FALSE,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_purchase_order_approvals" PRIMARY KEY (id),
    CONSTRAINT "FK_purchase_order_approvals_purchase_orders_PurchaseOrderId" FOREIGN KEY (purchase_order_id) REFERENCES purchase_orders (id) ON DELETE RESTRICT
);

CREATE TABLE purchase_order_status_histories (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    purchase_order_id uuid NOT NULL,
    previous_status character varying(50) NOT NULL,
    next_status character varying(50) NOT NULL,
    changed_by uuid NOT NULL,
    changed_at timestamp with time zone NOT NULL,
    reason text,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_purchase_order_status_histories" PRIMARY KEY (id),
    CONSTRAINT "FK_purchase_order_status_histories_purchase_orders_PurchaseO~" FOREIGN KEY (purchase_order_id) REFERENCES purchase_orders (id) ON DELETE RESTRICT
);

CREATE UNIQUE INDEX ux_purchase_orders_tenant_branch_number ON purchase_orders (tenant_id, branch_id, order_number);

CREATE UNIQUE INDEX ux_purchase_order_approvals_active ON purchase_order_approvals (tenant_id, purchase_order_id, approval_level, sequence) WHERE invalidated_at IS NULL;

CREATE INDEX ix_purchase_approval_policies_tenant_id ON purchase_approval_policies (tenant_id);

CREATE INDEX ix_purchase_order_approvals_tenant_id ON purchase_order_approvals (tenant_id);

CREATE INDEX ix_purchase_order_status_histories_tenant_id ON purchase_order_status_histories (tenant_id);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260730191500_UpdatePurchaseOrderStage1', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS purchase_receipt_status_histories CASCADE;
DROP TABLE IF EXISTS purchase_receipt_reversals CASCADE;
DROP TABLE IF EXISTS purchase_receipt_manual_approvals CASCADE;
DROP TABLE IF EXISTS purchase_receipt_exceptions CASCADE;
DROP TABLE IF EXISTS purchase_receipt_tolerance_policies CASCADE;
DROP TABLE IF EXISTS purchase_receipt_item_dispositions CASCADE;
DROP TABLE IF EXISTS purchase_receipt_items CASCADE;
DROP TABLE IF EXISTS purchase_receipts CASCADE;
DROP TABLE IF EXISTS purchase_receipt_sequences CASCADE;
DROP TABLE IF EXISTS stock_location_balances CASCADE;
DROP TABLE IF EXISTS warehouses CASCADE;


ALTER TABLE stock_movements ADD cost_status character varying(30) NOT NULL DEFAULT 'PROVISIONAL';

ALTER TABLE stock_movements ADD original_stock_movement_id uuid;

ALTER TABLE stock_movements ADD purchase_receipt_reversal_id uuid;

ALTER TABLE stock_movements ADD movement_operation_key character varying(150);

CREATE UNIQUE INDEX ux_stock_movements_operation_key ON stock_movements (movement_operation_key) WHERE movement_operation_key IS NOT NULL;

ALTER TABLE purchase_orders ADD pre_receiving_status integer;

CREATE TABLE warehouses (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    name character varying(100) NOT NULL,
    type character varying(30) NOT NULL DEFAULT 'STANDARD',
    is_active boolean NOT NULL DEFAULT TRUE,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_warehouses" PRIMARY KEY (id)
);

CREATE TABLE stock_location_balances (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    warehouse_id uuid NOT NULL,
    product_id uuid NOT NULL,
    product_variant_id uuid,
    physical_qty numeric(18,4) NOT NULL DEFAULT 0.0,
    blocked_qty numeric(18,4) NOT NULL DEFAULT 0.0,
    CONSTRAINT "PK_stock_location_balances" PRIMARY KEY (id),
    CONSTRAINT ck_stock_location_balance_physical_qty CHECK (physical_qty >= 0),
    CONSTRAINT ck_stock_location_balance_blocked_qty CHECK (blocked_qty >= 0),
    CONSTRAINT ck_stock_location_balance_blocked_physical CHECK (blocked_qty <= physical_qty)
);

CREATE UNIQUE INDEX ux_stock_location_balance_with_variant ON stock_location_balances (tenant_id, branch_id, warehouse_id, product_id, product_variant_id) WHERE product_variant_id IS NOT NULL;

CREATE UNIQUE INDEX ux_stock_location_balance_without_variant ON stock_location_balances (tenant_id, branch_id, warehouse_id, product_id) WHERE product_variant_id IS NULL;

CREATE TABLE purchase_receipt_sequences (
    tenant_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    year integer NOT NULL,
    last_number integer NOT NULL,
    CONSTRAINT "PK_purchase_receipt_sequences" PRIMARY KEY (tenant_id, branch_id, year)
);

CREATE TABLE purchase_receipts (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    source_type character varying(30) NOT NULL DEFAULT 'PURCHASE_ORDER',
    purchase_order_id uuid,
    manual_authorization_id uuid,
    receipt_number character varying(50) NOT NULL,
    status integer NOT NULL,
    received_at timestamp with time zone,
    received_by_id uuid,
    carrier_id uuid,
    volumes_count integer NOT NULL DEFAULT 0,
    notes text,
    version bigint NOT NULL DEFAULT 1,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_purchase_receipts" PRIMARY KEY (id),
    CONSTRAINT ck_purchase_receipt_volumes_count CHECK (volumes_count >= 0)
);

CREATE UNIQUE INDEX ux_purchase_receipts_number ON purchase_receipts (tenant_id, branch_id, receipt_number);

CREATE TABLE purchase_receipt_items (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    purchase_receipt_id uuid NOT NULL,
    purchase_order_item_id uuid,
    product_id uuid NOT NULL,
    product_variant_id uuid,
    supplier_product_code character varying(50),
    description character varying(250) NOT NULL,
    purchase_unit_of_measure character varying(10) NOT NULL DEFAULT 'UN',
    stock_unit_of_measure character varying(10) NOT NULL DEFAULT 'UN',
    conversion_factor numeric(18,6) NOT NULL DEFAULT 1.0,
    quantity_physically_received numeric(18,4) NOT NULL DEFAULT 0.0,
    quantity_in_stock_unit numeric(18,4) NOT NULL DEFAULT 0.0,
    expected_unit_cost numeric(18,6) NOT NULL DEFAULT 0.0,
    CONSTRAINT "PK_purchase_receipt_items" PRIMARY KEY (id),
    CONSTRAINT ck_purchase_receipt_item_physically_received CHECK (quantity_physically_received >= 0),
    CONSTRAINT ck_purchase_receipt_item_in_stock_unit CHECK (quantity_in_stock_unit >= 0),
    CONSTRAINT ck_purchase_receipt_item_conversion_factor CHECK (conversion_factor > 0)
);

CREATE TABLE purchase_receipt_item_dispositions (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    purchase_receipt_item_id uuid NOT NULL,
    disposition_type character varying(30) NOT NULL DEFAULT 'ACCEPTED',
    quantity numeric(18,4) NOT NULL,
    warehouse_id uuid,
    reason_id uuid,
    notes text,
    CONSTRAINT "PK_purchase_receipt_item_dispositions" PRIMARY KEY (id)
);

CREATE TABLE purchase_receipt_tolerance_policies (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    branch_id uuid,
    supplier_id uuid,
    category_id uuid,
    product_id uuid,
    tolerance_type character varying(20) NOT NULL DEFAULT 'PERCENTAGE',
    tolerance_value numeric(18,4) NOT NULL DEFAULT 0.0,
    is_active boolean NOT NULL DEFAULT TRUE,
    CONSTRAINT "PK_purchase_receipt_tolerance_policies" PRIMARY KEY (id),
    CONSTRAINT ck_purchase_receipt_tolerance_policy_tolerance_value CHECK (tolerance_value >= 0)
);

CREATE TABLE purchase_receipt_exceptions (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    purchase_receipt_id uuid NOT NULL,
    purchase_receipt_item_id uuid NOT NULL,
    exception_type character varying(30) NOT NULL DEFAULT 'OVER_RECEIPT',
    excess_quantity numeric(18,4) NOT NULL,
    tolerance_policy_id uuid,
    tolerance_type_snapshot character varying(20),
    tolerance_value_snapshot numeric(18,4),
    allowed_quantity_snapshot numeric(18,4),
    pending_quantity_snapshot numeric(18,4),
    physically_received_quantity_snapshot numeric(18,4),
    receipt_version bigint NOT NULL,
    requested_reason text,
    was_override boolean NOT NULL DEFAULT FALSE,
    status character varying(20) NOT NULL DEFAULT 'PENDING',
    requested_by uuid NOT NULL,
    requested_at timestamp with time zone NOT NULL,
    decided_by uuid,
    decided_at timestamp with time zone,
    decision_reason text,
    invalidated_at timestamp with time zone,
    invalidated_by uuid,
    invalidation_reason text,
    CONSTRAINT "PK_purchase_receipt_exceptions" PRIMARY KEY (id)
);

CREATE UNIQUE INDEX ux_purchase_receipt_exceptions_active ON purchase_receipt_exceptions (tenant_id, purchase_receipt_item_id) WHERE status = 'PENDING';

CREATE TABLE purchase_receipt_manual_approvals (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    purchase_receipt_id uuid NOT NULL,
    receipt_version bigint NOT NULL,
    status character varying(20) NOT NULL DEFAULT 'PENDING',
    requested_by uuid NOT NULL,
    requested_at timestamp with time zone NOT NULL,
    request_reason text,
    decided_by uuid,
    decided_at timestamp with time zone,
    decision_reason text,
    is_override boolean NOT NULL DEFAULT FALSE,
    invalidated_at timestamp with time zone,
    invalidated_by uuid,
    invalidation_reason text,
    CONSTRAINT "PK_purchase_receipt_manual_approvals" PRIMARY KEY (id)
);

CREATE UNIQUE INDEX ux_purchase_receipt_manual_approvals_active ON purchase_receipt_manual_approvals (tenant_id, purchase_receipt_id) WHERE status = 'PENDING';

CREATE TABLE purchase_receipt_reversals (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    purchase_receipt_id uuid NOT NULL,
    posting_id uuid NOT NULL,
    reason text NOT NULL,
    executed_by uuid NOT NULL,
    executed_at timestamp with time zone NOT NULL,
    status character varying(20) NOT NULL DEFAULT 'POSTED',
    failure_reason text,
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_purchase_receipt_reversals" PRIMARY KEY (id)
);

CREATE TABLE purchase_receipt_status_histories (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    purchase_receipt_id uuid NOT NULL,
    previous_status character varying(30),
    next_status character varying(30) NOT NULL,
    changed_by uuid NOT NULL,
    changed_at timestamp with time zone NOT NULL,
    reason text,
    receipt_version bigint NOT NULL,
    correlation_id uuid,
    CONSTRAINT "PK_purchase_receipt_status_histories" PRIMARY KEY (id)
);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260730194700_AddPurchaseReceiptStage2', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE stock_movements ALTER COLUMN movement_operation_key TYPE character varying(250);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260731120000_ExpandStockMovementOperationKey', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS supplier_invoice_events CASCADE;
DROP TABLE IF EXISTS supplier_invoice_status_histories CASCADE;
DROP TABLE IF EXISTS supplier_invoice_divergences CASCADE;
DROP TABLE IF EXISTS supplier_invoice_product_mappings CASCADE;
DROP TABLE IF EXISTS supplier_invoice_item_taxes CASCADE;
DROP TABLE IF EXISTS supplier_invoice_items CASCADE;
DROP TABLE IF EXISTS supplier_invoice_xml_files CASCADE;
DROP TABLE IF EXISTS supplier_invoice_import_jobs CASCADE;
DROP TABLE IF EXISTS supplier_candidates CASCADE;


CREATE TABLE supplier_candidates (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    cnpj character varying(14) NOT NULL,
    name character varying(250) NOT NULL,
    state_registration character varying(50),
    address text,
    status character varying(50) NOT NULL DEFAULT 'PENDING_REVIEW',
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    approved_by uuid NOT NULL,
    approved_at timestamp with time zone,
    CONSTRAINT "PK_supplier_candidates" PRIMARY KEY (id)
);

CREATE TABLE supplier_invoice_import_jobs (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    supplier_invoice_id uuid,
    status character varying(50) NOT NULL,
    original_file_name character varying(255) NOT NULL,
    content_length bigint NOT NULL,
    xml_hash character varying(64) NOT NULL,
    started_at timestamp with time zone NOT NULL,
    completed_at timestamp with time zone,
    failed_at timestamp with time zone,
    failure_code character varying(100),
    failure_message text,
    attempt_count integer NOT NULL DEFAULT 1,
    idempotency_key character varying(255) NOT NULL,
    correlation_id uuid NOT NULL,
    version integer NOT NULL DEFAULT 1,
    temporary_storage_key character varying(500),
    final_storage_key character varying(500),
    storage_status character varying(50),
    cleanup_required boolean NOT NULL DEFAULT FALSE,
    last_storage_error text,
    next_retry_at timestamp with time zone,
    tenant_id uuid NOT NULL,
    CONSTRAINT "PK_supplier_invoice_import_jobs" PRIMARY KEY (id)
);

CREATE TABLE supplier_invoice_xml_files (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    supplier_invoice_id uuid,
    import_job_id uuid NOT NULL,
    storage_provider character varying(50) NOT NULL,
    storage_key character varying(500) NOT NULL,
    content_type character varying(100) NOT NULL,
    size bigint NOT NULL,
    hash character varying(64) NOT NULL,
    original_file_name character varying(255) NOT NULL,
    uploaded_at timestamp with time zone NOT NULL,
    uploaded_by uuid NOT NULL,
    is_original boolean NOT NULL DEFAULT TRUE,
    retention_status character varying(50) NOT NULL,
    version integer NOT NULL DEFAULT 1,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_supplier_invoice_xml_files" PRIMARY KEY (id),
    CONSTRAINT "FK_supplier_invoice_xml_files_supplier_invoice_import_jobs_im~" FOREIGN KEY (import_job_id) REFERENCES supplier_invoice_import_jobs (id) ON DELETE RESTRICT
);

ALTER TABLE supplier_invoices ALTER COLUMN supplier_id TYPE uuid;
ALTER TABLE supplier_invoices ALTER COLUMN supplier_id DROP NOT NULL;

ALTER TABLE supplier_invoices ALTER COLUMN xml_content TYPE text;
ALTER TABLE supplier_invoices ALTER COLUMN xml_content DROP NOT NULL;

ALTER TABLE supplier_invoices ADD supplier_candidate_id uuid;

ALTER TABLE supplier_invoices ADD series character varying(20) NOT NULL DEFAULT '';

ALTER TABLE supplier_invoices ADD model character varying(20) NOT NULL DEFAULT '';

ALTER TABLE supplier_invoices ADD operation_date timestamp with time zone;

ALTER TABLE supplier_invoices ADD issuer_cnpj character varying(14) NOT NULL DEFAULT '';

ALTER TABLE supplier_invoices ADD issuer_name character varying(250) NOT NULL DEFAULT '';

ALTER TABLE supplier_invoices ADD recipient_cnpj character varying(14) NOT NULL DEFAULT '';

ALTER TABLE supplier_invoices ADD recipient_name character varying(250) NOT NULL DEFAULT '';

ALTER TABLE supplier_invoices ADD operation_nature character varying(250) NOT NULL DEFAULT '';

ALTER TABLE supplier_invoices ADD purpose character varying(50) NOT NULL DEFAULT '';

ALTER TABLE supplier_invoices ADD status character varying(50) NOT NULL DEFAULT '';

ALTER TABLE supplier_invoices ADD schema_validation_status character varying(50) NOT NULL DEFAULT '';

ALTER TABLE supplier_invoices ADD signature_status character varying(50) NOT NULL DEFAULT '';

ALTER TABLE supplier_invoices ADD authorization_status character varying(50) NOT NULL DEFAULT '';

ALTER TABLE supplier_invoices ADD authorization_code character varying(100);

ALTER TABLE supplier_invoices ADD authorization_protocol character varying(100);

ALTER TABLE supplier_invoices ADD authorization_date timestamp with time zone;

ALTER TABLE supplier_invoices ADD total_products numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE supplier_invoices ADD freight_amount numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE supplier_invoices ADD insurance_amount numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE supplier_invoices ADD discount_amount numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE supplier_invoices ADD other_expenses_amount numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE supplier_invoices ADD total_taxes numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE supplier_invoices ADD invoice_total numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE supplier_invoices ADD xml_hash character varying(64) NOT NULL DEFAULT '';

ALTER TABLE supplier_invoices ADD original_xml_file_id uuid;

ALTER TABLE supplier_invoices ADD imported_at timestamp with time zone NOT NULL DEFAULT (now());

ALTER TABLE supplier_invoices ADD imported_by uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';

ALTER TABLE supplier_invoices ADD version integer NOT NULL DEFAULT 1;

ALTER TABLE supplier_invoices ADD CONSTRAINT "FK_supplier_invoices_supplier_candidates_supplier_candidate_id" FOREIGN KEY (supplier_candidate_id) REFERENCES supplier_candidates (id) ON DELETE RESTRICT;

ALTER TABLE supplier_invoices ADD CONSTRAINT "FK_supplier_invoices_supplier_invoice_xml_files_original_xml_~" FOREIGN KEY (original_xml_file_id) REFERENCES supplier_invoice_xml_files (id) ON DELETE RESTRICT;

ALTER TABLE supplier_invoice_xml_files ADD CONSTRAINT "FK_supplier_invoice_xml_files_supplier_invoices_supplier_invo~" FOREIGN KEY (supplier_invoice_id) REFERENCES supplier_invoices (id) ON DELETE CASCADE;

ALTER TABLE supplier_invoice_import_jobs ADD CONSTRAINT "FK_supplier_invoice_import_jobs_supplier_invoices_supplier_in~" FOREIGN KEY (supplier_invoice_id) REFERENCES supplier_invoices (id) ON DELETE SET NULL;

DROP INDEX ux_supplier_invoices_tenant_branch_access_key;

CREATE UNIQUE INDEX ux_supplier_invoices_tenant_access_key ON supplier_invoices (tenant_id, access_key);

CREATE UNIQUE INDEX ux_supplier_invoices_tenant_xml_hash ON supplier_invoices (tenant_id, xml_hash);

ALTER TABLE supplier_invoices ADD CONSTRAINT "CK_SupplierInvoice_SupplierOrCandidate" CHECK (supplier_id IS NOT NULL OR supplier_candidate_id IS NOT NULL);

CREATE TABLE supplier_invoice_items (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    supplier_invoice_id uuid NOT NULL,
    item_number integer NOT NULL,
    supplier_product_code character varying(150) NOT NULL,
    description character varying(250) NOT NULL,
    ncm character varying(8) NOT NULL,
    cest character varying(7),
    cfop character varying(4) NOT NULL,
    origin integer NOT NULL,
    commercial_unit character varying(50) NOT NULL,
    commercial_quantity numeric(18,4) NOT NULL,
    commercial_unit_value numeric(18,4) NOT NULL,
    taxable_unit character varying(50) NOT NULL,
    taxable_quantity numeric(18,4) NOT NULL,
    taxable_unit_value numeric(18,4) NOT NULL,
    gtin character varying(14),
    taxable_gtin character varying(14),
    product_total numeric(18,2) NOT NULL,
    discount numeric(18,2) NOT NULL,
    freight numeric(18,2) NOT NULL,
    insurance numeric(18,2) NOT NULL,
    other_expenses numeric(18,2) NOT NULL,
    product_id uuid,
    product_variant_id uuid,
    purchase_order_item_id uuid,
    mapping_status character varying(50) NOT NULL,
    conversion_factor_snapshot numeric(18,4) NOT NULL,
    stock_unit character varying(50) NOT NULL,
    calculated_stock_quantity numeric(18,4) NOT NULL,
    mapping_source_snapshot character varying(50),
    mapping_confidence_snapshot numeric(5,2) NOT NULL,
    mapping_approved_by_snapshot uuid,
    mapping_approved_at_snapshot timestamp with time zone,
    CONSTRAINT "PK_supplier_invoice_items" PRIMARY KEY (id),
    CONSTRAINT "FK_supplier_invoice_items_products_product_id" FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_supplier_invoice_items_product_variants_product_variant_id" FOREIGN KEY (product_variant_id) REFERENCES product_variants (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_supplier_invoice_items_purchase_order_items_purchase_order~" FOREIGN KEY (purchase_order_item_id) REFERENCES purchase_order_items (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_supplier_invoice_items_supplier_invoices_supplier_invoice_~" FOREIGN KEY (supplier_invoice_id) REFERENCES supplier_invoices (id) ON DELETE CASCADE
);

CREATE TABLE supplier_invoice_item_taxes (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    supplier_invoice_item_id uuid NOT NULL,
    tax_type character varying(50) NOT NULL,
    cst character varying(10),
    csosn character varying(10),
    tax_origin integer NOT NULL,
    base_amount numeric(18,4) NOT NULL,
    rate numeric(5,2) NOT NULL,
    tax_amount numeric(18,4) NOT NULL,
    st_base_amount numeric(18,4) NOT NULL,
    st_rate numeric(5,2) NOT NULL,
    st_amount numeric(18,4) NOT NULL,
    additional_data_json text,
    tenant_id uuid NOT NULL,
    CONSTRAINT "PK_supplier_invoice_item_taxes" PRIMARY KEY (id),
    CONSTRAINT "FK_supplier_invoice_item_taxes_supplier_invoice_items_supplie~" FOREIGN KEY (supplier_invoice_item_id) REFERENCES supplier_invoice_items (id) ON DELETE CASCADE
);

CREATE TABLE supplier_invoice_product_mappings (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    supplier_id uuid NOT NULL,
    supplier_product_code character varying(150) NOT NULL,
    commercial_unit character varying(50) NOT NULL,
    product_id uuid NOT NULL,
    product_variant_id uuid,
    conversion_factor numeric(18,4) NOT NULL,
    status character varying(50) NOT NULL,
    mapping_source character varying(50) NOT NULL,
    confidence numeric(5,2) NOT NULL,
    approved_by uuid,
    approved_at timestamp with time zone,
    valid_from timestamp with time zone NOT NULL,
    invalidated_at timestamp with time zone,
    invalidated_by uuid,
    invalidation_reason text,
    version integer NOT NULL DEFAULT 1,
    tenant_id uuid NOT NULL,
    CONSTRAINT "PK_supplier_invoice_product_mappings" PRIMARY KEY (id),
    CONSTRAINT "FK_supplier_invoice_product_mappings_products_product_id" FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_supplier_invoice_product_mappings_product_variants_produc~" FOREIGN KEY (product_variant_id) REFERENCES product_variants (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_supplier_invoice_product_mappings_suppliers_supplier_id" FOREIGN KEY (supplier_id) REFERENCES suppliers (id) ON DELETE RESTRICT
);

CREATE TABLE supplier_invoice_divergences (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    supplier_invoice_id uuid NOT NULL,
    supplier_invoice_item_id uuid,
    purchase_order_id uuid,
    purchase_order_item_id uuid,
    divergence_type character varying(50) NOT NULL,
    severity character varying(50) NOT NULL,
    expected_value character varying(250),
    actual_value character varying(250),
    difference_value numeric(18,4),
    status character varying(50) NOT NULL,
    detected_at timestamp with time zone NOT NULL,
    resolved_by uuid,
    resolved_at timestamp with time zone,
    resolution_type character varying(50),
    resolution_reason text,
    was_override boolean NOT NULL DEFAULT FALSE,
    invoice_version integer NOT NULL DEFAULT 1,
    invalidated_at timestamp with time zone,
    invalidated_reason text,
    tenant_id uuid NOT NULL,
    CONSTRAINT "PK_supplier_invoice_divergences" PRIMARY KEY (id),
    CONSTRAINT "FK_supplier_invoice_divergences_purchase_order_items_purchas~" FOREIGN KEY (purchase_order_item_id) REFERENCES purchase_order_items (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_supplier_invoice_divergences_purchase_orders_purchase_ord~" FOREIGN KEY (purchase_order_id) REFERENCES purchase_orders (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_supplier_invoice_divergences_supplier_invoice_items_suppl~" FOREIGN KEY (supplier_invoice_item_id) REFERENCES supplier_invoice_items (id) ON DELETE CASCADE,
    CONSTRAINT "FK_supplier_invoice_divergences_supplier_invoices_supplier_i~" FOREIGN KEY (supplier_invoice_id) REFERENCES supplier_invoices (id) ON DELETE CASCADE
);

CREATE TABLE supplier_invoice_events (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    supplier_invoice_id uuid NOT NULL,
    access_key character varying(44) NOT NULL,
    event_type character varying(50) NOT NULL,
    event_sequence integer NOT NULL,
    event_code character varying(50) NOT NULL,
    event_status_code character varying(50) NOT NULL,
    event_description character varying(250) NOT NULL,
    protocol character varying(100) NOT NULL,
    event_date timestamp with time zone NOT NULL,
    registered_at timestamp with time zone NOT NULL,
    xml_file_id uuid NOT NULL,
    xml_hash character varying(64) NOT NULL,
    status character varying(50) NOT NULL,
    version integer NOT NULL DEFAULT 1,
    tenant_id uuid NOT NULL,
    CONSTRAINT "PK_supplier_invoice_events" PRIMARY KEY (id),
    CONSTRAINT "FK_supplier_invoice_events_supplier_invoice_xml_files_xml_fi~" FOREIGN KEY (xml_file_id) REFERENCES supplier_invoice_xml_files (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_supplier_invoice_events_supplier_invoices_supplier_invoic~" FOREIGN KEY (supplier_invoice_id) REFERENCES supplier_invoices (id) ON DELETE CASCADE
);

CREATE TABLE supplier_invoice_status_histories (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    supplier_invoice_id uuid NOT NULL,
    previous_status character varying(50) NOT NULL,
    next_status character varying(50) NOT NULL,
    changed_by uuid NOT NULL,
    changed_at timestamp with time zone NOT NULL DEFAULT (now()),
    reason character varying(500),
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_supplier_invoice_status_histories" PRIMARY KEY (id),
    CONSTRAINT "FK_supplier_invoice_status_histories_supplier_invoices_supplier_invoice_id" FOREIGN KEY (supplier_invoice_id) REFERENCES supplier_invoices (id) ON DELETE CASCADE
);

ALTER TABLE purchase_receipts ADD supplier_invoice_id uuid;

ALTER TABLE purchase_receipts ADD CONSTRAINT "FK_purchase_receipts_supplier_invoices_supplier_invoice_id" FOREIGN KEY (supplier_invoice_id) REFERENCES supplier_invoices (id) ON DELETE RESTRICT;

ALTER TABLE purchase_receipts ADD CONSTRAINT ck_purchase_receipt_supplier_invoice CHECK ((source_type = 'SUPPLIER_INVOICE' AND supplier_invoice_id IS NOT NULL) OR (source_type <> 'SUPPLIER_INVOICE'));

CREATE UNIQUE INDEX ux_purchase_receipts_supplier_invoice ON purchase_receipts (supplier_invoice_id) WHERE source_type = 'SUPPLIER_INVOICE';

CREATE UNIQUE INDEX ix_supplier_candidates_tenant_cnpj ON supplier_candidates (tenant_id, cnpj);

CREATE UNIQUE INDEX ix_supplier_invoice_import_jobs_tenant_idempotency ON supplier_invoice_import_jobs (tenant_id, idempotency_key);

CREATE UNIQUE INDEX ix_supplier_invoice_xml_files_tenant_hash ON supplier_invoice_xml_files (tenant_id, hash, is_original);

CREATE UNIQUE INDEX ix_supplier_invoice_xml_files_tenant_key ON supplier_invoice_xml_files (tenant_id, storage_key);

CREATE UNIQUE INDEX ix_supplier_invoice_product_mappings_tenant_mapping ON supplier_invoice_product_mappings (tenant_id, supplier_id, supplier_product_code, commercial_unit);

CREATE UNIQUE INDEX ix_supplier_invoice_events_tenant_key_seq ON supplier_invoice_events (tenant_id, access_key, event_type, event_sequence);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260731182500_AddSupplierInvoiceStage3', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE supplier_invoice_import_jobs ADD locked_by character varying(255);

ALTER TABLE supplier_invoice_import_jobs ADD locked_at timestamp with time zone;

ALTER TABLE supplier_invoice_import_jobs ADD lease_expires_at timestamp with time zone;

ALTER TABLE supplier_invoice_import_jobs ADD last_heartbeat_at timestamp with time zone;

ALTER TABLE supplier_invoice_import_jobs ADD max_attempts integer NOT NULL DEFAULT 5;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260803100500_AddSupplierInvoiceImportJobLeaseFields', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS purchase_cost_allocations CASCADE;
DROP TABLE IF EXISTS purchase_reconciliation_divergences CASCADE;
DROP TABLE IF EXISTS purchase_reconciliation_history CASCADE;
DROP TABLE IF EXISTS purchase_reconciliation_item_receipts CASCADE;
DROP TABLE IF EXISTS purchase_reconciliation_items CASCADE;
DROP TABLE IF EXISTS purchase_reconciliation_purchase_orders CASCADE;
DROP TABLE IF EXISTS purchase_reconciliation_receipts CASCADE;
DROP TABLE IF EXISTS purchase_reconciliations CASCADE;


CREATE TABLE purchase_cost_allocations (
    id uuid NOT NULL,
    purchase_reconciliation_id uuid NOT NULL,
    purchase_reconciliation_item_id uuid,
    cost_type text NOT NULL,
    allocation_method text NOT NULL,
    source_amount numeric(18,2) NOT NULL,
    allocated_amount numeric(18,2) NOT NULL,
    allocation_basis text,
    basis_value numeric(18,6) NOT NULL,
    percentage numeric(9,6) NOT NULL,
    is_manual boolean NOT NULL,
    version integer NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_purchase_cost_allocations" PRIMARY KEY (id)
);

CREATE INDEX "IX_purchase_cost_allocations_purchase_reconciliation_id" ON purchase_cost_allocations (purchase_reconciliation_id);

CREATE INDEX "IX_purchase_cost_allocations_purchase_reconciliation_item_id" ON purchase_cost_allocations (purchase_reconciliation_item_id);

CREATE TABLE purchase_reconciliation_divergences (
    id uuid NOT NULL,
    purchase_reconciliation_id uuid NOT NULL,
    purchase_reconciliation_item_id uuid,
    code text NOT NULL,
    category text NOT NULL,
    description text NOT NULL,
    severity text NOT NULL,
    status text NOT NULL,
    source_version integer NOT NULL,
    detected_at timestamp with time zone NOT NULL,
    detected_by uuid,
    resolution_type text,
    resolution_reason text,
    resolved_at timestamp with time zone,
    resolved_by uuid,
    was_override boolean NOT NULL,
    invalidation_reason text,
    invalidated_at timestamp with time zone,
    invalidated_by uuid,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_purchase_reconciliation_divergences" PRIMARY KEY (id)
);

CREATE INDEX "IX_purchase_reconciliation_divergences_purchase_reconciliatio~1" ON purchase_reconciliation_divergences (purchase_reconciliation_item_id);

CREATE INDEX "IX_purchase_reconciliation_divergences_purchase_reconciliation~" ON purchase_reconciliation_divergences (purchase_reconciliation_id);

CREATE TABLE purchase_reconciliation_history (
    id uuid NOT NULL,
    purchase_reconciliation_id uuid NOT NULL,
    from_status text NOT NULL,
    to_status text NOT NULL,
    action text NOT NULL,
    reason text,
    performed_by uuid NOT NULL,
    performed_at timestamp with time zone NOT NULL,
    correlation_id text,
    version integer NOT NULL,
    metadata_json jsonb,
    tenant_id uuid NOT NULL,
    CONSTRAINT "PK_purchase_reconciliation_history" PRIMARY KEY (id)
);

CREATE INDEX "IX_purchase_reconciliation_history_purchase_reconciliation_id" ON purchase_reconciliation_history (purchase_reconciliation_id);

CREATE TABLE purchase_reconciliation_item_receipts (
    id uuid NOT NULL,
    purchase_reconciliation_item_id uuid NOT NULL,
    purchase_receipt_item_id uuid NOT NULL,
    received_quantity numeric(18,6) NOT NULL,
    accepted_quantity numeric(18,6) NOT NULL,
    quarantine_quantity numeric(18,6) NOT NULL,
    rejected_quantity numeric(18,6) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_purchase_reconciliation_item_receipts" PRIMARY KEY (id),
    CONSTRAINT "FK_purchase_reconciliation_item_receipts_purchase_receipt_item~" FOREIGN KEY (purchase_receipt_item_id) REFERENCES purchase_receipt_items (id) ON DELETE CASCADE
);

CREATE INDEX "IX_purchase_reconciliation_item_receipts_purchase_receipt_item~" ON purchase_reconciliation_item_receipts (purchase_receipt_item_id);

CREATE INDEX "IX_purchase_reconciliation_item_receipts_purchase_reconciliati~" ON purchase_reconciliation_item_receipts (purchase_reconciliation_item_id);

CREATE TABLE purchase_reconciliation_items (
    id uuid NOT NULL,
    purchase_reconciliation_id uuid NOT NULL,
    product_id uuid,
    product_variant_id uuid,
    primary_purchase_order_item_id uuid,
    supplier_invoice_item_id uuid,
    product_name_snapshot text,
    variant_name_snapshot text,
    sku_snapshot text,
    gtin_snapshot text,
    supplier_code_snapshot text,
    commercial_unit_snapshot text,
    stock_unit_snapshot text,
    conversion_factor_snapshot numeric(18,6) NOT NULL,
    ordered_quantity numeric(18,6) NOT NULL,
    invoiced_quantity numeric(18,6) NOT NULL,
    received_quantity numeric(18,6) NOT NULL,
    accepted_quantity numeric(18,6) NOT NULL,
    quarantine_quantity numeric(18,6) NOT NULL,
    rejected_quantity numeric(18,6) NOT NULL,
    recognized_quantity numeric(18,6) NOT NULL,
    ordered_unit_price numeric(18,6) NOT NULL,
    invoiced_unit_price numeric(18,6) NOT NULL,
    recognized_unit_price numeric(18,6) NOT NULL,
    item_discount numeric(18,6) NOT NULL,
    item_additional_costs numeric(18,6) NOT NULL,
    final_unit_cost numeric(18,6) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_purchase_reconciliation_items" PRIMARY KEY (id),
    CONSTRAINT "FK_purchase_reconciliation_items_product_variants_product_vari~" FOREIGN KEY (product_variant_id) REFERENCES product_variants (id),
    CONSTRAINT "FK_purchase_reconciliation_items_products_product_id" FOREIGN KEY (product_id) REFERENCES products (id),
    CONSTRAINT "FK_purchase_reconciliation_items_purchase_order_items_primary_~" FOREIGN KEY (primary_purchase_order_item_id) REFERENCES purchase_order_items (id)
);

CREATE INDEX "IX_purchase_reconciliation_items_primary_purchase_order_item_id" ON purchase_reconciliation_items (primary_purchase_order_item_id);

CREATE INDEX "IX_purchase_reconciliation_items_product_id" ON purchase_reconciliation_items (product_id);

CREATE INDEX "IX_purchase_reconciliation_items_product_variant_id" ON purchase_reconciliation_items (product_variant_id);

CREATE INDEX "IX_purchase_reconciliation_items_purchase_reconciliation_id" ON purchase_reconciliation_items (purchase_reconciliation_id);

CREATE INDEX "IX_purchase_reconciliation_items_supplier_invoice_item_id" ON purchase_reconciliation_items (supplier_invoice_item_id);

CREATE TABLE purchase_reconciliation_purchase_orders (
    id uuid NOT NULL,
    branch_id uuid NOT NULL,
    purchase_reconciliation_id uuid NOT NULL,
    purchase_order_id uuid NOT NULL,
    is_primary boolean NOT NULL,
    linked_at timestamp with time zone NOT NULL,
    linked_by uuid,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_purchase_reconciliation_purchase_orders" PRIMARY KEY (id),
    CONSTRAINT "FK_purchase_reconciliation_purchase_orders_purchase_orders_pur~" FOREIGN KEY (purchase_order_id) REFERENCES purchase_orders (id) ON DELETE CASCADE
);

CREATE INDEX "IX_purchase_reconciliation_purchase_orders_purchase_order_id" ON purchase_reconciliation_purchase_orders (purchase_order_id);

CREATE INDEX "IX_purchase_reconciliation_purchase_orders_purchase_reconcilia~" ON purchase_reconciliation_purchase_orders (purchase_reconciliation_id);

CREATE UNIQUE INDEX "IX_purchase_reconciliation_purchase_orders_tenant_id_purchase_~" ON purchase_reconciliation_purchase_orders (tenant_id, purchase_reconciliation_id, purchase_order_id);

CREATE TABLE purchase_reconciliation_receipts (
    id uuid NOT NULL,
    branch_id uuid NOT NULL,
    purchase_reconciliation_id uuid NOT NULL,
    purchase_receipt_id uuid NOT NULL,
    is_active boolean NOT NULL,
    linked_at timestamp with time zone NOT NULL,
    linked_by uuid,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_purchase_reconciliation_receipts" PRIMARY KEY (id),
    CONSTRAINT "FK_purchase_reconciliation_receipts_purchase_receipts_purchase~" FOREIGN KEY (purchase_receipt_id) REFERENCES purchase_receipts (id) ON DELETE CASCADE
);

CREATE INDEX "IX_purchase_reconciliation_receipts_purchase_receipt_id" ON purchase_reconciliation_receipts (purchase_receipt_id);

CREATE INDEX "IX_purchase_reconciliation_receipts_purchase_reconciliation_id" ON purchase_reconciliation_receipts (purchase_reconciliation_id);

CREATE UNIQUE INDEX "IX_purchase_reconciliation_receipts_tenant_id_purchase_reconci~" ON purchase_reconciliation_receipts (tenant_id, purchase_reconciliation_id, purchase_receipt_id);

CREATE TABLE purchase_reconciliations (
    id uuid NOT NULL,
    branch_id uuid NOT NULL,
    supplier_id uuid NOT NULL,
    supplier_invoice_id uuid NOT NULL,
    reconciliation_cycle integer NOT NULL,
    number text NOT NULL,
    status text NOT NULL,
    version integer NOT NULL,
    primary_purchase_order_id uuid,
    creation_idempotency_key text,
    posting_id uuid,
    review_started_at timestamp with time zone,
    review_started_by uuid,
    submitted_for_approval_at timestamp with time zone,
    posted_at timestamp with time zone,
    posted_by uuid,
    reversed_at timestamp with time zone,
    reversed_by uuid,
    return_reason text,
    reversal_reason text,
    total_recognized_amount numeric(18,2) NOT NULL,
    total_discounts numeric(18,2) NOT NULL,
    total_freight numeric(18,2) NOT NULL,
    total_insurance numeric(18,2) NOT NULL,
    total_other_expenses numeric(18,2) NOT NULL,
    final_acquisition_cost numeric(18,2) NOT NULL,
    fiscal_validation_status text NOT NULL,
    fiscal_posting_status text NOT NULL,
    tax_review_status text NOT NULL,
    fiscal_provider_reference text,
    fiscal_metadata_json jsonb,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_purchase_reconciliations" PRIMARY KEY (id),
    CONSTRAINT "FK_purchase_reconciliations_purchase_orders_primary_purchase_o~" FOREIGN KEY (primary_purchase_order_id) REFERENCES purchase_orders (id),
    CONSTRAINT "FK_purchase_reconciliations_suppliers_supplier_id" FOREIGN KEY (supplier_id) REFERENCES suppliers (id) ON DELETE CASCADE
);

CREATE INDEX "IX_purchase_reconciliations_primary_purchase_order_id" ON purchase_reconciliations (primary_purchase_order_id);

CREATE INDEX "IX_purchase_reconciliations_supplier_id" ON purchase_reconciliations (supplier_id);

CREATE INDEX "IX_purchase_reconciliations_supplier_invoice_id" ON purchase_reconciliations (supplier_invoice_id);

CREATE UNIQUE INDEX "IX_purchase_reconciliations_tenant_id_branch_id_number" ON purchase_reconciliations (tenant_id, branch_id, number);

CREATE INDEX "IX_purchase_reconciliations_tenant_id_branch_id_status" ON purchase_reconciliations (tenant_id, branch_id, status);

CREATE INDEX "IX_purchase_reconciliations_tenant_id_created_at" ON purchase_reconciliations (tenant_id, created_at);

CREATE INDEX "IX_purchase_reconciliations_tenant_id_status_updated_at" ON purchase_reconciliations (tenant_id, status, updated_at);

CREATE INDEX "IX_purchase_reconciliations_tenant_id_supplier_id" ON purchase_reconciliations (tenant_id, supplier_id);

CREATE UNIQUE INDEX "IX_purchase_reconciliations_tenant_id_supplier_invoice_id_reco~" ON purchase_reconciliations (tenant_id, supplier_invoice_id, reconciliation_cycle);

CREATE INDEX "IX_purchase_reconciliations_tenant_id_updated_at" ON purchase_reconciliations (tenant_id, updated_at);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260804180540_AddPurchaseReconciliationPhase4_1', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE purchase_reconciliation_divergences ALTER COLUMN source_version TYPE bigint;

ALTER TABLE purchase_reconciliation_divergences ADD absolute_difference numeric;

ALTER TABLE purchase_reconciliation_divergences ADD actual_value numeric;

ALTER TABLE purchase_reconciliation_divergences ADD blocks_approval boolean NOT NULL DEFAULT FALSE;

ALTER TABLE purchase_reconciliation_divergences ADD engine_version bigint NOT NULL DEFAULT 0;

ALTER TABLE purchase_reconciliation_divergences ADD expected_value numeric;

ALTER TABLE purchase_reconciliation_divergences ADD is_active boolean NOT NULL DEFAULT FALSE;

ALTER TABLE purchase_reconciliation_divergences ADD percentage_difference numeric;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260804200249_AddPurchaseReconciliationDivergenceQuantitativeFields', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE purchase_cost_allocations DROP COLUMN percentage;

ALTER TABLE purchase_reconciliations RENAME COLUMN total_other_expenses TO recognized_other_expenses_amount;

ALTER TABLE purchase_reconciliations RENAME COLUMN total_insurance TO recognized_insurance_amount;

ALTER TABLE purchase_reconciliations RENAME COLUMN total_freight TO recognized_freight_amount;

ALTER TABLE purchase_reconciliations RENAME COLUMN total_discounts TO recognized_discount_amount;

ALTER TABLE purchase_reconciliation_items RENAME COLUMN item_discount TO unit_weight_snapshot;

ALTER TABLE purchase_reconciliation_items RENAME COLUMN item_additional_costs TO total_weight_snapshot;

ALTER TABLE purchase_cost_allocations RENAME COLUMN is_manual TO is_residual_adjustment;

ALTER TABLE purchase_cost_allocations RENAME COLUMN basis_value TO fractional_remainder;

ALTER TABLE purchase_cost_allocations RENAME COLUMN allocation_basis TO reason;

ALTER TABLE purchase_reconciliations ADD cost_calculated_at timestamp with time zone;

ALTER TABLE purchase_reconciliations ADD cost_calculated_by uuid;

ALTER TABLE purchase_reconciliations ADD cost_composition_hash text;

ALTER TABLE purchase_reconciliations ADD cost_composition_status text NOT NULL DEFAULT '';

ALTER TABLE purchase_reconciliations ADD cost_composition_version integer NOT NULL DEFAULT 0;

ALTER TABLE purchase_reconciliations ADD invoice_discount_amount numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_reconciliations ADD invoice_freight_amount numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_reconciliations ADD invoice_insurance_amount numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_reconciliations ADD invoice_other_expenses_amount numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_reconciliations ADD recognized_bonus_amount numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_reconciliation_items ADD allocated_bonus numeric(18,6) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_reconciliation_items ADD allocated_freight numeric(18,6) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_reconciliation_items ADD allocated_global_discount numeric(18,6) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_reconciliation_items ADD allocated_insurance numeric(18,6) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_reconciliation_items ADD allocated_other_expenses numeric(18,6) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_reconciliation_items ADD base_item_amount numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_reconciliation_items ADD cost_snapshot_version integer NOT NULL DEFAULT 0;

ALTER TABLE purchase_reconciliation_items ADD final_item_acquisition_cost numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_reconciliation_items ADD weight_captured_at timestamp with time zone;

ALTER TABLE purchase_reconciliation_items ADD weight_source text;

ALTER TABLE purchase_reconciliation_items ADD weight_unit_snapshot text;

ALTER TABLE purchase_cost_allocations ALTER COLUMN allocated_amount TYPE numeric(18,6);

ALTER TABLE purchase_cost_allocations ADD allocation_basis_value numeric(18,6) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_cost_allocations ADD calculated_raw_amount numeric(18,6) NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_cost_allocations ADD invalidated_at timestamp with time zone;

ALTER TABLE purchase_cost_allocations ADD invalidated_reason text;

ALTER TABLE purchase_cost_allocations ADD manual_amount numeric(18,2);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260805190937_Phase43_CostComposition', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE purchase_cost_allocations RENAME COLUMN invalidated_reason TO invalidation_reason;

ALTER TABLE purchase_reconciliation_items ADD bonus_quantity numeric NOT NULL DEFAULT 0.0;

ALTER TABLE purchase_cost_allocations ADD cost_composition_version integer NOT NULL DEFAULT 0;

ALTER TABLE purchase_cost_allocations ADD invalidated_by uuid;

ALTER TABLE purchase_cost_allocations ADD status text NOT NULL DEFAULT '';

ALTER TABLE purchase_cost_allocations ADD superseded_by_version integer;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260806124226_Phase43_CostCompositionFinal', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS purchase_financial_installments CASCADE;
DROP TABLE IF EXISTS purchase_financial_plan_history CASCADE;
DROP TABLE IF EXISTS purchase_financial_plans CASCADE;


ALTER TABLE financial_payables DROP CONSTRAINT ck_financial_payables_source;

CREATE TABLE purchase_financial_plans (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    purchase_reconciliation_id uuid NOT NULL,
    supplier_id uuid NOT NULL,
    status character varying(50) NOT NULL,
    payment_term_type character varying(50) NOT NULL,
    installment_count integer NOT NULL,
    first_due_date timestamp with time zone,
    interval_days integer NOT NULL,
    chart_of_account_id uuid,
    cost_center_id uuid,
    payment_method_id uuid,
    financial_account_id uuid,
    gross_amount numeric(18,2) NOT NULL,
    additional_expenses_amount numeric(18,2) NOT NULL,
    discount_amount numeric(18,2) NOT NULL,
    bonus_amount numeric(18,2) NOT NULL,
    net_payable_amount numeric(18,2) NOT NULL,
    version bigint NOT NULL,
    plan_hash character varying(255),
    confirmed_at timestamp with time zone,
    confirmed_by uuid,
    invalidated_at timestamp with time zone,
    invalidated_by uuid,
    invalidation_reason character varying(1000),
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_purchase_financial_plans" PRIMARY KEY (id),
    CONSTRAINT "FK_purchase_financial_plans_purchase_reconciliations_purchase_~" FOREIGN KEY (purchase_reconciliation_id) REFERENCES purchase_reconciliations (id) ON DELETE CASCADE
);

CREATE TABLE purchase_financial_installments (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    purchase_financial_plan_id uuid NOT NULL,
    sequence integer NOT NULL,
    due_date timestamp with time zone NOT NULL,
    amount numeric(18,2) NOT NULL,
    payment_method_id uuid,
    financial_account_id uuid,
    notes character varying(1000),
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_purchase_financial_installments" PRIMARY KEY (id),
    CONSTRAINT "FK_purchase_financial_installments_purchase_financial_plans_pu~" FOREIGN KEY (purchase_financial_plan_id) REFERENCES purchase_financial_plans (id) ON DELETE CASCADE
);

CREATE TABLE purchase_financial_plan_history (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    purchase_financial_plan_id uuid NOT NULL,
    action character varying(100) NOT NULL,
    version bigint NOT NULL,
    performed_at timestamp with time zone NOT NULL,
    performed_by uuid,
    details character varying(2000),
    CONSTRAINT "PK_purchase_financial_plan_history" PRIMARY KEY (id),
    CONSTRAINT "FK_purchase_financial_plan_history_purchase_financial_plans_pu~" FOREIGN KEY (purchase_financial_plan_id) REFERENCES purchase_financial_plans (id) ON DELETE CASCADE
);

ALTER TABLE financial_payables ADD CONSTRAINT ck_financial_payables_source CHECK ("source" IN ('migration', 'manual', 'sale', 'PURCHASE_RECONCILIATION'));

CREATE UNIQUE INDEX "IX_purchase_financial_installments_purchase_financial_plan_id_~" ON purchase_financial_installments (purchase_financial_plan_id, sequence);

CREATE INDEX "IX_purchase_financial_plan_history_purchase_financial_plan_id" ON purchase_financial_plan_history (purchase_financial_plan_id);

CREATE UNIQUE INDEX "IX_purchase_financial_plans_purchase_reconciliation_id" ON purchase_financial_plans (purchase_reconciliation_id);

CREATE UNIQUE INDEX "IX_purchase_financial_plans_tenant_id_purchase_reconciliation_~" ON purchase_financial_plans (tenant_id, purchase_reconciliation_id);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260806190613_Phase44_45_FinancialPlanAndReconciliation', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE stock_balances DROP CONSTRAINT IF EXISTS fk_stock_balances_product_variants_product_variant_id;

ALTER TABLE stock_balances DROP CONSTRAINT IF EXISTS ck_stock_balances_blocked_qty_non_negative;

ALTER TABLE stock_balances DROP CONSTRAINT IF EXISTS ck_stock_balances_consigned_qty_non_negative;

ALTER TABLE stock_balances DROP CONSTRAINT IF EXISTS ck_stock_balances_in_conditional_qty_non_negative;

ALTER TABLE stock_balances DROP CONSTRAINT IF EXISTS ck_stock_balances_in_transfer_qty_non_negative;

ALTER TABLE stock_balances DROP CONSTRAINT IF EXISTS ck_stock_balances_physical_qty_non_negative;

ALTER TABLE stock_balances DROP CONSTRAINT IF EXISTS ck_stock_balances_reserved_qty_non_negative;

DROP INDEX IF EXISTS ix_stock_movements_tenant_branch_created_at_desc;

DROP INDEX IF EXISTS ix_stock_balances_tenant_branch;

DROP INDEX IF EXISTS ux_stock_balances_tenant_branch_product;

ALTER TABLE stock_movements DROP COLUMN IF EXISTS original_stock_movement_id;

ALTER TABLE stock_balances DROP COLUMN IF EXISTS blocked_qty;

ALTER TABLE stock_balances DROP COLUMN IF EXISTS consigned_qty;

ALTER TABLE stock_movements RENAME COLUMN purchase_receipt_reversal_id TO reversal_of_movement_id;

ALTER TABLE stock_movements RENAME COLUMN quantity_delta TO reserved_delta;

ALTER TABLE stock_movements RENAME COLUMN quantity_before TO reserved_before;

ALTER TABLE stock_movements RENAME COLUMN quantity_after TO reserved_after;

ALTER TABLE stock_movements RENAME COLUMN movement_operation_key TO correlation_id;

ALTER TABLE stock_balances RENAME COLUMN reserved_qty TO reserved_quantity;

ALTER TABLE stock_balances RENAME COLUMN physical_qty TO physical_quantity;

ALTER TABLE stock_balances RENAME COLUMN in_transfer_qty TO quarantine_quantity;

ALTER TABLE stock_balances RENAME COLUMN in_conditional_qty TO blocked_quantity;

ALTER TABLE stock_balances ADD warehouse_id uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';

ALTER TABLE stock_balances ADD legacy_in_transfer_quantity numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE stock_balances ADD legacy_in_conditional_quantity numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE stock_balances ADD legacy_consigned_quantity numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE stock_movements ADD warehouse_id uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';

ALTER TABLE stock_movements ADD source_module text;

ALTER TABLE stock_movements ADD quarantine_delta numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE stock_movements ADD quarantine_before numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE stock_movements ADD quarantine_after numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE stock_movements ADD posting_id text;

ALTER TABLE stock_movements ADD physical_delta numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE stock_movements ADD physical_before numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE stock_movements ADD physical_after numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE stock_movements ADD blocked_delta numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE stock_movements ADD blocked_before numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE stock_movements ADD blocked_after numeric(18,2) NOT NULL DEFAULT 0.0;

ALTER TABLE stock_balances ADD CONSTRAINT ck_stock_balances_reserved_qty_non_negative CHECK ("reserved_quantity" >= 0);

ALTER TABLE stock_balances ADD CONSTRAINT ck_stock_balances_quarantine_qty_non_negative CHECK ("quarantine_quantity" >= 0);

ALTER TABLE stock_balances ADD CONSTRAINT ck_stock_balances_physical_qty_non_negative CHECK ("physical_quantity" >= 0);

ALTER TABLE stock_balances ADD CONSTRAINT ck_stock_balances_blocked_qty_non_negative CHECK ("blocked_quantity" >= 0);

CREATE UNIQUE INDEX ux_stock_balances_without_variant ON stock_balances (tenant_id, warehouse_id, product_id) WHERE product_variant_id IS NULL;

CREATE UNIQUE INDEX ux_stock_balances_with_variant ON stock_balances (tenant_id, warehouse_id, product_id, product_variant_id) WHERE product_variant_id IS NOT NULL;

CREATE INDEX "IX_stock_balances_warehouse_id" ON stock_balances (warehouse_id);

CREATE INDEX ix_stock_balances_tenant_branch_warehouse ON stock_balances (tenant_id, branch_id, warehouse_id);

CREATE UNIQUE INDEX ux_stock_movements_idempotency ON stock_movements (tenant_id, source_module, correlation_id) WHERE correlation_id IS NOT NULL;

CREATE INDEX "IX_stock_movements_warehouse_id" ON stock_movements (warehouse_id);

CREATE INDEX ix_stock_movements_tenant_branch_warehouse_created_at_desc ON stock_movements (tenant_id, branch_id, warehouse_id, created_at);


                -- Criar um armazém para cada filial que não tem armazém
                INSERT INTO warehouses (id, tenant_id, branch_id, name, type, is_active, created_at, updated_at)
                SELECT gen_random_uuid(), tenant_id, id, 'Armazém Padrão', 'STANDARD', true, NOW(), NOW()
                FROM branches
                WHERE NOT EXISTS (SELECT 1 FROM warehouses w WHERE w.branch_id = branches.id);

                -- Atualizar o warehouse_id nos movimentos e saldos com o armazém da filial correspondente
                UPDATE stock_movements sm SET warehouse_id = (SELECT w.id FROM warehouses w WHERE w.branch_id = sm.branch_id LIMIT 1) WHERE warehouse_id = '00000000-0000-0000-0000-000000000000';
                UPDATE stock_balances sb SET warehouse_id = (SELECT w.id FROM warehouses w WHERE w.branch_id = sb.branch_id LIMIT 1) WHERE warehouse_id = '00000000-0000-0000-0000-000000000000';
            

ALTER TABLE stock_movements ADD CONSTRAINT fk_stock_movements_warehouses_warehouse_id FOREIGN KEY (warehouse_id) REFERENCES warehouses (id) ON DELETE CASCADE;

ALTER TABLE stock_balances ADD CONSTRAINT fk_stock_balances_warehouses_warehouse_id FOREIGN KEY (warehouse_id) REFERENCES warehouses (id) ON DELETE CASCADE;

ALTER TABLE stock_balances ADD CONSTRAINT fk_stock_balances_product_variants_product_variant_id FOREIGN KEY (product_variant_id) REFERENCES product_variants (id);

ALTER TABLE customers ADD COLUMN IF NOT EXISTS origin_branch_id uuid;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260810181928_AddStockMovementDeltas', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE customers DROP CONSTRAINT ck_customers_cpf_cnpj_digits;

ALTER TABLE customers ADD CONSTRAINT ck_customers_cpf_cnpj_digits CHECK ("cpf" IS NULL OR "cpf" ~ '^[0-9]{11}$' OR "cpf" ~ '^[0-9]{14}$' OR "cpf" LIKE 'v1:%');

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260811144150_FixCpfConstraint', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS stock_transfer_items CASCADE;
DROP TABLE IF EXISTS stock_transfers CASCADE;
DROP TABLE IF EXISTS stock_reservations CASCADE;


CREATE TABLE stock_reservations (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    warehouse_id uuid NOT NULL,
    product_id uuid NOT NULL,
    product_variant_id uuid,
    quantity numeric(18,4) NOT NULL,
    consumed_quantity numeric(18,4) NOT NULL,
    released_quantity numeric(18,4) NOT NULL,
    status character varying(50) NOT NULL,
    reference_type character varying(100) NOT NULL,
    reference_id uuid NOT NULL,
    customer_id uuid,
    expires_at timestamp with time zone,
    created_by uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    released_by uuid,
    released_at timestamp with time zone,
    correlation_id character varying(100),
    version bigint NOT NULL,
    CONSTRAINT "PK_stock_reservations" PRIMARY KEY (id)
);

CREATE TABLE stock_transfers (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    transfer_number character varying(50) NOT NULL,
    origin_branch_id uuid NOT NULL,
    origin_warehouse_id uuid NOT NULL,
    destination_branch_id uuid NOT NULL,
    destination_warehouse_id uuid NOT NULL,
    status character varying(50) NOT NULL,
    requested_by uuid,
    requested_at timestamp with time zone,
    approved_by uuid,
    approved_at timestamp with time zone,
    dispatched_by uuid,
    dispatched_at timestamp with time zone,
    received_by uuid,
    received_at timestamp with time zone,
    reason character varying(255),
    notes text,
    created_at timestamp with time zone NOT NULL,
    updated_at timestamp with time zone NOT NULL,
    version bigint NOT NULL,
    CONSTRAINT "PK_stock_transfers" PRIMARY KEY (id)
);

CREATE TABLE stock_transfer_items (
    id uuid NOT NULL,
    stock_transfer_id uuid NOT NULL,
    product_id uuid NOT NULL,
    product_variant_id uuid,
    requested_quantity numeric(18,4) NOT NULL,
    approved_quantity numeric(18,4) NOT NULL,
    dispatched_quantity numeric(18,4) NOT NULL,
    received_quantity numeric(18,4) NOT NULL,
    rejected_quantity numeric(18,4) NOT NULL,
    CONSTRAINT "PK_stock_transfer_items" PRIMARY KEY (id),
    CONSTRAINT "FK_stock_transfer_items_stock_transfers_stock_transfer_id" FOREIGN KEY (stock_transfer_id) REFERENCES stock_transfers (id) ON DELETE CASCADE
);

CREATE INDEX "IX_stock_reservations_tenant_id" ON stock_reservations (tenant_id);

CREATE INDEX "IX_stock_reservations_tenant_id_branch_id" ON stock_reservations (tenant_id, branch_id);

CREATE INDEX "IX_stock_reservations_tenant_id_product_id" ON stock_reservations (tenant_id, product_id);

CREATE INDEX "IX_stock_reservations_tenant_id_reference_id" ON stock_reservations (tenant_id, reference_id);

CREATE INDEX "IX_stock_reservations_tenant_id_status" ON stock_reservations (tenant_id, status);

CREATE INDEX "IX_stock_transfer_items_stock_transfer_id" ON stock_transfer_items (stock_transfer_id);

CREATE INDEX "IX_stock_transfers_tenant_id_destination_branch_id" ON stock_transfers (tenant_id, destination_branch_id);

CREATE INDEX "IX_stock_transfers_tenant_id_origin_branch_id" ON stock_transfers (tenant_id, origin_branch_id);

CREATE INDEX "IX_stock_transfers_tenant_id_status" ON stock_transfers (tenant_id, status);

CREATE UNIQUE INDEX "IX_stock_transfers_tenant_id_transfer_number" ON stock_transfers (tenant_id, transfer_number);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260811193719_AddStockSprint2Entities', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS stock_inventory_counts CASCADE;
DROP TABLE IF EXISTS stock_inventory_scopes CASCADE;
DROP TABLE IF EXISTS stock_inventory_status_histories CASCADE;
DROP TABLE IF EXISTS stock_inventory_items CASCADE;
DROP TABLE IF EXISTS stock_inventories CASCADE;


ALTER TABLE stock_movements ADD ledger_sequence bigint GENERATED BY DEFAULT AS IDENTITY;

CREATE TABLE stock_inventories (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    warehouse_id uuid,
    inventory_number character varying(50) NOT NULL,
    status character varying(50) NOT NULL DEFAULT 'DRAFT',
    name character varying(150) NOT NULL,
    planned_date timestamp with time zone,
    snapshot_at timestamp with time zone,
    snapshot_ledger_sequence bigint,
    posted_at timestamp with time zone,
    cancel_reason character varying(500),
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_stock_inventories" PRIMARY KEY (id),
    CONSTRAINT "FK_stock_inventories_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_stock_inventories_warehouses_warehouse_id" FOREIGN KEY (warehouse_id) REFERENCES warehouses (id) ON DELETE RESTRICT
);

CREATE TABLE stock_inventory_items (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    inventory_id uuid NOT NULL,
    product_id uuid NOT NULL,
    product_variant_id uuid,
    is_unexpected boolean NOT NULL,
    snapshot_quantity numeric(18,2) NOT NULL,
    snapshot_at timestamp with time zone,
    snapshot_ledger_sequence bigint,
    final_counted_quantity numeric(18,2),
    final_counted_at timestamp with time zone,
    expected_at_final_count numeric(18,2),
    difference_quantity numeric(18,2),
    adjustment_movement_id uuid,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_stock_inventory_items" PRIMARY KEY (id),
    CONSTRAINT "FK_stock_inventory_items_product_variants_product_variant_id" FOREIGN KEY (product_variant_id) REFERENCES product_variants (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_stock_inventory_items_products_product_id" FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_stock_inventory_items_stock_inventories_inventory_id" FOREIGN KEY (inventory_id) REFERENCES stock_inventories (id) ON DELETE CASCADE
);

CREATE TABLE stock_inventory_scopes (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    inventory_id uuid NOT NULL,
    scope_type character varying(50) NOT NULL,
    category_id uuid,
    brand_id uuid,
    product_ids uuid[],
    include_items_with_zero_balance boolean NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_stock_inventory_scopes" PRIMARY KEY (id),
    CONSTRAINT "FK_stock_inventory_scopes_stock_inventories_inventory_id" FOREIGN KEY (inventory_id) REFERENCES stock_inventories (id) ON DELETE CASCADE
);

CREATE TABLE stock_inventory_status_histories (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    inventory_id uuid NOT NULL,
    from_status character varying(50) NOT NULL,
    to_status character varying(50) NOT NULL,
    reason character varying(500),
    changed_by_user_id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_stock_inventory_status_histories" PRIMARY KEY (id),
    CONSTRAINT "FK_stock_inventory_status_histories_stock_inventories_inventor~" FOREIGN KEY (inventory_id) REFERENCES stock_inventories (id) ON DELETE CASCADE
);

CREATE TABLE stock_inventory_counts (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    inventory_item_id uuid NOT NULL,
    count_number integer NOT NULL,
    counted_quantity numeric(18,2) NOT NULL,
    counted_by_user_id uuid NOT NULL,
    counted_at timestamp with time zone NOT NULL,
    notes character varying(500),
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_stock_inventory_counts" PRIMARY KEY (id),
    CONSTRAINT "FK_stock_inventory_counts_stock_inventory_items_inventory_item~" FOREIGN KEY (inventory_item_id) REFERENCES stock_inventory_items (id) ON DELETE CASCADE
);

CREATE UNIQUE INDEX ux_stock_movements_ledger_sequence ON stock_movements (ledger_sequence);

CREATE INDEX "IX_stock_inventories_branch_id" ON stock_inventories (branch_id);

CREATE INDEX ix_stock_inventories_tenant_id ON stock_inventories (tenant_id);

CREATE INDEX "IX_stock_inventories_warehouse_id" ON stock_inventories (warehouse_id);

CREATE UNIQUE INDEX ux_stock_inventories_number ON stock_inventories (tenant_id, inventory_number);

CREATE INDEX ix_stock_inventory_counts_item_id ON stock_inventory_counts (inventory_item_id);

CREATE INDEX ix_stock_inventory_items_inventory_id ON stock_inventory_items (inventory_id);

CREATE INDEX "IX_stock_inventory_items_product_id" ON stock_inventory_items (product_id);

CREATE INDEX "IX_stock_inventory_items_product_variant_id" ON stock_inventory_items (product_variant_id);

CREATE UNIQUE INDEX ux_stock_inventory_items_product ON stock_inventory_items (inventory_id, product_id, product_variant_id);

CREATE UNIQUE INDEX "IX_stock_inventory_scopes_inventory_id" ON stock_inventory_scopes (inventory_id);

CREATE INDEX ix_stock_inventory_status_histories_inventory_id ON stock_inventory_status_histories (inventory_id);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260812193208_AddLedgerSequence', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS quote_event_logs CASCADE;
DROP TABLE IF EXISTS quote_items CASCADE;
DROP TABLE IF EXISTS quote_sequences CASCADE;
DROP TABLE IF EXISTS quotes CASCADE;


CREATE TABLE quote_sequences (
    tenant_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    year integer NOT NULL,
    current_value bigint NOT NULL,
    CONSTRAINT "PK_quote_sequences" PRIMARY KEY (tenant_id, branch_id, year)
);

CREATE TABLE quotes (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    customer_id uuid,
    prospect_name_snapshot text,
    prospect_contact_snapshot text,
    seller_id uuid NOT NULL,
    quote_number character varying(50) NOT NULL,
    status character varying(50) NOT NULL,
    valid_until timestamp with time zone,
    version bigint NOT NULL,
    payment_terms_snapshot text,
    convention_snapshot text,
    external_observation text,
    global_discount_type character varying(50) NOT NULL,
    global_discount_value numeric(12,4) NOT NULL,
    subtotal_amount numeric(12,2) NOT NULL,
    global_discount_amount numeric(12,2) NOT NULL,
    total_amount numeric(12,2) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_quotes" PRIMARY KEY (id),
    CONSTRAINT "FK_quotes_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_quotes_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE SET NULL,
    CONSTRAINT "FK_quotes_users_seller_id" FOREIGN KEY (seller_id) REFERENCES users (id) ON DELETE RESTRICT
);

CREATE TABLE quote_event_logs (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    quote_id uuid NOT NULL,
    event_type character varying(50) NOT NULL,
    user_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    occurred_at timestamp with time zone NOT NULL,
    from_status character varying(50),
    to_status character varying(50),
    reason text,
    metadata jsonb,
    CONSTRAINT "PK_quote_event_logs" PRIMARY KEY (id),
    CONSTRAINT "FK_quote_event_logs_quotes_quote_id" FOREIGN KEY (quote_id) REFERENCES quotes (id) ON DELETE CASCADE
);

CREATE TABLE quote_items (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    quote_id uuid NOT NULL,
    product_id uuid,
    product_variant_id uuid,
    product_name_snapshot character varying(255) NOT NULL,
    variant_name_snapshot text,
    sku_snapshot text,
    unit_price_snapshot numeric(12,2) NOT NULL,
    quantity numeric(12,3) NOT NULL,
    discount_type character varying(50) NOT NULL,
    discount_value numeric(12,4) NOT NULL,
    gross_line_amount numeric(12,2) NOT NULL,
    discount_amount numeric(12,2) NOT NULL,
    line_total numeric(12,2) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_quote_items" PRIMARY KEY (id),
    CONSTRAINT "FK_quote_items_product_variants_product_variant_id" FOREIGN KEY (product_variant_id) REFERENCES product_variants (id) ON DELETE SET NULL,
    CONSTRAINT "FK_quote_items_products_product_id" FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE SET NULL,
    CONSTRAINT "FK_quote_items_quotes_quote_id" FOREIGN KEY (quote_id) REFERENCES quotes (id) ON DELETE CASCADE
);

CREATE INDEX ix_quote_event_logs_quote_occurred ON quote_event_logs (quote_id, occurred_at);

CREATE INDEX "IX_quote_items_product_id" ON quote_items (product_id);

CREATE INDEX "IX_quote_items_product_variant_id" ON quote_items (product_variant_id);

CREATE INDEX "IX_quote_items_quote_id" ON quote_items (quote_id);

CREATE INDEX "IX_quotes_branch_id" ON quotes (branch_id);

CREATE INDEX "IX_quotes_customer_id" ON quotes (customer_id);

CREATE INDEX "IX_quotes_seller_id" ON quotes (seller_id);

CREATE INDEX ix_quotes_tenant_branch_created_at ON quotes (tenant_id, branch_id, created_at);

CREATE INDEX ix_quotes_tenant_id ON quotes (tenant_id);

CREATE UNIQUE INDEX ux_quotes_tenant_branch_number ON quotes (tenant_id, branch_id, quote_number);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260818195615_Phase3_Quotes', '10.0.4');

COMMIT;

START TRANSACTION;

DROP TABLE IF EXISTS service_order_remakes CASCADE;
DROP TABLE IF EXISTS service_order_lenses CASCADE;
DROP TABLE IF EXISTS service_order_lab_trackings CASCADE;
DROP TABLE IF EXISTS service_order_inspections CASCADE;
DROP TABLE IF EXISTS service_order_event_logs CASCADE;
DROP TABLE IF EXISTS optical_service_orders CASCADE;
DROP TABLE IF EXISTS optical_service_order_sequences CASCADE;


CREATE TABLE optical_service_order_sequences (
    tenant_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    year integer NOT NULL,
    last_number integer NOT NULL,
    CONSTRAINT "PK_optical_service_order_sequences" PRIMARY KEY (tenant_id, branch_id, year)
);

CREATE TABLE optical_service_orders (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    order_number text NOT NULL,
    customer_id uuid NOT NULL,
    quote_id uuid,
    sale_id uuid,
    status text NOT NULL,
    hold_previous_status text,
    expected_delivery_at timestamp with time zone,
    delivered_at timestamp with time zone,
    version bigint NOT NULL,
    prescription_date date,
    expiry_date date,
    prescriber_name text,
    prescriber_registration text,
    notes text,
    source_prescription_id uuid,
    right_eye_sphere numeric(6,2) NOT NULL,
    right_eye_cylinder numeric(6,2) NOT NULL,
    right_eye_axis integer,
    right_eye_addition numeric(6,2) NOT NULL,
    right_eye_prism_horizontal numeric(6,2),
    right_eye_prism_horizontal_base text,
    right_eye_prism_vertical numeric(6,2),
    right_eye_prism_vertical_base text,
    left_eye_sphere numeric(6,2) NOT NULL,
    left_eye_cylinder numeric(6,2) NOT NULL,
    left_eye_axis integer,
    left_eye_addition numeric(6,2) NOT NULL,
    left_eye_prism_horizontal numeric(6,2),
    left_eye_prism_horizontal_base text,
    left_eye_prism_vertical numeric(6,2),
    left_eye_prism_vertical_base text,
    measurements_dnp_right numeric(6,2),
    measurements_dnp_left numeric(6,2),
    measurements_binocular_pd numeric(6,2),
    measurements_right_height numeric(6,2),
    measurements_left_height numeric(6,2),
    measurements_near_pd numeric(6,2),
    frame_source text NOT NULL,
    frame_product_id uuid,
    frame_product_variant_id uuid,
    frame_brand text,
    frame_model text,
    frame_reference text,
    frame_sku text,
    frame_color text,
    frame_material text,
    frame_shape text,
    frame_measure_a numeric(6,2),
    frame_measure_b numeric(6,2),
    frame_dbl numeric(6,2),
    frame_ed numeric(6,2),
    frame_temple_length numeric(6,2),
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_optical_service_orders" PRIMARY KEY (id),
    CONSTRAINT "FK_optical_service_orders_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_optical_service_orders_product_variants_frame_product_varia~" FOREIGN KEY (frame_product_variant_id) REFERENCES product_variants (id) ON DELETE SET NULL,
    CONSTRAINT "FK_optical_service_orders_products_frame_product_id" FOREIGN KEY (frame_product_id) REFERENCES products (id) ON DELETE SET NULL,
    CONSTRAINT "FK_optical_service_orders_quotes_quote_id" FOREIGN KEY (quote_id) REFERENCES quotes (id) ON DELETE SET NULL,
    CONSTRAINT "FK_optical_service_orders_sales_sale_id" FOREIGN KEY (sale_id) REFERENCES sales (id)
);

CREATE TABLE service_order_event_logs (
    id uuid NOT NULL,
    optical_service_order_id uuid NOT NULL,
    event_type text NOT NULL,
    occurred_at timestamp with time zone NOT NULL,
    user_id uuid NOT NULL,
    details text NOT NULL,
    metadata_json jsonb,
    CONSTRAINT "PK_service_order_event_logs" PRIMARY KEY (id),
    CONSTRAINT "FK_service_order_event_logs_optical_service_orders_optical_ser~" FOREIGN KEY (optical_service_order_id) REFERENCES optical_service_orders (id) ON DELETE CASCADE
);

CREATE TABLE service_order_inspections (
    id uuid NOT NULL,
    optical_service_order_id uuid NOT NULL,
    inspected_at timestamp with time zone NOT NULL,
    inspected_by_user_id uuid NOT NULL,
    attempt_number integer NOT NULL,
    outcome text NOT NULL,
    right_eye_sphere numeric(6,2),
    right_eye_cylinder numeric(6,2),
    right_eye_axis integer,
    right_eye_addition numeric(6,2),
    left_eye_sphere numeric(6,2),
    left_eye_cylinder numeric(6,2),
    left_eye_axis integer,
    left_eye_addition numeric(6,2),
    right_dnp numeric(6,2),
    left_dnp numeric(6,2),
    right_height numeric(6,2),
    left_height numeric(6,2),
    checklist_json text,
    CONSTRAINT "PK_service_order_inspections" PRIMARY KEY (id),
    CONSTRAINT "FK_service_order_inspections_optical_service_orders_optical_se~" FOREIGN KEY (optical_service_order_id) REFERENCES optical_service_orders (id) ON DELETE CASCADE
);

CREATE TABLE service_order_lab_trackings (
    id uuid NOT NULL,
    lab_supplier_id uuid,
    external_order_number text,
    sent_at timestamp with time zone,
    expected_at timestamp with time zone,
    returned_at timestamp with time zone,
    CONSTRAINT "PK_service_order_lab_trackings" PRIMARY KEY (id),
    CONSTRAINT "FK_service_order_lab_trackings_optical_service_orders_id" FOREIGN KEY (id) REFERENCES optical_service_orders (id) ON DELETE CASCADE,
    CONSTRAINT "FK_service_order_lab_trackings_suppliers_lab_supplier_id" FOREIGN KEY (lab_supplier_id) REFERENCES suppliers (id) ON DELETE SET NULL
);

CREATE TABLE service_order_lenses (
    id uuid NOT NULL,
    optical_service_order_id uuid NOT NULL,
    eye text NOT NULL,
    product_id uuid,
    product_variant_id uuid,
    description text NOT NULL,
    manufacturer text NOT NULL,
    line text NOT NULL,
    design text NOT NULL,
    vision_type text NOT NULL,
    material text NOT NULL,
    refractive_index text NOT NULL,
    treatment text NOT NULL,
    photochromic boolean NOT NULL,
    photochromic_technology text NOT NULL,
    polarized boolean NOT NULL,
    color text NOT NULL,
    diameter numeric(6,2),
    notes text NOT NULL,
    CONSTRAINT "PK_service_order_lenses" PRIMARY KEY (id),
    CONSTRAINT "FK_service_order_lenses_optical_service_orders_optical_service~" FOREIGN KEY (optical_service_order_id) REFERENCES optical_service_orders (id) ON DELETE CASCADE,
    CONSTRAINT "FK_service_order_lenses_product_variants_product_variant_id" FOREIGN KEY (product_variant_id) REFERENCES product_variants (id) ON DELETE SET NULL,
    CONSTRAINT "FK_service_order_lenses_products_product_id" FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE SET NULL
);

CREATE TABLE service_order_remakes (
    id uuid NOT NULL,
    optical_service_order_id uuid NOT NULL,
    reason_code text NOT NULL,
    responsible_party text NOT NULL,
    lab_supplier_id uuid,
    started_at timestamp with time zone NOT NULL,
    returned_at timestamp with time zone,
    additional_cost numeric(12,2) NOT NULL,
    CONSTRAINT "PK_service_order_remakes" PRIMARY KEY (id),
    CONSTRAINT "FK_service_order_remakes_optical_service_orders_optical_servic~" FOREIGN KEY (optical_service_order_id) REFERENCES optical_service_orders (id) ON DELETE CASCADE
);

CREATE INDEX "IX_optical_service_orders_customer_id" ON optical_service_orders (customer_id);

CREATE INDEX "IX_optical_service_orders_frame_product_id" ON optical_service_orders (frame_product_id);

CREATE INDEX "IX_optical_service_orders_frame_product_variant_id" ON optical_service_orders (frame_product_variant_id);

CREATE INDEX "IX_optical_service_orders_quote_id" ON optical_service_orders (quote_id);

CREATE INDEX "IX_optical_service_orders_sale_id" ON optical_service_orders (sale_id);

CREATE INDEX "IX_optical_service_orders_tenant_id_branch_id" ON optical_service_orders (tenant_id, branch_id);

CREATE UNIQUE INDEX "IX_optical_service_orders_tenant_id_branch_id_order_number" ON optical_service_orders (tenant_id, branch_id, order_number);

CREATE INDEX "IX_service_order_event_logs_optical_service_order_id_occurred_~" ON service_order_event_logs (optical_service_order_id, occurred_at);

CREATE UNIQUE INDEX "IX_service_order_inspections_optical_service_order_id_attempt_~" ON service_order_inspections (optical_service_order_id, attempt_number);

CREATE INDEX "IX_service_order_lab_trackings_lab_supplier_id" ON service_order_lab_trackings (lab_supplier_id);

CREATE UNIQUE INDEX "IX_service_order_lenses_optical_service_order_id_eye" ON service_order_lenses (optical_service_order_id, eye);

CREATE INDEX "IX_service_order_lenses_product_id" ON service_order_lenses (product_id);

CREATE INDEX "IX_service_order_lenses_product_variant_id" ON service_order_lenses (product_variant_id);

CREATE INDEX "IX_service_order_remakes_optical_service_order_id" ON service_order_remakes (optical_service_order_id);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260820140316_Phase41_OpticalServiceOrder', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE optical_service_orders ADD seller_profile_id uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';

CREATE INDEX "IX_optical_service_orders_seller_profile_id" ON optical_service_orders (seller_profile_id);

ALTER TABLE optical_service_orders ADD CONSTRAINT "FK_optical_service_orders_seller_profiles_seller_profile_id" FOREIGN KEY (seller_profile_id) REFERENCES seller_profiles (id) ON DELETE CASCADE;

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260820143246_AddSellerProfileToOS', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE sales ADD COLUMN IF NOT EXISTS cash_session_id uuid NULL;

ALTER TABLE tenant_features ADD COLUMN IF NOT EXISTS allow_negative_stock boolean NOT NULL DEFAULT false;

ALTER TABLE tenant_features ADD COLUMN IF NOT EXISTS has_multi_branch_inventory boolean NOT NULL DEFAULT false;

ALTER TABLE tenant_features ADD COLUMN IF NOT EXISTS has_optical_production boolean NOT NULL DEFAULT false;

ALTER TABLE tenant_features ADD COLUMN IF NOT EXISTS has_telemedicine boolean NOT NULL DEFAULT false;

ALTER TABLE stock_movements ALTER COLUMN warehouse_id DROP NOT NULL;

ALTER TABLE stock_balances ALTER COLUMN warehouse_id DROP NOT NULL;

ALTER TABLE purchase_orders ADD COLUMN IF NOT EXISTS supplier_id1 uuid NULL;

ALTER TABLE products ADD COLUMN IF NOT EXISTS supplier_id uuid NULL;

ALTER TABLE product_barcodes ADD COLUMN IF NOT EXISTS product_variant_id1 uuid NULL;

ALTER TABLE migration_table_mappings ADD COLUMN IF NOT EXISTS migration_source_table_id uuid;

UPDATE migration_table_mappings SET migration_source_table_id = '00000000-0000-0000-0000-000000000000' WHERE migration_source_table_id IS NULL;
ALTER TABLE migration_table_mappings ALTER COLUMN migration_source_table_id SET NOT NULL;
ALTER TABLE migration_table_mappings ALTER COLUMN migration_source_table_id SET DEFAULT '00000000-0000-0000-0000-000000000000';

ALTER TABLE migration_table_mappings ADD COLUMN IF NOT EXISTS created_by_user_id uuid;

UPDATE migration_table_mappings SET created_by_user_id = '00000000-0000-0000-0000-000000000000' WHERE created_by_user_id IS NULL;
ALTER TABLE migration_table_mappings ALTER COLUMN created_by_user_id SET NOT NULL;
ALTER TABLE migration_table_mappings ALTER COLUMN created_by_user_id SET DEFAULT '00000000-0000-0000-0000-000000000000';

UPDATE migration_imported_entities SET imported_hash = '' WHERE imported_hash IS NULL;
ALTER TABLE migration_imported_entities ALTER COLUMN imported_hash SET NOT NULL;
ALTER TABLE migration_imported_entities ALTER COLUMN imported_hash SET DEFAULT '';

ALTER TABLE migration_column_mappings ADD COLUMN IF NOT EXISTS migration_source_column_id uuid;

UPDATE migration_column_mappings SET migration_source_column_id = '00000000-0000-0000-0000-000000000000' WHERE migration_source_column_id IS NULL;
ALTER TABLE migration_column_mappings ALTER COLUMN migration_source_column_id SET NOT NULL;
ALTER TABLE migration_column_mappings ALTER COLUMN migration_source_column_id SET DEFAULT '00000000-0000-0000-0000-000000000000';

ALTER TABLE laboratories ADD COLUMN IF NOT EXISTS branch_id uuid;

UPDATE laboratories SET branch_id = '00000000-0000-0000-0000-000000000000' WHERE branch_id IS NULL;
ALTER TABLE laboratories ALTER COLUMN branch_id SET NOT NULL;
ALTER TABLE laboratories ALTER COLUMN branch_id SET DEFAULT '00000000-0000-0000-0000-000000000000';

ALTER TABLE frames ADD COLUMN IF NOT EXISTS supplier_id uuid NULL;

ALTER TABLE fiscal_documents ADD COLUMN IF NOT EXISTS reason text NULL;

ALTER TABLE financial_receivables ADD COLUMN IF NOT EXISTS discount_amount numeric NULL;

ALTER TABLE financial_receivables ADD COLUMN IF NOT EXISTS interest_amount numeric NULL;

ALTER TABLE financial_receivables ADD COLUMN IF NOT EXISTS penalty_amount numeric NULL;

UPDATE customer_groups SET updated_at = TIMESTAMPTZ '-infinity' WHERE updated_at IS NULL;
ALTER TABLE customer_groups ALTER COLUMN updated_at SET NOT NULL;
ALTER TABLE customer_groups ALTER COLUMN updated_at SET DEFAULT TIMESTAMPTZ '-infinity';

ALTER TABLE customer_groups ALTER COLUMN created_by DROP NOT NULL;

ALTER TABLE customer_consent ADD COLUMN IF NOT EXISTS accepts_email boolean NOT NULL DEFAULT false;

ALTER TABLE customer_consent ADD COLUMN IF NOT EXISTS accepts_marketing boolean NOT NULL DEFAULT false;

ALTER TABLE customer_consent ADD COLUMN IF NOT EXISTS accepts_post_sale_transactional boolean NOT NULL DEFAULT false;

ALTER TABLE customer_consent ADD COLUMN IF NOT EXISTS accepts_sms boolean NOT NULL DEFAULT false;

ALTER TABLE customer_consent ADD COLUMN IF NOT EXISTS accepts_whatsapp boolean NOT NULL DEFAULT false;

ALTER TABLE customer_consent ADD COLUMN IF NOT EXISTS opt_out_general boolean NOT NULL DEFAULT false;

ALTER TABLE customer_consent ADD COLUMN IF NOT EXISTS updated_by uuid NULL;

UPDATE conventions SET updated_at = TIMESTAMPTZ '-infinity' WHERE updated_at IS NULL;
ALTER TABLE conventions ALTER COLUMN updated_at SET NOT NULL;
ALTER TABLE conventions ALTER COLUMN updated_at SET DEFAULT TIMESTAMPTZ '-infinity';

ALTER TABLE conventions ALTER COLUMN created_by DROP NOT NULL;

UPDATE conventions SET code = '' WHERE code IS NULL;
ALTER TABLE conventions ALTER COLUMN code SET NOT NULL;
ALTER TABLE conventions ALTER COLUMN code SET DEFAULT '';

ALTER TABLE conventions ADD COLUMN IF NOT EXISTS company_entity text NOT NULL DEFAULT '';

ALTER TABLE conventions ADD COLUMN IF NOT EXISTS valid_from timestamp with time zone NULL;

ALTER TABLE conventions ADD COLUMN IF NOT EXISTS valid_until timestamp with time zone NULL;

ALTER TABLE conventions ADD COLUMN IF NOT EXISTS version bigint NOT NULL DEFAULT 0;

ALTER TABLE cash_sessions ADD COLUMN IF NOT EXISTS branch_id1 uuid NULL;

DROP TABLE IF EXISTS commission_rules CASCADE;

CREATE TABLE commission_rules (
    id uuid NOT NULL,
    branch_id uuid NOT NULL,
    rule_type text NOT NULL,
    name text NOT NULL,
    seller_id uuid,
    product_id uuid,
    product_category_id uuid,
    product_brand_id uuid,
    percentage numeric NOT NULL,
    fixed_amount numeric,
    valid_from timestamp with time zone NOT NULL,
    valid_until timestamp with time zone,
    priority integer NOT NULL,
    is_active boolean NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_commission_rules" PRIMARY KEY (id),
    CONSTRAINT "FK_commission_rules_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE CASCADE,
    CONSTRAINT "FK_commission_rules_users_seller_id" FOREIGN KEY (seller_id) REFERENCES users (id)
);

DROP TABLE IF EXISTS commission_settlements CASCADE;

CREATE TABLE commission_settlements (
    id uuid NOT NULL,
    branch_id uuid NOT NULL,
    seller_id uuid NOT NULL,
    competency_period text NOT NULL,
    total_amount numeric NOT NULL,
    status text NOT NULL,
    paid_at timestamp with time zone,
    payment_reference text,
    version bigint NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_commission_settlements" PRIMARY KEY (id),
    CONSTRAINT "FK_commission_settlements_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE CASCADE,
    CONSTRAINT "FK_commission_settlements_users_seller_id" FOREIGN KEY (seller_id) REFERENCES users (id) ON DELETE CASCADE
);

DROP TABLE IF EXISTS convention_event_logs CASCADE;

CREATE TABLE convention_event_logs (
    id uuid NOT NULL,
    convention_id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    event_type text NOT NULL,
    reason text,
    related_member_id uuid,
    related_sale_id uuid,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_convention_event_logs" PRIMARY KEY (id),
    CONSTRAINT "FK_convention_event_logs_conventions_convention_id" FOREIGN KEY (convention_id) REFERENCES conventions (id) ON DELETE CASCADE
);

DROP TABLE IF EXISTS convention_members CASCADE;

CREATE TABLE convention_members (
    id uuid NOT NULL,
    convention_id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    registration_code text NOT NULL,
    is_active boolean NOT NULL,
    valid_from timestamp with time zone,
    valid_until timestamp with time zone,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_convention_members" PRIMARY KEY (id),
    CONSTRAINT "FK_convention_members_conventions_convention_id" FOREIGN KEY (convention_id) REFERENCES conventions (id) ON DELETE CASCADE,
    CONSTRAINT "FK_convention_members_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE CASCADE
);

DROP TABLE IF EXISTS convention_rules CASCADE;

CREATE TABLE convention_rules (
    id uuid NOT NULL,
    convention_id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    rule_name text NOT NULL,
    discount_percentage numeric,
    discount_fixed_amount numeric,
    max_discount_limit_amount numeric,
    product_category_id uuid,
    product_id uuid,
    is_active boolean NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_convention_rules" PRIMARY KEY (id),
    CONSTRAINT "FK_convention_rules_conventions_convention_id" FOREIGN KEY (convention_id) REFERENCES conventions (id) ON DELETE CASCADE
);

DROP TABLE IF EXISTS gift_cards CASCADE;

CREATE TABLE gift_cards (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    issued_branch_id uuid NOT NULL,
    redeem_scope text NOT NULL,
    code text NOT NULL,
    original_balance numeric NOT NULL,
    available_balance numeric NOT NULL,
    status text NOT NULL,
    valid_until timestamp with time zone,
    buyer_customer_id uuid,
    beneficiary_customer_id uuid,
    message text,
    version bigint NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_gift_cards" PRIMARY KEY (id)
);

DROP TABLE IF EXISTS return_sequences CASCADE;

CREATE TABLE return_sequences (
    id uuid NOT NULL,
    branch_id uuid NOT NULL,
    year integer NOT NULL,
    next_number integer NOT NULL,
    prefix text NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_return_sequences" PRIMARY KEY (id),
    CONSTRAINT "FK_return_sequences_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE CASCADE
);

DROP TABLE IF EXISTS returns CASCADE;

CREATE TABLE returns (
    id uuid NOT NULL,
    branch_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    seller_id uuid NOT NULL,
    original_sale_id uuid NOT NULL,
    return_number text NOT NULL,
    status text NOT NULL,
    refund_status text NOT NULL,
    total_refund_amount numeric NOT NULL,
    reason text,
    notes text,
    version bigint NOT NULL,
    replacement_sales_order_id uuid,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_returns" PRIMARY KEY (id),
    CONSTRAINT "FK_returns_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE CASCADE,
    CONSTRAINT "FK_returns_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE CASCADE,
    CONSTRAINT "FK_returns_sales_original_sale_id" FOREIGN KEY (original_sale_id) REFERENCES sales (id) ON DELETE CASCADE,
    CONSTRAINT "FK_returns_users_seller_id" FOREIGN KEY (seller_id) REFERENCES users (id) ON DELETE CASCADE
);

DROP TABLE IF EXISTS sales_goals CASCADE;

CREATE TABLE sales_goals (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    branch_id uuid,
    seller_id uuid,
    competency_period text NOT NULL,
    target_amount numeric NOT NULL,
    realized_amount numeric NOT NULL,
    status text NOT NULL,
    valid_from timestamp with time zone,
    valid_until timestamp with time zone,
    version bigint NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_sales_goals" PRIMARY KEY (id)
);

DROP TABLE IF EXISTS sales_order_sequences CASCADE;

CREATE TABLE sales_order_sequences (
    id uuid NOT NULL,
    branch_id uuid NOT NULL,
    year integer NOT NULL,
    next_number integer NOT NULL,
    prefix character varying(10) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_sales_order_sequences" PRIMARY KEY (id),
    CONSTRAINT "FK_sales_order_sequences_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE CASCADE
);

DROP TABLE IF EXISTS sales_orders CASCADE;

CREATE TABLE sales_orders (
    id uuid NOT NULL,
    branch_id uuid NOT NULL,
    customer_id uuid,
    seller_id uuid,
    seller_profile_id uuid,
    source_quote_id uuid,
    order_number character varying(50) NOT NULL,
    status character varying(30) NOT NULL,
    valid_until timestamp with time zone,
    converted_at timestamp with time zone,
    version bigint NOT NULL,
    idempotency_key text,
    payment_terms_snapshot text,
    convention_snapshot text,
    notes text,
    global_discount_type integer NOT NULL,
    global_discount_value numeric NOT NULL,
    subtotal_amount numeric NOT NULL,
    global_discount_amount numeric NOT NULL,
    total_amount numeric NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_sales_orders" PRIMARY KEY (id),
    CONSTRAINT "FK_sales_orders_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_sales_orders_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_sales_orders_quotes_source_quote_id" FOREIGN KEY (source_quote_id) REFERENCES quotes (id) ON DELETE SET NULL,
    CONSTRAINT "FK_sales_orders_seller_profiles_seller_profile_id" FOREIGN KEY (seller_profile_id) REFERENCES seller_profiles (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_sales_orders_users_seller_id" FOREIGN KEY (seller_id) REFERENCES users (id) ON DELETE RESTRICT
);

DROP TABLE IF EXISTS commission_entries CASCADE;

CREATE TABLE commission_entries (
    id uuid NOT NULL,
    branch_id uuid NOT NULL,
    seller_id uuid NOT NULL,
    sale_id uuid NOT NULL,
    sale_item_id uuid NOT NULL,
    applied_rule_id uuid,
    idempotency_key text NOT NULL,
    eligible_net_value numeric NOT NULL,
    applied_percentage numeric NOT NULL,
    original_commission_amount numeric NOT NULL,
    adjusted_amount numeric NOT NULL,
    net_commission_amount numeric NOT NULL,
    paid_amount numeric NOT NULL,
    status text NOT NULL,
    competency_period text NOT NULL,
    version bigint NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_commission_entries" PRIMARY KEY (id),
    CONSTRAINT "FK_commission_entries_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE CASCADE,
    CONSTRAINT "FK_commission_entries_commission_rules_applied_rule_id" FOREIGN KEY (applied_rule_id) REFERENCES commission_rules (id),
    CONSTRAINT "FK_commission_entries_sale_items_sale_item_id" FOREIGN KEY (sale_item_id) REFERENCES sale_items (id) ON DELETE CASCADE,
    CONSTRAINT "FK_commission_entries_sales_sale_id" FOREIGN KEY (sale_id) REFERENCES sales (id) ON DELETE CASCADE,
    CONSTRAINT "FK_commission_entries_users_seller_id" FOREIGN KEY (seller_id) REFERENCES users (id) ON DELETE CASCADE
);

DROP TABLE IF EXISTS convention_usages CASCADE;

CREATE TABLE convention_usages (
    id uuid NOT NULL,
    convention_id uuid NOT NULL,
    convention_rule_id uuid NOT NULL,
    convention_member_id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    sale_id uuid NOT NULL,
    discount_applied numeric NOT NULL,
    eligible_amount numeric NOT NULL,
    snapshot_rule_percentage numeric NOT NULL,
    snapshot_rule_fixed_amount numeric NOT NULL,
    idempotency_key text NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_convention_usages" PRIMARY KEY (id),
    CONSTRAINT "FK_convention_usages_convention_members_convention_member_id" FOREIGN KEY (convention_member_id) REFERENCES convention_members (id) ON DELETE CASCADE,
    CONSTRAINT "FK_convention_usages_conventions_convention_id" FOREIGN KEY (convention_id) REFERENCES conventions (id) ON DELETE CASCADE,
    CONSTRAINT "FK_convention_usages_sales_sale_id" FOREIGN KEY (sale_id) REFERENCES sales (id) ON DELETE CASCADE
);

DROP TABLE IF EXISTS gift_card_transactions CASCADE;

CREATE TABLE gift_card_transactions (
    id uuid NOT NULL,
    gift_card_id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    branch_id uuid,
    transaction_type text NOT NULL,
    amount numeric NOT NULL,
    balance_after numeric NOT NULL,
    sale_id uuid,
    reason text,
    idempotency_key text NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_gift_card_transactions" PRIMARY KEY (id),
    CONSTRAINT "FK_gift_card_transactions_gift_cards_gift_card_id" FOREIGN KEY (gift_card_id) REFERENCES gift_cards (id) ON DELETE CASCADE
);

DROP TABLE IF EXISTS return_event_logs CASCADE;

CREATE TABLE return_event_logs (
    id uuid NOT NULL,
    return_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    user_id uuid NOT NULL,
    event_type text NOT NULL,
    from_status text,
    to_status text,
    reason text,
    occurred_at timestamp with time zone NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_return_event_logs" PRIMARY KEY (id),
    CONSTRAINT "FK_return_event_logs_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE CASCADE,
    CONSTRAINT "FK_return_event_logs_returns_return_id" FOREIGN KEY (return_id) REFERENCES returns (id) ON DELETE CASCADE,
    CONSTRAINT "FK_return_event_logs_users_user_id" FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE CASCADE
);

DROP TABLE IF EXISTS return_items CASCADE;

CREATE TABLE return_items (
    id uuid NOT NULL,
    return_id uuid NOT NULL,
    original_sale_item_id uuid NOT NULL,
    product_id uuid NOT NULL,
    product_variant_id uuid,
    product_name_snapshot text NOT NULL,
    quantity numeric NOT NULL,
    unit_price_snapshot numeric NOT NULL,
    refund_amount numeric NOT NULL,
    inventory_disposition text NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_return_items" PRIMARY KEY (id),
    CONSTRAINT "FK_return_items_returns_return_id" FOREIGN KEY (return_id) REFERENCES returns (id) ON DELETE CASCADE,
    CONSTRAINT "FK_return_items_sale_items_original_sale_item_id" FOREIGN KEY (original_sale_item_id) REFERENCES sale_items (id) ON DELETE CASCADE
);

DROP TABLE IF EXISTS sales_goal_event_logs CASCADE;

CREATE TABLE sales_goal_event_logs (
    id uuid NOT NULL,
    sales_goal_id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    event_type text NOT NULL,
    previous_realized numeric NOT NULL,
    new_realized numeric NOT NULL,
    reason text,
    source_sale_id uuid,
    source_return_id uuid,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_sales_goal_event_logs" PRIMARY KEY (id),
    CONSTRAINT "FK_sales_goal_event_logs_sales_goals_sales_goal_id" FOREIGN KEY (sales_goal_id) REFERENCES sales_goals (id) ON DELETE CASCADE
);

DROP TABLE IF EXISTS sales_order_event_logs CASCADE;

CREATE TABLE sales_order_event_logs (
    id uuid NOT NULL,
    sales_order_id uuid NOT NULL,
    event_type character varying(100) NOT NULL,
    old_value character varying(1000),
    new_value character varying(1000),
    reason character varying(2000),
    user_id uuid,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_sales_order_event_logs" PRIMARY KEY (id),
    CONSTRAINT "FK_sales_order_event_logs_sales_orders_sales_order_id" FOREIGN KEY (sales_order_id) REFERENCES sales_orders (id) ON DELETE CASCADE,
    CONSTRAINT "FK_sales_order_event_logs_users_user_id" FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE SET NULL
);

DROP TABLE IF EXISTS sales_order_items CASCADE;

CREATE TABLE sales_order_items (
    id uuid NOT NULL,
    sales_order_id uuid NOT NULL,
    item_type character varying(50) NOT NULL,
    product_id uuid,
    product_variant_id uuid,
    description character varying(500) NOT NULL,
    quantity numeric NOT NULL,
    unit_price numeric NOT NULL,
    discount_type integer NOT NULL,
    discount_value numeric NOT NULL,
    discount_amount numeric NOT NULL,
    line_total numeric NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_sales_order_items" PRIMARY KEY (id),
    CONSTRAINT "FK_sales_order_items_product_variants_product_variant_id" FOREIGN KEY (product_variant_id) REFERENCES product_variants (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_sales_order_items_products_product_id" FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_sales_order_items_sales_orders_sales_order_id" FOREIGN KEY (sales_order_id) REFERENCES sales_orders (id) ON DELETE CASCADE
);

DROP TABLE IF EXISTS commission_adjustments CASCADE;

CREATE TABLE commission_adjustments (
    id uuid NOT NULL,
    commission_entry_id uuid NOT NULL,
    branch_id uuid NOT NULL,
    adjustment_type text NOT NULL,
    amount numeric NOT NULL,
    reason text,
    source_return_id uuid,
    idempotency_key text NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_commission_adjustments" PRIMARY KEY (id),
    CONSTRAINT "FK_commission_adjustments_commission_entries_commission_entry_~" FOREIGN KEY (commission_entry_id) REFERENCES commission_entries (id) ON DELETE CASCADE
);

ALTER TABLE stock_movements ADD COLUMN IF NOT EXISTS branch_id1 uuid;

CREATE INDEX IF NOT EXISTS "IX_stock_movements_branch_id1" ON stock_movements (branch_id1);

CREATE INDEX IF NOT EXISTS "IX_purchase_orders_supplier_id1" ON purchase_orders (supplier_id1);

CREATE INDEX IF NOT EXISTS "IX_products_supplier_id" ON products (supplier_id);

CREATE INDEX IF NOT EXISTS "IX_frames_supplier_id" ON frames (supplier_id);

CREATE INDEX IF NOT EXISTS "IX_cash_sessions_branch_id1" ON cash_sessions (branch_id1);

CREATE INDEX IF NOT EXISTS "IX_commission_adjustments_commission_entry_id" ON commission_adjustments (commission_entry_id);

CREATE INDEX IF NOT EXISTS "IX_commission_entries_applied_rule_id" ON commission_entries (applied_rule_id);

CREATE INDEX IF NOT EXISTS "IX_commission_entries_branch_id" ON commission_entries (branch_id);

CREATE INDEX IF NOT EXISTS "IX_commission_entries_sale_id" ON commission_entries (sale_id);

CREATE INDEX IF NOT EXISTS "IX_commission_entries_sale_item_id" ON commission_entries (sale_item_id);

CREATE INDEX IF NOT EXISTS "IX_commission_entries_seller_id" ON commission_entries (seller_id);

CREATE INDEX IF NOT EXISTS "IX_commission_rules_branch_id" ON commission_rules (branch_id);

CREATE INDEX IF NOT EXISTS "IX_commission_rules_seller_id" ON commission_rules (seller_id);

CREATE INDEX IF NOT EXISTS "IX_commission_settlements_branch_id" ON commission_settlements (branch_id);

CREATE INDEX IF NOT EXISTS "IX_commission_settlements_seller_id" ON commission_settlements (seller_id);

CREATE INDEX IF NOT EXISTS "IX_convention_event_logs_convention_id" ON convention_event_logs (convention_id);

CREATE INDEX IF NOT EXISTS "IX_convention_members_convention_id" ON convention_members (convention_id);

CREATE INDEX IF NOT EXISTS "IX_convention_members_customer_id" ON convention_members (customer_id);

CREATE INDEX IF NOT EXISTS "IX_convention_rules_convention_id" ON convention_rules (convention_id);

CREATE INDEX IF NOT EXISTS "IX_convention_usages_convention_id" ON convention_usages (convention_id);

CREATE INDEX IF NOT EXISTS "IX_convention_usages_convention_member_id" ON convention_usages (convention_member_id);

CREATE INDEX IF NOT EXISTS "IX_convention_usages_sale_id" ON convention_usages (sale_id);

CREATE INDEX IF NOT EXISTS "IX_gift_card_transactions_gift_card_id" ON gift_card_transactions (gift_card_id);

CREATE INDEX IF NOT EXISTS "IX_return_event_logs_branch_id" ON return_event_logs (branch_id);

CREATE INDEX IF NOT EXISTS "IX_return_event_logs_return_id" ON return_event_logs (return_id);

CREATE INDEX IF NOT EXISTS "IX_return_event_logs_user_id" ON return_event_logs (user_id);

CREATE INDEX IF NOT EXISTS "IX_return_items_original_sale_item_id" ON return_items (original_sale_item_id);

CREATE INDEX IF NOT EXISTS "IX_return_items_return_id" ON return_items (return_id);

CREATE INDEX IF NOT EXISTS "IX_return_sequences_branch_id" ON return_sequences (branch_id);

CREATE INDEX IF NOT EXISTS "IX_returns_branch_id" ON returns (branch_id);

CREATE INDEX IF NOT EXISTS "IX_returns_customer_id" ON returns (customer_id);

CREATE INDEX IF NOT EXISTS "IX_returns_original_sale_id" ON returns (original_sale_id);

CREATE INDEX IF NOT EXISTS "IX_returns_seller_id" ON returns (seller_id);

CREATE INDEX IF NOT EXISTS "IX_sales_goal_event_logs_sales_goal_id" ON sales_goal_event_logs (sales_goal_id);

CREATE INDEX IF NOT EXISTS "IX_sales_order_event_logs_sales_order_id" ON sales_order_event_logs (sales_order_id);

CREATE INDEX IF NOT EXISTS "IX_sales_order_event_logs_user_id" ON sales_order_event_logs (user_id);

CREATE INDEX IF NOT EXISTS "IX_sales_order_items_product_id" ON sales_order_items (product_id);

CREATE INDEX IF NOT EXISTS "IX_sales_order_items_product_variant_id" ON sales_order_items (product_variant_id);

CREATE INDEX IF NOT EXISTS "IX_sales_order_items_sales_order_id" ON sales_order_items (sales_order_id);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_sales_order_sequences_branch_id_prefix" ON sales_order_sequences (branch_id, prefix);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_sales_orders_branch_id_order_number" ON sales_orders (branch_id, order_number);

CREATE INDEX IF NOT EXISTS "IX_sales_orders_customer_id" ON sales_orders (customer_id);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_sales_orders_idempotency_key" ON sales_orders (idempotency_key) WHERE "idempotency_key" IS NOT NULL;

CREATE INDEX IF NOT EXISTS "IX_sales_orders_seller_id" ON sales_orders (seller_id);

CREATE INDEX IF NOT EXISTS "IX_sales_orders_seller_profile_id" ON sales_orders (seller_profile_id);

CREATE INDEX IF NOT EXISTS "IX_sales_orders_source_quote_id" ON sales_orders (source_quote_id);

CREATE INDEX IF NOT EXISTS "IX_sales_orders_status" ON sales_orders (status);

ALTER TABLE cash_sessions DROP CONSTRAINT IF EXISTS "FK_cash_sessions_branches_branch_id1";

ALTER TABLE cash_sessions ADD CONSTRAINT "FK_cash_sessions_branches_branch_id1" FOREIGN KEY (branch_id1) REFERENCES branches (id);

ALTER TABLE frames DROP CONSTRAINT IF EXISTS "FK_frames_suppliers_supplier_id";

ALTER TABLE frames ADD CONSTRAINT "FK_frames_suppliers_supplier_id" FOREIGN KEY (supplier_id) REFERENCES suppliers (id);

ALTER TABLE migration_column_mappings DROP CONSTRAINT IF EXISTS "FK_migration_column_mappings_migration_source_columns_migratio~";

ALTER TABLE migration_column_mappings ADD CONSTRAINT "FK_migration_column_mappings_migration_source_columns_migratio~" FOREIGN KEY (migration_source_column_id) REFERENCES migration_source_columns (id) ON DELETE CASCADE;

ALTER TABLE products DROP CONSTRAINT IF EXISTS "FK_products_suppliers_supplier_id";

ALTER TABLE products ADD CONSTRAINT "FK_products_suppliers_supplier_id" FOREIGN KEY (supplier_id) REFERENCES suppliers (id);

ALTER TABLE purchase_orders DROP CONSTRAINT IF EXISTS "FK_purchase_orders_suppliers_supplier_id1";

ALTER TABLE purchase_orders ADD CONSTRAINT "FK_purchase_orders_suppliers_supplier_id1" FOREIGN KEY (supplier_id1) REFERENCES suppliers (id);

ALTER TABLE stock_movements DROP CONSTRAINT IF EXISTS "FK_stock_movements_branches_branch_id1";

ALTER TABLE stock_movements ADD CONSTRAINT "FK_stock_movements_branches_branch_id1" FOREIGN KEY (branch_id1) REFERENCES branches (id);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260821152627_SyncCommercialModules', '10.0.4');

COMMIT;

START TRANSACTION;
DROP INDEX IF EXISTS "IX_sales_orders_idempotency_key";

DROP INDEX IF EXISTS "ux_purchase_order_approvals_active";

ALTER TABLE sales ADD COLUMN IF NOT EXISTS customer_optical_prescription_id uuid NULL;

ALTER TABLE sales ADD COLUMN IF NOT EXISTS optical_data_status text NULL;

ALTER TABLE sales ADD COLUMN IF NOT EXISTS optical_service_required boolean NOT NULL DEFAULT false;

ALTER TABLE products ADD COLUMN IF NOT EXISTS origin_system text NULL;

DROP TABLE IF EXISTS customer_optical_prescriptions CASCADE;

CREATE TABLE customer_optical_prescriptions (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    prescription_date date,
    expiry_date date,
    prescriber_name character varying(255),
    prescriber_registration character varying(100),
    notes text,
    right_sphere numeric(5,2),
    right_cylinder numeric(5,2),
    right_axis integer,
    right_addition numeric(5,2),
    right_prism_horizontal numeric(5,2),
    right_prism_horizontal_base character varying(20),
    right_prism_vertical numeric(5,2),
    right_prism_vertical_base character varying(20),
    left_sphere numeric(5,2),
    left_cylinder numeric(5,2),
    left_axis integer,
    left_addition numeric(5,2),
    left_prism_horizontal numeric(5,2),
    left_prism_horizontal_base character varying(20),
    left_prism_vertical numeric(5,2),
    left_prism_vertical_base character varying(20),
    is_active boolean NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid NOT NULL,
    updated_at timestamp with time zone,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_customer_optical_prescriptions" PRIMARY KEY (id),
    CONSTRAINT "FK_customer_optical_prescriptions_customers_customer_id" FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE RESTRICT
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_sales_orders_idempotency_key" ON sales_orders (idempotency_key) WHERE idempotency_key IS NOT NULL;

CREATE INDEX IF NOT EXISTS "IX_sales_customer_optical_prescription_id" ON sales (customer_optical_prescription_id);

CREATE UNIQUE INDEX IF NOT EXISTS "ux_purchase_order_approvals_active" ON purchase_order_approvals (tenant_id, purchase_order_id, approval_level, sequence) WHERE invalidated_at IS NULL;

CREATE INDEX IF NOT EXISTS "IX_customer_optical_prescriptions_customer_id" ON customer_optical_prescriptions (customer_id);

ALTER TABLE sales DROP CONSTRAINT IF EXISTS "FK_sales_customer_optical_prescriptions_customer_optical_presc~";

ALTER TABLE sales ADD CONSTRAINT "FK_sales_customer_optical_prescriptions_customer_optical_presc~" FOREIGN KEY (customer_optical_prescription_id) REFERENCES customer_optical_prescriptions (id);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260821195523_AddMissingCommercialColumns', '10.0.4');

COMMIT;

START TRANSACTION;
CREATE TABLE acquirer_reconciliation_groups (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    notes text NOT NULL,
    is_auto_reconciled boolean NOT NULL,
    reconciled_by uuid NOT NULL,
    reconciled_at timestamp with time zone NOT NULL,
    is_reversed boolean NOT NULL,
    reversed_at timestamp with time zone,
    reversed_by uuid,
    reverse_reason text,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_acquirer_reconciliation_groups" PRIMARY KEY (id),
    CONSTRAINT "FK_acquirer_reconciliation_groups_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT
);

CREATE TABLE acquirer_statement_imports (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    acquirer_name character varying(60) NOT NULL,
    merchant_id character varying(60) NOT NULL,
    file_name character varying(255) NOT NULL,
    file_hash character varying(64) NOT NULL,
    payload_raw text NOT NULL,
    item_count integer NOT NULL,
    imported_at timestamp with time zone NOT NULL,
    imported_by uuid NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_acquirer_statement_imports" PRIMARY KEY (id),
    CONSTRAINT "FK_acquirer_statement_imports_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT
);

CREATE TABLE bank_reconciliation_groups (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    notes text NOT NULL,
    is_auto_reconciled boolean NOT NULL,
    reconciled_by uuid NOT NULL,
    reconciled_at timestamp with time zone NOT NULL,
    is_reversed boolean NOT NULL,
    reversed_at timestamp with time zone,
    reversed_by uuid,
    reverse_reason text,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_bank_reconciliation_groups" PRIMARY KEY (id),
    CONSTRAINT "FK_bank_reconciliation_groups_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT
);

CREATE TABLE bank_statement_imports (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    bank_account_id uuid NOT NULL,
    file_name character varying(255) NOT NULL,
    file_hash character varying(64) NOT NULL,
    format character varying(30) NOT NULL,
    payload_raw text NOT NULL,
    item_count integer NOT NULL,
    imported_at timestamp with time zone NOT NULL,
    imported_by uuid NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_bank_statement_imports" PRIMARY KEY (id),
    CONSTRAINT "FK_bank_statement_imports_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT
);

CREATE TABLE card_settlements_expected (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    sale_id uuid NOT NULL,
    sale_payment_id uuid NOT NULL,
    acquirer_name character varying(60) NOT NULL,
    merchant_id character varying(60) NOT NULL,
    nsu character varying(60) NOT NULL,
    authorization_code character varying(60) NOT NULL,
    pix_end_to_end_id text,
    installment_number integer NOT NULL,
    total_installments integer NOT NULL,
    gross_amount numeric(18,2) NOT NULL,
    contracted_mdr_rate numeric(8,4) NOT NULL,
    expected_mdr_amount numeric(18,2) NOT NULL,
    expected_anticipation_fee_amount numeric(18,2) NOT NULL,
    expected_net_amount numeric(18,2) NOT NULL,
    settled_net_amount numeric(18,2) NOT NULL,
    sale_date date NOT NULL,
    expected_due_date date NOT NULL,
    actual_settlement_date date,
    status integer NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_card_settlements_expected" PRIMARY KEY (id),
    CONSTRAINT "FK_card_settlements_expected_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_card_settlements_expected_sale_payments_sale_payment_id" FOREIGN KEY (sale_payment_id) REFERENCES sale_payments (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_card_settlements_expected_sales_sale_id" FOREIGN KEY (sale_id) REFERENCES sales (id) ON DELETE RESTRICT
);

CREATE TABLE financial_payable_payments (
    id uuid NOT NULL,
    branch_id uuid NOT NULL,
    financial_payable_id uuid NOT NULL,
    amount numeric(18,2) NOT NULL,
    discount_amount numeric(18,2) NOT NULL DEFAULT 0.0,
    interest_amount numeric(18,2) NOT NULL DEFAULT 0.0,
    penalty_amount numeric(18,2) NOT NULL DEFAULT 0.0,
    paid_at timestamp with time zone NOT NULL,
    payment_method character varying(50) NOT NULL,
    cash_account_id uuid,
    user_id uuid NOT NULL,
    idempotency_key character varying(100),
    notes character varying(500),
    external_reference text,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_financial_payable_payments" PRIMARY KEY (id),
    CONSTRAINT "FK_financial_payable_payments_financial_payables_financial_pay~" FOREIGN KEY (financial_payable_id) REFERENCES financial_payables (id) ON DELETE CASCADE
);

CREATE TABLE financial_receivable_payments (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    financial_receivable_id uuid NOT NULL,
    amount numeric(18,2) NOT NULL,
    discount_amount numeric(18,2) NOT NULL DEFAULT 0.0,
    interest_amount numeric(18,2) NOT NULL DEFAULT 0.0,
    penalty_amount numeric(18,2) NOT NULL DEFAULT 0.0,
    paid_at timestamp with time zone NOT NULL,
    payment_method character varying(50) NOT NULL,
    user_id uuid NOT NULL,
    idempotency_key character varying(100),
    notes character varying(500),
    external_reference character varying(100),
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_financial_receivable_payments" PRIMARY KEY (id),
    CONSTRAINT "FK_financial_receivable_payments_financial_receivables_financi~" FOREIGN KEY (financial_receivable_id) REFERENCES financial_receivables (id) ON DELETE CASCADE
);

CREATE TABLE acquirer_statement_items (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    import_id uuid NOT NULL,
    acquirer_name character varying(60) NOT NULL,
    merchant_id character varying(60) NOT NULL,
    nsu character varying(60) NOT NULL,
    authorization_code character varying(60) NOT NULL,
    pix_end_to_end_id text,
    installment_number integer NOT NULL,
    gross_amount numeric(18,2) NOT NULL,
    mdr_amount numeric(18,2) NOT NULL,
    anticipation_fee_amount numeric(18,2) NOT NULL,
    net_amount numeric(18,2) NOT NULL,
    fee_discrepancy_amount numeric(18,2) NOT NULL,
    transaction_date date NOT NULL,
    settlement_date date NOT NULL,
    status integer NOT NULL,
    ignore_reason text,
    ignored_by uuid,
    ignored_at timestamp with time zone,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_acquirer_statement_items" PRIMARY KEY (id),
    CONSTRAINT "FK_acquirer_statement_items_acquirer_statement_imports_import_~" FOREIGN KEY (import_id) REFERENCES acquirer_statement_imports (id) ON DELETE CASCADE,
    CONSTRAINT "FK_acquirer_statement_items_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT
);

CREATE TABLE bank_statement_items (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    bank_account_id uuid NOT NULL,
    import_id uuid NOT NULL,
    fit_id character varying(100) NOT NULL,
    tx_date date NOT NULL,
    amount numeric(18,2) NOT NULL,
    memo character varying(500) NOT NULL,
    check_num text,
    payee_name text,
    status integer NOT NULL,
    ignore_reason text,
    ignored_by uuid,
    ignored_at timestamp with time zone,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_bank_statement_items" PRIMARY KEY (id),
    CONSTRAINT "FK_bank_statement_items_bank_statement_imports_import_id" FOREIGN KEY (import_id) REFERENCES bank_statement_imports (id) ON DELETE CASCADE,
    CONSTRAINT "FK_bank_statement_items_branches_branch_id" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT
);

CREATE TABLE financial_payable_payment_reversals (
    id uuid NOT NULL,
    branch_id uuid NOT NULL,
    financial_payable_id uuid NOT NULL,
    financial_payable_payment_id uuid NOT NULL,
    reverted_amount numeric(18,2) NOT NULL,
    reverted_at timestamp with time zone NOT NULL,
    user_id uuid NOT NULL,
    reason character varying(500) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_financial_payable_payment_reversals" PRIMARY KEY (id),
    CONSTRAINT "FK_financial_payable_payment_reversals_financial_payable_payme~" FOREIGN KEY (financial_payable_payment_id) REFERENCES financial_payable_payments (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_financial_payable_payment_reversals_financial_payables_fina~" FOREIGN KEY (financial_payable_id) REFERENCES financial_payables (id) ON DELETE CASCADE
);

CREATE TABLE financial_receivable_payment_reversals (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    branch_id uuid NOT NULL,
    financial_receivable_payment_id uuid NOT NULL,
    financial_receivable_id uuid NOT NULL,
    reverted_amount numeric(18,2) NOT NULL,
    reverted_at timestamp with time zone NOT NULL,
    user_id uuid NOT NULL,
    reason character varying(255) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_financial_receivable_payment_reversals" PRIMARY KEY (id),
    CONSTRAINT "FK_financial_receivable_payment_reversals_financial_receivable~" FOREIGN KEY (financial_receivable_id) REFERENCES financial_receivables (id) ON DELETE CASCADE,
    CONSTRAINT "FK_financial_receivable_payment_reversals_financial_receivabl~1" FOREIGN KEY (financial_receivable_payment_id) REFERENCES financial_receivable_payments (id) ON DELETE RESTRICT
);

CREATE TABLE acquirer_reconciliation_links (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    group_id uuid NOT NULL,
    acquirer_statement_item_id uuid NOT NULL,
    card_settlement_expected_id uuid NOT NULL,
    cash_movement_id uuid,
    reconciled_amount numeric(18,2) NOT NULL,
    mdr_discrepancy numeric(18,2) NOT NULL,
    confidence_score integer NOT NULL,
    match_reason character varying(500) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_acquirer_reconciliation_links" PRIMARY KEY (id),
    CONSTRAINT "FK_acquirer_reconciliation_links_acquirer_reconciliation_group~" FOREIGN KEY (group_id) REFERENCES acquirer_reconciliation_groups (id) ON DELETE CASCADE,
    CONSTRAINT "FK_acquirer_reconciliation_links_acquirer_statement_items_acqu~" FOREIGN KEY (acquirer_statement_item_id) REFERENCES acquirer_statement_items (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_acquirer_reconciliation_links_card_settlements_expected_car~" FOREIGN KEY (card_settlement_expected_id) REFERENCES card_settlements_expected (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_acquirer_reconciliation_links_cash_movements_cash_movement_~" FOREIGN KEY (cash_movement_id) REFERENCES cash_movements (id) ON DELETE SET NULL
);

CREATE TABLE bank_reconciliation_links (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    group_id uuid NOT NULL,
    statement_item_id uuid NOT NULL,
    cash_movement_id uuid,
    amount numeric(18,2) NOT NULL,
    confidence_score integer NOT NULL,
    match_reason character varying(500) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by uuid,
    updated_at timestamp with time zone NOT NULL,
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT "PK_bank_reconciliation_links" PRIMARY KEY (id),
    CONSTRAINT "FK_bank_reconciliation_links_bank_reconciliation_groups_group_~" FOREIGN KEY (group_id) REFERENCES bank_reconciliation_groups (id) ON DELETE CASCADE,
    CONSTRAINT "FK_bank_reconciliation_links_bank_statement_items_statement_it~" FOREIGN KEY (statement_item_id) REFERENCES bank_statement_items (id) ON DELETE RESTRICT,
    CONSTRAINT "FK_bank_reconciliation_links_cash_movements_cash_movement_id" FOREIGN KEY (cash_movement_id) REFERENCES cash_movements (id) ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS ix_migration_imported_entities_tenant_id ON migration_imported_entities (tenant_id);

ALTER TABLE financial_receivables ADD CONSTRAINT ck_financial_receivables_status CHECK ("status" IN ('open', 'OPEN', 'partially_paid', 'PARTIALLY_PAID', 'paid', 'PAID', 'overdue', 'OVERDUE', 'canceled', 'CANCELED'));

ALTER TABLE financial_payables ADD CONSTRAINT ck_financial_payables_status CHECK ("status" IN ('open', 'OPEN', 'partially_paid', 'PARTIALLY_PAID', 'paid', 'PAID', 'overdue', 'OVERDUE', 'canceled', 'CANCELED'));

CREATE INDEX "IX_acquirer_reconciliation_groups_branch_id" ON acquirer_reconciliation_groups (branch_id);

CREATE INDEX ix_acquirer_reconciliation_groups_tenant_branch ON acquirer_reconciliation_groups (tenant_id, branch_id);

CREATE INDEX ix_acquirer_reconciliation_links_acquirer_item ON acquirer_reconciliation_links (tenant_id, acquirer_statement_item_id);

CREATE INDEX "IX_acquirer_reconciliation_links_acquirer_statement_item_id" ON acquirer_reconciliation_links (acquirer_statement_item_id);

CREATE INDEX ix_acquirer_reconciliation_links_card_expected ON acquirer_reconciliation_links (tenant_id, card_settlement_expected_id);

CREATE INDEX "IX_acquirer_reconciliation_links_card_settlement_expected_id" ON acquirer_reconciliation_links (card_settlement_expected_id);

CREATE INDEX "IX_acquirer_reconciliation_links_cash_movement_id" ON acquirer_reconciliation_links (cash_movement_id);

CREATE INDEX "IX_acquirer_reconciliation_links_group_id" ON acquirer_reconciliation_links (group_id);

CREATE INDEX ix_acquirer_reconciliation_links_tenant_group ON acquirer_reconciliation_links (tenant_id, group_id);

CREATE INDEX "IX_acquirer_statement_imports_branch_id" ON acquirer_statement_imports (branch_id);

CREATE UNIQUE INDEX ux_acquirer_statement_imports_unique_hash ON acquirer_statement_imports (tenant_id, branch_id, acquirer_name, merchant_id, file_hash);

CREATE INDEX "IX_acquirer_statement_items_branch_id" ON acquirer_statement_items (branch_id);

CREATE INDEX "IX_acquirer_statement_items_import_id" ON acquirer_statement_items (import_id);

CREATE INDEX ix_acquirer_statement_items_settlement_date ON acquirer_statement_items (tenant_id, settlement_date);

CREATE INDEX ix_acquirer_statement_items_status ON acquirer_statement_items (tenant_id, branch_id, status);

CREATE UNIQUE INDEX ux_acquirer_statement_items_unique_scope ON acquirer_statement_items (tenant_id, branch_id, acquirer_name, merchant_id, nsu, authorization_code, installment_number, settlement_date);

CREATE INDEX "IX_bank_reconciliation_groups_branch_id" ON bank_reconciliation_groups (branch_id);

CREATE INDEX ix_bank_reconciliation_groups_tenant_branch ON bank_reconciliation_groups (tenant_id, branch_id);

CREATE INDEX "IX_bank_reconciliation_links_cash_movement_id" ON bank_reconciliation_links (cash_movement_id);

CREATE INDEX "IX_bank_reconciliation_links_group_id" ON bank_reconciliation_links (group_id);

CREATE INDEX "IX_bank_reconciliation_links_statement_item_id" ON bank_reconciliation_links (statement_item_id);

CREATE INDEX ix_bank_reconciliation_links_tenant_cash_movement ON bank_reconciliation_links (tenant_id, cash_movement_id);

CREATE INDEX ix_bank_reconciliation_links_tenant_group ON bank_reconciliation_links (tenant_id, group_id);

CREATE INDEX ix_bank_reconciliation_links_tenant_statement_item ON bank_reconciliation_links (tenant_id, statement_item_id);

CREATE INDEX "IX_bank_statement_imports_branch_id" ON bank_statement_imports (branch_id);

CREATE UNIQUE INDEX ux_bank_statement_imports_tenant_branch_account_hash ON bank_statement_imports (tenant_id, branch_id, bank_account_id, file_hash);

CREATE INDEX "IX_bank_statement_items_branch_id" ON bank_statement_items (branch_id);

CREATE INDEX "IX_bank_statement_items_import_id" ON bank_statement_items (import_id);

CREATE INDEX ix_bank_statement_items_tenant_account_date ON bank_statement_items (tenant_id, bank_account_id, tx_date);

CREATE INDEX ix_bank_statement_items_tenant_branch_status ON bank_statement_items (tenant_id, branch_id, status);

CREATE UNIQUE INDEX ux_bank_statement_items_tenant_branch_account_fitid ON bank_statement_items (tenant_id, branch_id, bank_account_id, fit_id);

CREATE INDEX "IX_card_settlements_expected_branch_id" ON card_settlements_expected (branch_id);

CREATE INDEX ix_card_settlements_expected_due_date ON card_settlements_expected (tenant_id, expected_due_date);

CREATE INDEX "IX_card_settlements_expected_sale_id" ON card_settlements_expected (sale_id);

CREATE INDEX "IX_card_settlements_expected_sale_payment_id" ON card_settlements_expected (sale_payment_id);

CREATE INDEX ix_card_settlements_expected_status ON card_settlements_expected (tenant_id, branch_id, status);

CREATE UNIQUE INDEX ux_card_settlements_expected_unique_scope ON card_settlements_expected (tenant_id, branch_id, acquirer_name, merchant_id, nsu, authorization_code, installment_number, expected_due_date);

CREATE INDEX "IX_financial_payable_payment_reversals_financial_payable_id" ON financial_payable_payment_reversals (financial_payable_id);

CREATE INDEX "IX_financial_payable_payment_reversals_financial_payable_payme~" ON financial_payable_payment_reversals (financial_payable_payment_id);

CREATE INDEX "IX_financial_payable_payment_reversals_tenant_id_branch_id_fin~" ON financial_payable_payment_reversals (tenant_id, branch_id, financial_payable_id);

CREATE INDEX "IX_financial_payable_payments_financial_payable_id" ON financial_payable_payments (financial_payable_id);

CREATE INDEX "IX_financial_payable_payments_tenant_id_branch_id_financial_pa~" ON financial_payable_payments (tenant_id, branch_id, financial_payable_id);

CREATE INDEX "IX_financial_receivable_payment_reversals_financial_receivabl~1" ON financial_receivable_payment_reversals (financial_receivable_payment_id);

CREATE INDEX "IX_financial_receivable_payment_reversals_financial_receivable~" ON financial_receivable_payment_reversals (financial_receivable_id);

CREATE INDEX ix_financial_receivable_payment_reversals_tenant_branch_receivable ON financial_receivable_payment_reversals (tenant_id, branch_id, financial_receivable_id);

CREATE INDEX "IX_financial_receivable_payments_financial_receivable_id" ON financial_receivable_payments (financial_receivable_id);

CREATE INDEX ix_financial_receivable_payments_tenant_branch_receivable ON financial_receivable_payments (tenant_id, branch_id, financial_receivable_id);

CREATE UNIQUE INDEX ux_financial_receivable_payments_tenant_idempotency ON financial_receivable_payments (tenant_id, idempotency_key);

INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260903185701_AddReconciliationDomainTablesPure', '10.0.4');

COMMIT;

