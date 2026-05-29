CREATE TABLE IF NOT EXISTS __ef_migrations_history (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___ef_migrations_history" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE EXTENSION IF NOT EXISTS pgcrypto;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE TABLE permissions (
        "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
        "Code" text NOT NULL,
        "Description" text,
        CONSTRAINT "PK_permissions" PRIMARY KEY ("Id"),
        CONSTRAINT ck_permissions_code_format CHECK ("Code" ~ '^[a-z]+(\.[a-z]+)+$')
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE TABLE profiles (
        "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
        "Name" text NOT NULL,
        "Description" text,
        "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
        "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
        "TenantId" uuid NOT NULL,
        CONSTRAINT "PK_profiles" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE TABLE tenants (
        "Id" uuid NOT NULL DEFAULT (gen_random_uuid()),
        "Name" text NOT NULL,
        "Status" text NOT NULL DEFAULT 'active',
        "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
        "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT "PK_tenants" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE TABLE entity_attachments (
        "TenantId" uuid NOT NULL,
        "AttachmentId" uuid NOT NULL,
        "EntityType" text NOT NULL,
        "EntityId" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT "PK_entity_attachments" PRIMARY KEY ("TenantId", "AttachmentId", "EntityType", "EntityId"),
        CONSTRAINT "FK_entity_attachments_attachments_AttachmentId" FOREIGN KEY ("AttachmentId") REFERENCES attachments ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE TABLE profile_permissions (
        "TenantId" uuid NOT NULL,
        "ProfileId" uuid NOT NULL,
        "PermissionId" uuid NOT NULL,
        CONSTRAINT "PK_profile_permissions" PRIMARY KEY ("TenantId", "ProfileId", "PermissionId"),
        CONSTRAINT "FK_profile_permissions_permissions_PermissionId" FOREIGN KEY ("PermissionId") REFERENCES permissions ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_profile_permissions_profiles_ProfileId" FOREIGN KEY ("ProfileId") REFERENCES profiles ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE TABLE user_profiles (
        "TenantId" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "ProfileId" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT "PK_user_profiles" PRIMARY KEY ("TenantId", "UserId", "ProfileId"),
        CONSTRAINT "FK_user_profiles_profiles_ProfileId" FOREIGN KEY ("ProfileId") REFERENCES profiles ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_user_profiles_users_UserId" FOREIGN KEY ("UserId") REFERENCES users ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_attachments_tenant_id ON attachments ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_audit_events_tenant_entity ON audit_events ("TenantId", "EntityType", "EntityId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_audit_events_tenant_occurred_at_desc ON audit_events ("TenantId", "OccurredAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_branches_tenant_id ON branches ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE UNIQUE INDEX ux_branches_tenant_code ON branches ("TenantId", "Code") WHERE "Code" IS NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX "IX_cash_movements_CashSessionId" ON cash_movements ("CashSessionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_cash_movements_tenant_branch_created_at ON cash_movements ("TenantId", "BranchId", "CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_cash_movements_tenant_session_created_at ON cash_movements ("TenantId", "CashSessionId", "CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX "IX_cash_sessions_BranchId" ON cash_sessions ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_cash_sessions_tenant_branch_status ON cash_sessions ("TenantId", "BranchId", "Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_cash_sessions_tenant_opened_at_desc ON cash_sessions ("TenantId", "OpenedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX "IX_customer_change_requests_CustomerId" ON customer_change_requests ("CustomerId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_customer_change_requests_tenant_customer ON customer_change_requests ("TenantId", "CustomerId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_customer_change_requests_tenant_status ON customer_change_requests ("TenantId", "Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX "IX_customers_InsuranceId" ON customers ("InsuranceId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_customers_tenant_created_at_desc ON customers ("TenantId", "CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_customers_tenant_id ON customers ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_doctors_tenant_id ON doctors ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_entity_attachments_attachment ON entity_attachments ("TenantId", "AttachmentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX "IX_entity_attachments_AttachmentId" ON entity_attachments ("AttachmentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_entity_attachments_entity ON entity_attachments ("TenantId", "EntityType", "EntityId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_insurances_tenant_id ON insurances ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_laboratories_tenant_id ON laboratories ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE UNIQUE INDEX ux_permissions_code ON permissions ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE UNIQUE INDEX ux_product_brands_tenant_name ON product_brands ("TenantId", "Name");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX "IX_product_categories_ParentId" ON product_categories ("ParentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE UNIQUE INDEX ux_product_categories_tenant_name ON product_categories ("TenantId", "Name");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE UNIQUE INDEX ux_product_collections_tenant_name ON product_collections ("TenantId", "Name");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX "IX_products_BrandId" ON products ("BrandId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX "IX_products_CategoryId" ON products ("CategoryId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX "IX_products_CollectionId" ON products ("CollectionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_products_tenant_created_at_desc ON products ("TenantId", "CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_products_tenant_id ON products ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_profile_permissions_permission ON profile_permissions ("TenantId", "PermissionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX "IX_profile_permissions_PermissionId" ON profile_permissions ("PermissionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_profile_permissions_profile ON profile_permissions ("TenantId", "ProfileId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX "IX_profile_permissions_ProfileId" ON profile_permissions ("ProfileId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE UNIQUE INDEX ux_profiles_tenant_name ON profiles ("TenantId", "Name");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_suppliers_tenant_id ON suppliers ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_user_profiles_profile ON user_profiles ("TenantId", "ProfileId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX "IX_user_profiles_ProfileId" ON user_profiles ("ProfileId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_user_profiles_user ON user_profiles ("TenantId", "UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX "IX_user_profiles_UserId" ON user_profiles ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    CREATE INDEX ix_users_tenant_id ON users ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
        CREATE UNIQUE INDEX ux_users_tenant_email_lower
        ON users ("TenantId", lower("Email"));
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
        CREATE UNIQUE INDEX ux_customers_tenant_cpf
        ON customers ("TenantId", "Cpf")
        WHERE "Cpf" IS NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
        CREATE UNIQUE INDEX ux_products_tenant_sku
        ON products ("TenantId", "Sku")
        WHERE "Sku" IS NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414143324_InitialPhase1') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260414143324_InitialPhase1', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414200618_AddMustChangePasswordAndRefreshToken') THEN
    ALTER TABLE users ADD must_change_password boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414200618_AddMustChangePasswordAndRefreshToken') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414200618_AddMustChangePasswordAndRefreshToken') THEN
    CREATE INDEX ix_refresh_tokens_tenant_user ON refresh_tokens ("TenantId", "UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414200618_AddMustChangePasswordAndRefreshToken') THEN
    CREATE INDEX "IX_refresh_tokens_UserId" ON refresh_tokens ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414200618_AddMustChangePasswordAndRefreshToken') THEN
    CREATE UNIQUE INDEX ux_refresh_tokens_token_hash ON refresh_tokens ("TokenHash");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260414200618_AddMustChangePasswordAndRefreshToken') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260414200618_AddMustChangePasswordAndRefreshToken', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415125739_AddCashSessionMetadataFields') THEN
    ALTER TABLE cash_sessions ADD "CashId" text NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415125739_AddCashSessionMetadataFields') THEN
    ALTER TABLE cash_sessions ADD "CashLabel" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415125739_AddCashSessionMetadataFields') THEN
    ALTER TABLE cash_sessions ADD "InitialByMethodCents" jsonb;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415125739_AddCashSessionMetadataFields') THEN
    ALTER TABLE cash_sessions ADD "OperatorName" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415125739_AddCashSessionMetadataFields') THEN
    ALTER TABLE cash_sessions ADD "OperatorUserId" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415125739_AddCashSessionMetadataFields') THEN
    ALTER TABLE cash_sessions ADD "Shift" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415125739_AddCashSessionMetadataFields') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260415125739_AddCashSessionMetadataFields', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415182642_AddUniqueIndexesForCpfAndUserEmail') THEN
    CREATE UNIQUE INDEX IF NOT EXISTS ux_customers_tenant_cpf ON customers ("TenantId", "Cpf") WHERE "Cpf" IS NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415182642_AddUniqueIndexesForCpfAndUserEmail') THEN
    CREATE UNIQUE INDEX IF NOT EXISTS ux_users_tenant_email_lower ON users ("TenantId", lower("Email")) WHERE "DeletedAt" IS NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415182642_AddUniqueIndexesForCpfAndUserEmail') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260415182642_AddUniqueIndexesForCpfAndUserEmail', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415185500_AddSalesAndSaleItems') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415185500_AddSalesAndSaleItems') THEN
    CREATE INDEX ix_sales_tenant_id ON sales ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415185500_AddSalesAndSaleItems') THEN
    CREATE INDEX ix_sales_tenant_created_at_desc ON sales ("TenantId", "CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415185500_AddSalesAndSaleItems') THEN
    CREATE INDEX ix_sales_tenant_branch_created_at ON sales ("TenantId", "BranchId", "CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415185500_AddSalesAndSaleItems') THEN
    CREATE INDEX "IX_sales_BranchId" ON sales ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415185500_AddSalesAndSaleItems') THEN
    CREATE INDEX "IX_sales_CustomerId" ON sales ("CustomerId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415185500_AddSalesAndSaleItems') THEN
    CREATE INDEX "IX_sales_DoctorId" ON sales ("DoctorId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415185500_AddSalesAndSaleItems') THEN
    CREATE INDEX "IX_sales_SellerUserId" ON sales ("SellerUserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415185500_AddSalesAndSaleItems') THEN
    ALTER TABLE sales ADD CONSTRAINT ck_sales_type CHECK ("Type" IN ('sale', 'quote', 'consignment'));
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415185500_AddSalesAndSaleItems') THEN
    ALTER TABLE sales ADD CONSTRAINT ck_sales_status CHECK ("Status" IN ('draft', 'completed', 'cancelled'));
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415185500_AddSalesAndSaleItems') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415185500_AddSalesAndSaleItems') THEN
    CREATE INDEX ix_sale_items_sale_id ON sale_items ("SaleId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415185500_AddSalesAndSaleItems') THEN
    CREATE INDEX ix_sale_items_tenant_branch ON sale_items ("TenantId", "BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415185500_AddSalesAndSaleItems') THEN
    CREATE INDEX ix_sale_items_tenant_product ON sale_items ("TenantId", "ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415185500_AddSalesAndSaleItems') THEN
    CREATE INDEX "IX_sale_items_ProductId" ON sale_items ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415185500_AddSalesAndSaleItems') THEN
    ALTER TABLE sale_items ADD CONSTRAINT ck_sale_items_qty_positive CHECK ("Quantity" > 0);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415185500_AddSalesAndSaleItems') THEN
    ALTER TABLE sale_items ADD CONSTRAINT ck_sale_items_totals_nonnegative CHECK ("UnitPrice" >= 0 AND "LineTotal" >= 0);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415185500_AddSalesAndSaleItems') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260415185500_AddSalesAndSaleItems', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415190000_RenamePascalToSnakeCase') THEN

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

    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415190000_RenamePascalToSnakeCase') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260415190000_RenamePascalToSnakeCase', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415191000_Phase2SalesCore') THEN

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

    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260415191000_Phase2SalesCore') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260415191000_Phase2SalesCore', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260417102000_RbacEnterpriseCore') THEN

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

    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260417102000_RbacEnterpriseCore') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260417102000_RbacEnterpriseCore', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260422193734_AddCustomerTenantNameNotDeletedIndex') THEN
    CREATE INDEX IF NOT EXISTS idx_customers_tenant_name_not_deleted ON customers (tenant_id, name) WHERE deleted_at IS NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260422193734_AddCustomerTenantNameNotDeletedIndex') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260422193734_AddCustomerTenantNameNotDeletedIndex', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424140737_AddStockCorePhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424140737_AddStockCorePhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424140737_AddStockCorePhase1') THEN
    CREATE INDEX "IX_stock_balances_branch_id" ON stock_balances (branch_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424140737_AddStockCorePhase1') THEN
    CREATE INDEX "IX_stock_balances_product_id" ON stock_balances (product_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424140737_AddStockCorePhase1') THEN
    CREATE INDEX ix_stock_balances_tenant_branch ON stock_balances (tenant_id, branch_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424140737_AddStockCorePhase1') THEN
    CREATE INDEX ix_stock_balances_tenant_id ON stock_balances (tenant_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424140737_AddStockCorePhase1') THEN
    CREATE INDEX ix_stock_balances_tenant_product ON stock_balances (tenant_id, product_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424140737_AddStockCorePhase1') THEN
    CREATE UNIQUE INDEX ux_stock_balances_tenant_branch_product ON stock_balances (tenant_id, branch_id, product_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424140737_AddStockCorePhase1') THEN
    CREATE INDEX "IX_stock_movements_branch_id" ON stock_movements (branch_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424140737_AddStockCorePhase1') THEN
    CREATE INDEX "IX_stock_movements_product_id" ON stock_movements (product_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424140737_AddStockCorePhase1') THEN
    CREATE INDEX ix_stock_movements_tenant_branch_created_at_desc ON stock_movements (tenant_id, branch_id, created_at);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424140737_AddStockCorePhase1') THEN
    CREATE INDEX ix_stock_movements_tenant_id ON stock_movements (tenant_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424140737_AddStockCorePhase1') THEN
    CREATE INDEX ix_stock_movements_tenant_product_created_at_desc ON stock_movements (tenant_id, product_id, created_at);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424140737_AddStockCorePhase1') THEN
    CREATE INDEX ix_stock_movements_tenant_reference ON stock_movements (tenant_id, reference_type, reference_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424140737_AddStockCorePhase1') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260424140737_AddStockCorePhase1', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424183616_AddStockAdjustmentsPhase15') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424183616_AddStockAdjustmentsPhase15') THEN
    CREATE INDEX "IX_stock_adjustments_branch_id" ON stock_adjustments (branch_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424183616_AddStockAdjustmentsPhase15') THEN
    CREATE INDEX "IX_stock_adjustments_product_id" ON stock_adjustments (product_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424183616_AddStockAdjustmentsPhase15') THEN
    CREATE INDEX "IX_stock_adjustments_tenant_id_branch_id_product_id" ON stock_adjustments (tenant_id, branch_id, product_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424183616_AddStockAdjustmentsPhase15') THEN
    CREATE INDEX "IX_stock_adjustments_tenant_id_created_at" ON stock_adjustments (tenant_id, created_at);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424183616_AddStockAdjustmentsPhase15') THEN
    CREATE INDEX "IX_stock_adjustments_tenant_id_status_created_at" ON stock_adjustments (tenant_id, status, created_at);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424183616_AddStockAdjustmentsPhase15') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260424183616_AddStockAdjustmentsPhase15', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424194956_AddSalesExtraColumns') THEN
    ALTER TABLE sales ADD COLUMN IF NOT EXISTS sale_number text NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424194956_AddSalesExtraColumns') THEN
    ALTER TABLE sales ADD COLUMN IF NOT EXISTS subtotal_amount numeric(12,2) NOT NULL DEFAULT 0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424194956_AddSalesExtraColumns') THEN
    ALTER TABLE sales ADD COLUMN IF NOT EXISTS discount_amount numeric(12,2) NOT NULL DEFAULT 0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424194956_AddSalesExtraColumns') THEN
    ALTER TABLE sales ADD COLUMN IF NOT EXISTS notes text NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424194956_AddSalesExtraColumns') THEN
    ALTER TABLE sales ADD COLUMN IF NOT EXISTS sold_at timestamp with time zone NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260424194956_AddSalesExtraColumns') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260424194956_AddSalesExtraColumns', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428180032_AddProductBarcodesPhaseX') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428180032_AddProductBarcodesPhaseX') THEN
    CREATE INDEX "IX_product_barcodes_product_id" ON product_barcodes (product_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428180032_AddProductBarcodesPhaseX') THEN
    CREATE INDEX ix_product_barcodes_tenant_product_id ON product_barcodes (tenant_id, product_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428180032_AddProductBarcodesPhaseX') THEN
    CREATE UNIQUE INDEX ux_product_barcodes_tenant_barcode ON product_barcodes (tenant_id, barcode) WHERE "deleted_at" IS NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428180032_AddProductBarcodesPhaseX') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260428180032_AddProductBarcodesPhaseX', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX "IX_digital_certificates_branch_id" ON digital_certificates (branch_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX ix_digital_certificates_tenant_branch_status ON digital_certificates (tenant_id, branch_id, status);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX ix_digital_certificates_tenant_id ON digital_certificates (tenant_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX "IX_fiscal_company_settings_branch_id" ON fiscal_company_settings (branch_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX ix_fiscal_company_settings_tenant_branch_created_at_desc ON fiscal_company_settings (tenant_id, branch_id, created_at);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX ix_fiscal_company_settings_tenant_id ON fiscal_company_settings (tenant_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE UNIQUE INDEX ux_fiscal_company_settings_tenant_branch ON fiscal_company_settings (tenant_id, branch_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX "IX_fiscal_document_items_fiscal_document_id" ON fiscal_document_items (fiscal_document_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX "IX_fiscal_document_items_product_id" ON fiscal_document_items (product_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX ix_fiscal_document_items_tenant_branch_document_id ON fiscal_document_items (tenant_id, branch_id, fiscal_document_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX ix_fiscal_document_items_tenant_product_id ON fiscal_document_items (tenant_id, product_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX "IX_fiscal_documents_branch_id" ON fiscal_documents (branch_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX ix_fiscal_documents_tenant_branch_model_series_number ON fiscal_documents (tenant_id, branch_id, model, series, number);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX ix_fiscal_documents_tenant_branch_status ON fiscal_documents (tenant_id, branch_id, status);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX ix_fiscal_documents_tenant_id ON fiscal_documents (tenant_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE UNIQUE INDEX ux_fiscal_documents_tenant_access_key ON fiscal_documents (tenant_id, access_key) WHERE "access_key" IS NOT NULL AND "deleted_at" IS NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX "IX_fiscal_events_fiscal_document_id" ON fiscal_events (fiscal_document_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX ix_fiscal_events_tenant_branch_document_id ON fiscal_events (tenant_id, branch_id, fiscal_document_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX ix_fiscal_events_tenant_branch_type_status ON fiscal_events (tenant_id, branch_id, event_type, status);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX "IX_fiscal_files_fiscal_document_id" ON fiscal_files (fiscal_document_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX ix_fiscal_files_tenant_branch_document_id ON fiscal_files (tenant_id, branch_id, fiscal_document_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX ix_fiscal_files_tenant_storage_key ON fiscal_files (tenant_id, storage_key);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX "IX_fiscal_jobs_fiscal_document_id" ON fiscal_jobs (fiscal_document_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX ix_fiscal_jobs_tenant_branch_status_next_attempt ON fiscal_jobs (tenant_id, branch_id, status, next_attempt_at);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX ix_fiscal_jobs_tenant_document_id ON fiscal_jobs (tenant_id, fiscal_document_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX "IX_fiscal_series_branch_id" ON fiscal_series (branch_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE INDEX ix_fiscal_series_tenant_branch_status ON fiscal_series (tenant_id, branch_id, status);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    CREATE UNIQUE INDEX ux_fiscal_series_tenant_branch_model_series_env ON fiscal_series (tenant_id, branch_id, model, series, environment);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428183130_AddFiscalBasePhase1') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260428183130_AddFiscalBasePhase1', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428191416_AddFiscalPanelPhase4') THEN
    ALTER TABLE fiscal_files ADD content_base64 text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428191416_AddFiscalPanelPhase4') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428191416_AddFiscalPanelPhase4') THEN
    CREATE INDEX "IX_product_fiscal_profiles_product_id" ON product_fiscal_profiles (product_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428191416_AddFiscalPanelPhase4') THEN
    CREATE INDEX ix_product_fiscal_profiles_tenant_created_at_desc ON product_fiscal_profiles (tenant_id, created_at);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428191416_AddFiscalPanelPhase4') THEN
    CREATE UNIQUE INDEX ux_product_fiscal_profiles_tenant_product_id ON product_fiscal_profiles (tenant_id, product_id) WHERE "deleted_at" IS NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428191416_AddFiscalPanelPhase4') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260428191416_AddFiscalPanelPhase4', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428193047_AddFiscalProviderSettings') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428193047_AddFiscalProviderSettings') THEN
    CREATE INDEX "IX_fiscal_provider_settings_branch_id" ON fiscal_provider_settings (branch_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428193047_AddFiscalProviderSettings') THEN
    CREATE INDEX ix_fiscal_provider_settings_tenant_branch_status ON fiscal_provider_settings (tenant_id, branch_id, status);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428193047_AddFiscalProviderSettings') THEN
    CREATE UNIQUE INDEX ux_fiscal_provider_settings_tenant_branch ON fiscal_provider_settings (tenant_id, branch_id) WHERE "deleted_at" IS NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428193047_AddFiscalProviderSettings') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260428193047_AddFiscalProviderSettings', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428194838_AddFiscalProviderLogs') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428194838_AddFiscalProviderLogs') THEN
    CREATE INDEX ix_fiscal_provider_logs_tenant_branch_created_at_desc ON fiscal_provider_logs (tenant_id, branch_id, created_at);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428194838_AddFiscalProviderLogs') THEN
    CREATE INDEX ix_fiscal_provider_logs_tenant_document_created_at_desc ON fiscal_provider_logs (tenant_id, fiscal_document_id, created_at);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260428194838_AddFiscalProviderLogs') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260428194838_AddFiscalProviderLogs', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260429130917_AddFiscalCompanySettingsCsc') THEN
    ALTER TABLE fiscal_company_settings ADD csc_id text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260429130917_AddFiscalCompanySettingsCsc') THEN
    ALTER TABLE fiscal_company_settings ADD csc_token text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260429130917_AddFiscalCompanySettingsCsc') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260429130917_AddFiscalCompanySettingsCsc', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430125236_AddMinimalFinancialArAp') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430125236_AddMinimalFinancialArAp') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430125236_AddMinimalFinancialArAp') THEN
    CREATE INDEX "IX_financial_payables_branch_id" ON financial_payables (branch_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430125236_AddMinimalFinancialArAp') THEN
    CREATE INDEX "IX_financial_payables_supplier_id" ON financial_payables (supplier_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430125236_AddMinimalFinancialArAp') THEN
    CREATE INDEX ix_financial_payables_tenant_branch_id ON financial_payables (tenant_id, branch_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430125236_AddMinimalFinancialArAp') THEN
    CREATE INDEX ix_financial_payables_tenant_id ON financial_payables (tenant_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430125236_AddMinimalFinancialArAp') THEN
    CREATE INDEX ix_financial_payables_tenant_supplier_id ON financial_payables (tenant_id, supplier_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430125236_AddMinimalFinancialArAp') THEN
    CREATE INDEX "IX_financial_receivables_branch_id" ON financial_receivables (branch_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430125236_AddMinimalFinancialArAp') THEN
    CREATE INDEX "IX_financial_receivables_customer_id" ON financial_receivables (customer_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430125236_AddMinimalFinancialArAp') THEN
    CREATE INDEX ix_financial_receivables_tenant_branch_id ON financial_receivables (tenant_id, branch_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430125236_AddMinimalFinancialArAp') THEN
    CREATE INDEX ix_financial_receivables_tenant_customer_id ON financial_receivables (tenant_id, customer_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430125236_AddMinimalFinancialArAp') THEN
    CREATE INDEX ix_financial_receivables_tenant_id ON financial_receivables (tenant_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430125236_AddMinimalFinancialArAp') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260430125236_AddMinimalFinancialArAp', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE TABLE system_schema_tables (
        id uuid NOT NULL DEFAULT (gen_random_uuid()),
        name text NOT NULL,
        display_name text,
        module text,
        sort_order integer NOT NULL DEFAULT 0,
        active boolean NOT NULL DEFAULT TRUE,
        CONSTRAINT "PK_system_schema_tables" PRIMARY KEY (id)
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE TABLE migration_source_columns (
        id uuid NOT NULL DEFAULT (gen_random_uuid()),
        migration_source_table_id uuid NOT NULL,
        name text NOT NULL,
        data_type text,
        nullable boolean NOT NULL DEFAULT TRUE,
        CONSTRAINT "PK_migration_source_columns" PRIMARY KEY (id),
        CONSTRAINT "FK_migration_source_columns_migration_source_tables_migration_~" FOREIGN KEY (migration_source_table_id) REFERENCES migration_source_tables (id) ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE INDEX ix_migration_audit_logs_job_id ON migration_audit_logs (migration_job_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE INDEX ix_migration_audit_logs_occurred_at_desc ON migration_audit_logs (occurred_at);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE INDEX ix_migration_column_mappings_source_column_id ON migration_column_mappings (migration_source_column_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE INDEX ix_migration_column_mappings_table_mapping_id ON migration_column_mappings (migration_table_mapping_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE UNIQUE INDEX ux_migration_column_mappings_table_source_column ON migration_column_mappings (migration_table_mapping_id, migration_source_column_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE INDEX ix_migration_errors_job_id ON migration_errors (migration_job_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE INDEX ix_migration_errors_source_table_id ON migration_errors (migration_source_table_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE INDEX ix_migration_errors_staging_row_id ON migration_errors (migration_staging_row_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE INDEX ix_migration_jobs_created_at_desc ON migration_jobs (created_at);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE INDEX ix_migration_jobs_target_tenant_branch_id ON migration_jobs (target_tenant_id, target_branch_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE INDEX ix_migration_jobs_target_tenant_id ON migration_jobs (target_tenant_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE INDEX ix_migration_source_columns_table_id ON migration_source_columns (migration_source_table_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE UNIQUE INDEX ux_migration_source_columns_table_name ON migration_source_columns (migration_source_table_id, name);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE INDEX ix_migration_source_tables_source_id ON migration_source_tables (migration_source_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE UNIQUE INDEX ux_migration_source_tables_source_name ON migration_source_tables (migration_source_id, name);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE INDEX ix_migration_sources_migration_job_id ON migration_sources (migration_job_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE INDEX ix_migration_staging_batches_job_id ON migration_staging_batches (migration_job_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE INDEX ix_migration_staging_batches_table_mapping_id ON migration_staging_batches (migration_table_mapping_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE INDEX ix_migration_staging_rows_batch_id ON migration_staging_rows (migration_staging_batch_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE UNIQUE INDEX ux_migration_staging_rows_batch_row_number ON migration_staging_rows (migration_staging_batch_id, row_number);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE INDEX ix_migration_table_mappings_job_id ON migration_table_mappings (migration_job_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE INDEX ix_migration_table_mappings_source_table_id ON migration_table_mappings (migration_source_table_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE UNIQUE INDEX ux_migration_table_mappings_job_source_table ON migration_table_mappings (migration_job_id, migration_source_table_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE INDEX ix_system_schema_columns_table_id ON system_schema_columns (system_schema_table_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE UNIQUE INDEX ux_system_schema_columns_table_name ON system_schema_columns (system_schema_table_id, name);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    CREATE UNIQUE INDEX ux_system_schema_tables_name ON system_schema_tables (name);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430130313_AddMigrationEngineCorePhase1') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260430130313_AddMigrationEngineCorePhase1', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430132049_AddMigrationEngineRollbackTrackingAndErrorsV2') THEN
    ALTER TABLE migration_errors ADD severity text NOT NULL DEFAULT 'error';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430132049_AddMigrationEngineRollbackTrackingAndErrorsV2') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430132049_AddMigrationEngineRollbackTrackingAndErrorsV2') THEN
    ALTER TABLE migration_errors ADD CONSTRAINT ck_migration_errors_severity CHECK ("severity" IN ('error', 'warning'));
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430132049_AddMigrationEngineRollbackTrackingAndErrorsV2') THEN
    CREATE INDEX ix_migration_imported_entities_job_id ON migration_imported_entities (migration_job_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430132049_AddMigrationEngineRollbackTrackingAndErrorsV2') THEN
    CREATE INDEX ix_migration_imported_entities_staging_row_id ON migration_imported_entities (migration_staging_row_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430132049_AddMigrationEngineRollbackTrackingAndErrorsV2') THEN
    CREATE UNIQUE INDEX ux_migration_imported_entities_job_entity ON migration_imported_entities (migration_job_id, entity_type, entity_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430132049_AddMigrationEngineRollbackTrackingAndErrorsV2') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260430132049_AddMigrationEngineRollbackTrackingAndErrorsV2', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430185338_AddMigrationTemplatesPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430185338_AddMigrationTemplatesPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430185338_AddMigrationTemplatesPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430185338_AddMigrationTemplatesPhase1') THEN
    CREATE UNIQUE INDEX ux_migration_template_column_mappings_template_table_source_target ON migration_template_column_mappings (migration_template_id, source_table_name, target_table_name, source_column_name, target_column_path);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430185338_AddMigrationTemplatesPhase1') THEN
    CREATE UNIQUE INDEX ux_migration_template_table_mappings_template_source_target ON migration_template_table_mappings (migration_template_id, source_table_name, target_table_name);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430185338_AddMigrationTemplatesPhase1') THEN
    CREATE INDEX ix_migration_templates_source_system_name ON migration_templates (source_system_name);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260430185338_AddMigrationTemplatesPhase1') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260430185338_AddMigrationTemplatesPhase1', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504111500_AddBillingCompetenceAndLifecycle') THEN
    ALTER TABLE subscription_invoices ADD competence character varying(7);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504111500_AddBillingCompetenceAndLifecycle') THEN
    ALTER TABLE subscription_invoices ADD overdue_at timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504111500_AddBillingCompetenceAndLifecycle') THEN
    ALTER TABLE subscription_invoices ADD provider_status character varying(60);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504111500_AddBillingCompetenceAndLifecycle') THEN
    ALTER TABLE subscription_invoices ADD payment_link_url character varying(500);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504111500_AddBillingCompetenceAndLifecycle') THEN
    ALTER TABLE subscription_invoices ADD boleto_url character varying(500);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504111500_AddBillingCompetenceAndLifecycle') THEN
    ALTER TABLE subscription_invoices ADD pix_copy_paste character varying(2000);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504111500_AddBillingCompetenceAndLifecycle') THEN
    ALTER TABLE subscriptions ADD past_due_at timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504111500_AddBillingCompetenceAndLifecycle') THEN
    ALTER TABLE subscriptions ADD suspended_at timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504111500_AddBillingCompetenceAndLifecycle') THEN
    ALTER TABLE subscriptions ADD reactivated_at timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504111500_AddBillingCompetenceAndLifecycle') THEN

    UPDATE subscription_invoices
    SET competence = to_char(issue_date, 'YYYY-MM')
    WHERE competence IS NULL OR competence = '';

    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504111500_AddBillingCompetenceAndLifecycle') THEN
    ALTER TABLE subscription_invoices ALTER COLUMN competence TYPE character varying(7);
    ALTER TABLE subscription_invoices ALTER COLUMN competence SET NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504111500_AddBillingCompetenceAndLifecycle') THEN
    ALTER TABLE subscription_invoices ADD CONSTRAINT ck_subscription_invoices_competence CHECK ("competence" ~ '^\\d{4}-\\d{2}$');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504111500_AddBillingCompetenceAndLifecycle') THEN
    CREATE UNIQUE INDEX ux_subscription_invoices_tenant_subscription_competence ON subscription_invoices (tenant_id, subscription_id, competence) WHERE "deleted_at" IS NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504111500_AddBillingCompetenceAndLifecycle') THEN
    CREATE UNIQUE INDEX ux_subscription_payments_tenant_provider_payment_id ON subscription_payments (tenant_id, provider, provider_payment_id) WHERE "provider_payment_id" IS NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504111500_AddBillingCompetenceAndLifecycle') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260504111500_AddBillingCompetenceAndLifecycle', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504123227_AddTenantCnpjRootAndSignupTrialPhase1') THEN
    ALTER TABLE tenants ADD billing_email character varying(250);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504123227_AddTenantCnpjRootAndSignupTrialPhase1') THEN
    ALTER TABLE tenants ADD cnpj_root character varying(8);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504123227_AddTenantCnpjRootAndSignupTrialPhase1') THEN
    ALTER TABLE tenants ADD next_billing_at timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504123227_AddTenantCnpjRootAndSignupTrialPhase1') THEN
    ALTER TABLE tenants ADD subscription_status character varying(30) NOT NULL DEFAULT 'trialing';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504123227_AddTenantCnpjRootAndSignupTrialPhase1') THEN
    ALTER TABLE tenants ADD trial_ends_at timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504123227_AddTenantCnpjRootAndSignupTrialPhase1') THEN
    ALTER TABLE tenants ADD trial_started_at timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504123227_AddTenantCnpjRootAndSignupTrialPhase1') THEN
    ALTER TABLE branches ADD cnpj character varying(14);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504123227_AddTenantCnpjRootAndSignupTrialPhase1') THEN
    CREATE UNIQUE INDEX ux_tenants_cnpj_root ON tenants (cnpj_root) WHERE "cnpj_root" IS NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504123227_AddTenantCnpjRootAndSignupTrialPhase1') THEN
    CREATE UNIQUE INDEX ux_branches_tenant_cnpj ON branches (tenant_id, cnpj) WHERE "cnpj" IS NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504123227_AddTenantCnpjRootAndSignupTrialPhase1') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260504123227_AddTenantCnpjRootAndSignupTrialPhase1', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504125218_AddBillingBasePhase2') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504125218_AddBillingBasePhase2') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504125218_AddBillingBasePhase2') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504125218_AddBillingBasePhase2') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504125218_AddBillingBasePhase2') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504125218_AddBillingBasePhase2') THEN
    CREATE UNIQUE INDEX ux_payment_provider_customers_provider_customer_id ON payment_provider_customers (provider, customer_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504125218_AddBillingBasePhase2') THEN
    CREATE UNIQUE INDEX ux_payment_provider_customers_tenant_id ON payment_provider_customers (tenant_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504125218_AddBillingBasePhase2') THEN
    CREATE INDEX ix_payment_webhook_events_provider_received_at_desc ON payment_webhook_events (provider, received_at);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504125218_AddBillingBasePhase2') THEN
    CREATE UNIQUE INDEX ux_payment_webhook_events_provider_event_id ON payment_webhook_events (provider, event_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504125218_AddBillingBasePhase2') THEN
    CREATE INDEX "IX_subscription_invoices_subscription_id" ON subscription_invoices (subscription_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504125218_AddBillingBasePhase2') THEN
    CREATE INDEX ix_subscription_invoices_tenant_id ON subscription_invoices (tenant_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504125218_AddBillingBasePhase2') THEN
    CREATE INDEX ix_subscription_invoices_tenant_status_due_date ON subscription_invoices (tenant_id, status, due_date);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504125218_AddBillingBasePhase2') THEN
    CREATE INDEX ix_subscription_invoices_tenant_subscription_due_date ON subscription_invoices (tenant_id, subscription_id, due_date);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504125218_AddBillingBasePhase2') THEN
    CREATE INDEX "IX_subscription_payments_invoice_id" ON subscription_payments (invoice_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504125218_AddBillingBasePhase2') THEN
    CREATE INDEX ix_subscription_payments_tenant_id ON subscription_payments (tenant_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504125218_AddBillingBasePhase2') THEN
    CREATE INDEX ix_subscription_payments_tenant_invoice_paid_at ON subscription_payments (tenant_id, invoice_id, paid_at);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504125218_AddBillingBasePhase2') THEN
    CREATE INDEX ix_subscriptions_tenant_status ON subscriptions (tenant_id, status);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504125218_AddBillingBasePhase2') THEN
    CREATE UNIQUE INDEX ux_subscriptions_tenant_id ON subscriptions (tenant_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504125218_AddBillingBasePhase2') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260504125218_AddBillingBasePhase2', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504182135_AddCompanyProfileOnboardingPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504182135_AddCompanyProfileOnboardingPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504182135_AddCompanyProfileOnboardingPhase1') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504182135_AddCompanyProfileOnboardingPhase1') THEN
    CREATE UNIQUE INDEX ux_company_addresses_company_profile_id ON company_addresses (company_profile_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504182135_AddCompanyProfileOnboardingPhase1') THEN
    CREATE UNIQUE INDEX ux_company_legal_responsibles_company_profile_id ON company_legal_responsibles (company_profile_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504182135_AddCompanyProfileOnboardingPhase1') THEN
    CREATE UNIQUE INDEX ux_company_profiles_cnpj ON company_profiles (cnpj);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504182135_AddCompanyProfileOnboardingPhase1') THEN
    CREATE UNIQUE INDEX ux_company_profiles_cnpj_root ON company_profiles (cnpj_root);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504182135_AddCompanyProfileOnboardingPhase1') THEN
    CREATE UNIQUE INDEX ux_company_profiles_tenant_id ON company_profiles (tenant_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504182135_AddCompanyProfileOnboardingPhase1') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260504182135_AddCompanyProfileOnboardingPhase1', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504204105_AddSignupV2TenantAndUserFields') THEN
    ALTER TABLE users ADD first_name character varying(80);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504204105_AddSignupV2TenantAndUserFields') THEN
    ALTER TABLE users ADD last_name character varying(160);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504204105_AddSignupV2TenantAndUserFields') THEN
    ALTER TABLE users ADD secondary_email character varying(250);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504204105_AddSignupV2TenantAndUserFields') THEN
    ALTER TABLE tenants ADD domain_slug character varying(80);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504204105_AddSignupV2TenantAndUserFields') THEN
    ALTER TABLE tenants ADD internal_email_domain character varying(160);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504204105_AddSignupV2TenantAndUserFields') THEN
    ALTER TABLE tenants ADD plan_code character varying(30);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504204105_AddSignupV2TenantAndUserFields') THEN
    ALTER TABLE users ADD CONSTRAINT ck_users_secondary_email_trimmed CHECK ("secondary_email" IS NULL OR "secondary_email" = btrim("secondary_email"));
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504204105_AddSignupV2TenantAndUserFields') THEN
    CREATE UNIQUE INDEX ux_tenants_domain_slug ON tenants (domain_slug) WHERE "domain_slug" IS NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260504204105_AddSignupV2TenantAndUserFields') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260504204105_AddSignupV2TenantAndUserFields', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260505165500_AddCustomerCommercialRulesCore') THEN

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

    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260505165500_AddCustomerCommercialRulesCore') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260505165500_AddCustomerCommercialRulesCore', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260506113000_AddDiscountTablesAndSaleItemDiscountTraceability') THEN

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
        deleted_at timestamptz NULL,
        CONSTRAINT fk_discount_table_rules_discount_tables_discount_table_id FOREIGN KEY (discount_table_id) REFERENCES public.discount_tables (id) ON DELETE CASCADE,
        CONSTRAINT fk_discount_table_rules_product_categories_product_category_id FOREIGN KEY (product_category_id) REFERENCES public.product_categories (id) ON DELETE SET NULL,
        CONSTRAINT fk_discount_table_rules_product_brands_product_brand_id FOREIGN KEY (product_brand_id) REFERENCES public.product_brands (id) ON DELETE SET NULL,
        CONSTRAINT fk_discount_table_rules_products_product_id FOREIGN KEY (product_id) REFERENCES public.products (id) ON DELETE SET NULL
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
        deleted_at timestamptz NULL,
        CONSTRAINT fk_customer_discount_table_links_customers_customer_id FOREIGN KEY (customer_id) REFERENCES public.customers (id) ON DELETE CASCADE,
        CONSTRAINT fk_customer_discount_table_links_discount_tables_discount_table_id FOREIGN KEY (discount_table_id) REFERENCES public.discount_tables (id) ON DELETE CASCADE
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
        deleted_at timestamptz NULL,
        CONSTRAINT fk_customer_group_discount_table_links_customer_groups_customer_group_id FOREIGN KEY (customer_group_id) REFERENCES public.customer_groups (id) ON DELETE CASCADE,
        CONSTRAINT fk_customer_group_discount_table_links_discount_tables_discount_table_id FOREIGN KEY (discount_table_id) REFERENCES public.discount_tables (id) ON DELETE CASCADE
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
        deleted_at timestamptz NULL,
        CONSTRAINT fk_agreement_discount_table_links_customer_agreements_agreement_id FOREIGN KEY (agreement_id) REFERENCES public.customer_agreements (id) ON DELETE CASCADE,
        CONSTRAINT fk_agreement_discount_table_links_discount_tables_discount_table_id FOREIGN KEY (discount_table_id) REFERENCES public.discount_tables (id) ON DELETE CASCADE
    );

    CREATE UNIQUE INDEX IF NOT EXISTS ux_agreement_discount_table_links_tenant_agreement_discount_table_not_deleted
        ON public.agreement_discount_table_links (tenant_id, agreement_id, discount_table_id)
        WHERE deleted_at IS NULL;

    CREATE INDEX IF NOT EXISTS ix_agreement_discount_table_links_tenant_agreement_id
        ON public.agreement_discount_table_links (tenant_id, agreement_id);

    CREATE INDEX IF NOT EXISTS ix_agreement_discount_table_links_tenant_discount_table_id
        ON public.agreement_discount_table_links (tenant_id, discount_table_id);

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

    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260506113000_AddDiscountTablesAndSaleItemDiscountTraceability') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260506113000_AddDiscountTablesAndSaleItemDiscountTraceability', '10.0.4');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260508114600_AddSellerProfilesAndUserInternalCodeUnique') THEN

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

    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260508114600_AddSellerProfilesAndUserInternalCodeUnique') THEN

    CREATE UNIQUE INDEX IF NOT EXISTS ux_users_tenant_internal_code_numeric
    ON users (tenant_id, internal_code)
    WHERE deleted_at IS NULL
      AND internal_code ~ '^[0-9]+$';

    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260508114600_AddSellerProfilesAndUserInternalCodeUnique') THEN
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
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260508114600_AddSellerProfilesAndUserInternalCodeUnique') THEN
    CREATE INDEX ix_seller_profiles_tenant_id ON seller_profiles (tenant_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260508114600_AddSellerProfilesAndUserInternalCodeUnique') THEN
    CREATE UNIQUE INDEX ux_seller_profiles_tenant_user_id ON seller_profiles (tenant_id, user_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM __ef_migrations_history WHERE "MigrationId" = '20260508114600_AddSellerProfilesAndUserInternalCodeUnique') THEN
    INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
    VALUES ('20260508114600_AddSellerProfilesAndUserInternalCodeUnique', '10.0.4');
    END IF;
END $EF$;
COMMIT;

