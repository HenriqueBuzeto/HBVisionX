-- SQL Seed para FASE 13 - Admin SaaS Interno
-- Insere o perfil Master, as permissões administrativas básicas e o primeiro usuário master de suporte.

-- 1. Inserir permissões administrativas internas básicas
INSERT INTO internal_admin_permissions (id, key, description) VALUES
  ('a1b2c3d4-e5f6-7a8b-9c0d-1e2f3a4b5c6d', 'admin.dashboard.view', 'Visualizar dashboard administrativo global'),
  ('b2c3d4e5-f67a-8b9c-0d1e-2f3a4b5c6d7e', 'admin.tenants.view', 'Visualizar listagem e detalhes de tenants reais'),
  ('c3d4e5f6-7a8b-9c0d-1e2f-3a4b5c6d7e8f', 'admin.tenants.manage', 'Alterar planos, bloquear, suspender ou reativar tenants'),
  ('d4e5f67a-8b9c-0d1e-2f3a-4b5c6d7e8f9a', 'admin.finance.view', 'Visualizar faturamento global e cobranças dos tenants'),
  ('e5f67a8b-9c0d-1e2f-3a4b-5c6d7e8f9a0b', 'admin.finance.cancel_invoice', 'Cancelar boletos ou cobranças geradas incorretamente'),
  ('f67a8b9c-0d1e-2f3a-4b5c-6d7e8f9a0b1c', 'admin.finance.manual_settlement', 'Realizar baixa manual de faturamento com justificativa'),
  ('7a8b9c0d-1e2f-3a4b-5c6d-7e8f9a0b1c2d', 'admin.finance.trust_release', 'Liberar acesso do tenant em modo confiança (inadimplência)'),
  ('8b9c0d1e-2f3a-4b5c-6d7e-8f9a0b1c2d3e', 'admin.backups.view', 'Visualizar logs e status de backups reais do ERP'),
  ('9c0d1e2f-3a4b-5c6d-7e8f-9a0b1c2d3e4f', 'admin.migrations.view', 'Visualizar projetos de migração de dados do Transfer Engine'),
  ('0d1e2f3a-4b5c-6d7e-8f9a-0b1c2d3e4f5a', 'admin.migrations.map_tables', 'Mapear e aprovar estruturas no Transfer Engine'),
  ('1e2f3a4b-5c6d-7e8f-9a0b-1c2d3e4f5a6b', 'admin.users.view', 'Visualizar equipe de suporte administrativo interno'),
  ('2e2f3a4b-5c6d-7e8f-9a0b-1c2d3e4f5a6c', 'admin.users.create', 'Cadastrar novos usuários internos de suporte'),
  ('3e2f3a4b-5c6d-7e8f-9a0b-1c2d3e4f5a6d', 'admin.users.manage_permissions', 'Alterar permissões RBAC de usuários suporte'),
  ('4e2f3a4b-5c6d-7e8f-9a0b-1c2d3e4f5a6e', 'admin.audit.view', 'Acessar e pesquisar logs de auditoria imutável do Admin')
ON CONFLICT (id) DO NOTHING;

-- 2. Inserir perfis internos básicos
INSERT INTO internal_admin_roles (id, name, description) VALUES
  ('5e2f3a4b-5c6d-7e8f-9a0b-1c2d3e4f5a6f', 'Master Owner', 'Acesso total e gerenciamento de permissões da equipe'),
  ('6e2f3a4b-5c6d-7e8f-9a0b-1c2d3e4f5a7a', 'Supervisor Financeiro', 'Gestão financeira e liberação em modo confiança'),
  ('7e2f3a4b-5c6d-7e8f-9a0b-1c2d3e4f5a7b', 'Suporte N1', 'Acesso básico a listagens de empresas e status')
ON CONFLICT (id) DO NOTHING;

-- 3. Inserir Usuário Master inicial
-- Senha padrão inserida: 'admin123' (hash BCrypt gerado abaixo)
INSERT INTO internal_admin_users (id, name, email, password_hash, status, mfa_enabled, created_at) VALUES
  ('00000000-0000-0000-0000-000000000001', 'Master Owner', 'master@oticasaas.com', '$2a$11$0FfXoBqXnN7.W/3n5m801eXF5Msn7g76i.s849a9o6.V2b1b3b3b3', 'active', false, NOW())
ON CONFLICT (id) DO NOTHING;

-- 4. Vincular todas as permissões administrativas ao Usuário Master inicial
INSERT INTO internal_admin_user_permissions (id, internal_admin_user_id, permission_key) VALUES
  (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', 'admin.dashboard.view'),
  (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', 'admin.tenants.view'),
  (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', 'admin.tenants.manage'),
  (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', 'admin.finance.view'),
  (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', 'admin.finance.cancel_invoice'),
  (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', 'admin.finance.manual_settlement'),
  (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', 'admin.finance.trust_release'),
  (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', 'admin.backups.view'),
  (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', 'admin.migrations.view'),
  (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', 'admin.migrations.map_tables'),
  (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', 'admin.users.view'),
  (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', 'admin.users.create'),
  (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', 'admin.users.manage_permissions'),
  (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', 'admin.audit.view')
ON CONFLICT (internal_admin_user_id, permission_key) DO NOTHING;
