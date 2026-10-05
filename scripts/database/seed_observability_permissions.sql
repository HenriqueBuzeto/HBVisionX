-- Adicionar novas permissões de observabilidade para o painel administrativo
INSERT INTO internal_admin_permissions (id, key, description) VALUES
  ('7b8b9c0d-1e2f-3a4b-5c6d-7e8f9a0b1c2d', 'admin.observability.view', 'Visualizar dashboards de observabilidade, scores e logs de auditoria')
ON CONFLICT (id) DO NOTHING;

-- Associar novas permissões de observabilidade ao usuário Master Owner
INSERT INTO internal_admin_user_permissions (id, internal_admin_user_id, permission_key) VALUES
  (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', 'admin.observability.view')
ON CONFLICT (internal_admin_user_id, permission_key) DO NOTHING;
