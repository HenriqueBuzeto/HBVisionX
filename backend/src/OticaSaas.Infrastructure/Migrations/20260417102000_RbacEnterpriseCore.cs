using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations;

public partial class RbacEnterpriseCore : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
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
");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
DROP TABLE IF EXISTS public.permission_change_logs;
DROP TABLE IF EXISTS public.user_sessions;
DROP TABLE IF EXISTS public.security_policies;
DROP TABLE IF EXISTS public.user_scopes;
DROP TABLE IF EXISTS public.user_permission_overrides;
");
    }
}
