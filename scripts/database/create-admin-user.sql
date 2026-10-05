-- Criar tenant
INSERT INTO tenants (id, name, status, domain_slug, created_at, updated_at)
VALUES ('22222222-2222-2222-2222-222222222222', 'HB Studio Dev', 'active', 'hbstudiodev', NOW(), NOW())
ON CONFLICT (id) DO NOTHING;

-- Ensure pgcrypto is available
CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- Criar usuário admin
INSERT INTO users (id, tenant_id, email, name, first_name, last_name, password_hash, internal_code, created_at, updated_at, status, is_pdv_user, is_backoffice_user)
VALUES (
    '06e9fab3-7f32-4831-a4f3-609984bd481c',
    '22222222-2222-2222-2222-222222222222',
    'admin@oticasaas.com',
    'Admin User',
    'Admin',
    'User',
    crypt('123456', gen_salt('bf', 11)),
    '001',
    NOW(),
    NOW(),
    'active',
    true,
    true
)
ON CONFLICT (id) DO UPDATE SET password_hash = EXCLUDED.password_hash;

-- Criar branch
INSERT INTO branches (id, tenant_id, name, code, address, created_at, updated_at)
VALUES (
    '790c0f8b-f816-4242-88d2-97e77098a71a',
    '22222222-2222-2222-2222-222222222222',
    'Matriz Centro',
    '001',
    '{"street":"Rua Central","number":"123","city":"São Paulo","state":"SP"}',
    NOW(),
    NOW()
)
ON CONFLICT (id) DO NOTHING;
