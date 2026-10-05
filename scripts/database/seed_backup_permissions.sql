-- Adicionar novas permissões de backup para o painel administrativo
INSERT INTO internal_admin_permissions (id, key, description) VALUES
  ('5a8b9c0d-1e2f-3a4b-5c6d-7e8f9a0b1c2d', 'admin.backups.manage', 'Disparar e gerenciar backups e validação sandbox'),
  ('6a8b9c0d-1e2f-3a4b-5c6d-7e8f9a0b1c2d', 'admin.backups.restore', 'Executar restore completo ou parcial do banco de dados')
ON CONFLICT (id) DO NOTHING;

-- Associar novas permissões de backup ao usuário Master Owner
INSERT INTO internal_admin_user_permissions (id, internal_admin_user_id, permission_key) VALUES
  (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', 'admin.backups.manage'),
  (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', 'admin.backups.restore')
ON CONFLICT (internal_admin_user_id, permission_key) DO NOTHING;
