-- Script de Seed Simplificado para Banco de Dados
-- Execute este arquivo em pgAdmin ou DBeaver

-- Tenants
INSERT INTO tenants (id, name, status, created_at, updated_at) VALUES
('550e8400-e29b-41d4-a716-446655440000', 'Ótica Demo', 'active', NOW() - INTERVAL '1 year', NOW()),
('550e8400-e29b-41d4-a716-446655440001', 'Ótica Centro', 'active', NOW() - INTERVAL '6 months', NOW()),
('550e8400-e29b-41d4-a716-446655440002', 'Ótica Shopping', 'active', NOW() - INTERVAL '3 months', NOW());

-- Branches
INSERT INTO branches (id, tenant_id, name, code, address, created_at, updated_at) VALUES
('660e8400-e29b-41d4-a716-446655440000', '550e8400-e29b-41d4-a716-446655440000', 'Matriz - São Paulo', 'SP001', '{"street": "Rua Augusta, 1000", "city": "São Paulo", "state": "SP", "zip_code": "01310-100", "phone": "(11) 3456-7890"}', NOW() - INTERVAL '1 year', NOW()),
('660e8400-e29b-41d4-a716-446655440001', '550e8400-e29b-41d4-a716-446655440000', 'Filial - Campinas', 'SP002', '{"street": "Av. Brasil, 500", "city": "Campinas", "state": "SP", "zip_code": "13010-010", "phone": "(19) 3456-7890"}', NOW() - INTERVAL '8 months', NOW());

-- Users
INSERT INTO users (id, tenant_id, email, name, password_hash, status, created_at, updated_at) VALUES
('770e8400-e29b-41d4-a716-446655440000', '550e8400-e29b-41d4-a716-446655440000', 'admin@oticademo.com.br', 'Admin Demo', '$2a$10$placeholder_hash_for_admin', 'active', NOW() - INTERVAL '1 year', NOW()),
('770e8400-e29b-41d4-a716-446655440001', '550e8400-e29b-41d4-a716-446655440000', 'joao@oticademo.com.br', 'Vendedor João', '$2a$10$placeholder_hash_for_joao', 'active', NOW() - INTERVAL '10 months', NOW()),
('770e8400-e29b-41d4-a716-446655440002', '550e8400-e29b-41d4-a716-446655440000', 'maria@oticademo.com.br', 'Vendedor Maria', '$2a$10$placeholder_hash_for_maria', 'active', NOW() - INTERVAL '8 months', NOW());

-- Seller Profiles
INSERT INTO seller_profiles (id, tenant_id, user_id, commission_percent, monthly_goal_amount, created_at, updated_at) VALUES
('880e8400-e29b-41d4-a716-446655440000', '550e8400-e29b-41d4-a716-446655440000', '770e8400-e29b-41d4-a716-446655440001', 5.0, 50000.00, NOW() - INTERVAL '10 months', NOW()),
('880e8400-e29b-41d4-a716-446655440001', '550e8400-e29b-41d4-a716-446655440000', '770e8400-e29b-41d4-a716-446655440002', 4.5, 40000.00, NOW() - INTERVAL '8 months', NOW());

-- Customers (primeiros 5)
INSERT INTO customers (id, tenant_id, name, cpf, phone, email, address, birth_date, created_at, updated_at) VALUES
('990e8400-e29b-41d4-a716-446655440000', '550e8400-e29b-41d4-a716-446655440000', 'Ana Silva', NULL, '(11) 91234-5678', 'ana.silva@email.com', '{"street": "Rua A, 100", "city": "São Paulo", "state": "SP", "zip_code": "01000-000"}', '1985-03-15', NOW() - INTERVAL '11 months', NOW()),
('990e8400-e29b-41d4-a716-446655440001', '550e8400-e29b-41d4-a716-446655440000', 'Bruno Santos', NULL, '(11) 92345-6789', 'bruno.santos@email.com', '{"street": "Rua B, 200", "city": "São Paulo", "state": "SP", "zip_code": "02000-000"}', '1990-07-22', NOW() - INTERVAL '10 months', NOW()),
('990e8400-e29b-41d4-a716-446655440002', '550e8400-e29b-41d4-a716-446655440000', 'Carla Oliveira', NULL, '(11) 93456-7890', 'carla.oliveira@email.com', '{"street": "Rua C, 300", "city": "São Paulo", "state": "SP", "zip_code": "03000-000"}', '1988-11-30', NOW() - INTERVAL '9 months', NOW()),
('990e8400-e29b-41d4-a716-446655440003', '550e8400-e29b-41d4-a716-446655440000', 'Daniel Costa', NULL, '(11) 94567-8901', 'daniel.costa@email.com', '{"street": "Rua D, 400", "city": "São Paulo", "state": "SP", "zip_code": "04000-000"}', '1995-05-10', NOW() - INTERVAL '8 months', NOW()),
('990e8400-e29b-41d4-a716-446655440004', '550e8400-e29b-41d4-a716-446655440000', 'Eduardo Lima', NULL, '(11) 95678-9012', 'eduardo.lima@email.com', '{"street": "Rua E, 500", "city": "São Paulo", "state": "SP", "zip_code": "05000-000"}', '1982-09-18', NOW() - INTERVAL '7 months', NOW());

-- Products (primeiros 5)
INSERT INTO products (id, tenant_id, sku, name, description, status, price, cost, created_at, updated_at) VALUES
('aa0e8400-e29b-41d4-a716-446655440000', '550e8400-e29b-41d4-a716-446655440000', 'OC001', 'Ray-Ban Aviator', 'Óculos de sol clássico', 'active', 599.90, 350.00, NOW() - INTERVAL '1 year', NOW()),
('aa0e8400-e29b-41d4-a716-446655440001', '550e8400-e29b-41d4-a716-446655440000', 'OC002', 'Oakley Grau', 'Armação leve', 'active', 899.90, 500.00, NOW() - INTERVAL '1 year', NOW()),
('aa0e8400-e29b-41d4-a716-446655440002', '550e8400-e29b-41d4-a716-446655440000', 'OC003', 'Acuvue', 'Lentes mensais', 'active', 149.90, 80.00, NOW() - INTERVAL '1 year', NOW()),
('aa0e8400-e29b-41d4-a716-446655440003', '550e8400-e29b-41d4-a716-446655440000', 'OC004', 'Gucci Sol', 'Design elegante', 'active', 1299.90, 750.00, NOW() - INTERVAL '1 year', NOW()),
('aa0e8400-e29b-41d4-a716-446655440004', '550e8400-e29b-41d4-a716-446655440000', 'OC005', 'Titan Flex', 'Armação flexível', 'active', 799.90, 450.00, NOW() - INTERVAL '1 year', NOW());

-- VERIFICAÇÃO
SELECT 'Tenants' as tabela, COUNT(*) as total FROM tenants
UNION ALL SELECT 'Branches', COUNT(*) FROM branches
UNION ALL SELECT 'Users', COUNT(*) FROM users
UNION ALL SELECT 'Seller Profiles', COUNT(*) FROM seller_profiles
UNION ALL SELECT 'Customers', COUNT(*) FROM customers
UNION ALL SELECT 'Products', COUNT(*) FROM products;
