BEGIN;

-- 1. Insert the permissions into the `permissions` table
INSERT INTO permissions (id, code, module, resource, action, display_name, created_at)
VALUES 
  (gen_random_uuid(), 'purchases.reconciliation.view', 'compras', 'conferencias', 'view', 'Visualizar Conferências', NOW()),
  (gen_random_uuid(), 'purchases.reconciliation.view_all_branches', 'compras', 'conferencias', 'view_all_branches', 'Visualizar Todas as Filiais', NOW()),
  (gen_random_uuid(), 'purchases.reconciliation.view_details', 'compras', 'conferencias', 'view_details', 'Visualizar Detalhes', NOW()),
  (gen_random_uuid(), 'purchases.reconciliation.view_audit', 'compras', 'conferencias', 'view_audit', 'Visualizar Auditoria', NOW()),
  (gen_random_uuid(), 'purchases.reconciliation.review', 'compras', 'conferencias', 'review', 'Revisar Conferência', NOW()),
  (gen_random_uuid(), 'purchases.reconciliation.resolve_divergence', 'compras', 'conferencias', 'resolve_divergence', 'Resolver Divergências', NOW()),
  (gen_random_uuid(), 'purchases.reconciliation.override_divergence', 'compras', 'conferencias', 'override_divergence', 'Sobrescrever Divergências', NOW()),
  (gen_random_uuid(), 'purchases.reconciliation.submit_approval', 'compras', 'conferencias', 'submit_approval', 'Enviar para Aprovação', NOW()),
  (gen_random_uuid(), 'purchases.reconciliation.approve', 'compras', 'conferencias', 'approve', 'Aprovar Conferência', NOW()),
  (gen_random_uuid(), 'purchases.reconciliation.post', 'compras', 'conferencias', 'post', 'Lançar/Postar', NOW()),
  (gen_random_uuid(), 'purchases.reconciliation.reverse', 'compras', 'conferencias', 'reverse', 'Reverter Conferência', NOW())
ON CONFLICT (code) DO NOTHING;

-- 2. Link permissions to profiles across ALL tenants
-- Helper to link specific permissions to specific profile names

-- Administrador SaaS & Proprietário -> Todas as permissões
INSERT INTO profile_permissions (tenant_id, profile_id, permission_id)
SELECT p.tenant_id, p.id, per.id 
FROM profiles p
CROSS JOIN permissions per
WHERE p.name IN ('Administrador', 'Administrador SaaS', 'Proprietário')
  AND per.code LIKE 'purchases.reconciliation.%'
ON CONFLICT DO NOTHING;

-- Gerente -> view, details, review, resolve, submit, approve, post, audit
INSERT INTO profile_permissions (tenant_id, profile_id, permission_id)
SELECT p.tenant_id, p.id, per.id 
FROM profiles p
CROSS JOIN permissions per
WHERE p.name = 'Gerente'
  AND per.code IN (
      'purchases.reconciliation.view',
      'purchases.reconciliation.view_details',
      'purchases.reconciliation.review',
      'purchases.reconciliation.resolve_divergence',
      'purchases.reconciliation.submit_approval',
      'purchases.reconciliation.approve',
      'purchases.reconciliation.post',
      'purchases.reconciliation.view_audit'
  )
ON CONFLICT DO NOTHING;

-- Operador de compras -> view, details, review, resolve
INSERT INTO profile_permissions (tenant_id, profile_id, permission_id)
SELECT p.tenant_id, p.id, per.id 
FROM profiles p
CROSS JOIN permissions per
WHERE p.name = 'Operador de Compras'
  AND per.code IN (
      'purchases.reconciliation.view',
      'purchases.reconciliation.view_details',
      'purchases.reconciliation.review',
      'purchases.reconciliation.resolve_divergence'
  )
ON CONFLICT DO NOTHING;

-- Financeiro -> view, details, audit
INSERT INTO profile_permissions (tenant_id, profile_id, permission_id)
SELECT p.tenant_id, p.id, per.id 
FROM profiles p
CROSS JOIN permissions per
WHERE p.name = 'Financeiro'
  AND per.code IN (
      'purchases.reconciliation.view',
      'purchases.reconciliation.view_details',
      'purchases.reconciliation.view_audit'
  )
ON CONFLICT DO NOTHING;

COMMIT;
