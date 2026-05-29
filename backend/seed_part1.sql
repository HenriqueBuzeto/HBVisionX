-- Script de Seed para Banco de Dados - Parte 1
-- Tenants, Branches, Users, Seller Profiles, Customers

-- Limpar dados existentes (cuidado em produção!)
-- TRUNCATE TABLE crm_campaign_targets CASCADE;
-- TRUNCATE TABLE crm_campaigns CASCADE;
-- TRUNCATE TABLE inventory_movements CASCADE;
-- TRUNCATE TABLE accounts_receivable CASCADE;
-- TRUNCATE TABLE sale_payments CASCADE;
-- TRUNCATE TABLE sale_items CASCADE;
-- TRUNCATE TABLE sales CASCADE;
-- TRUNCATE TABLE inventory CASCADE;
-- TRUNCATE TABLE products CASCADE;
-- TRUNCATE TABLE customers CASCADE;
-- TRUNCATE TABLE users CASCADE;
-- TRUNCATE TABLE branches CASCADE;
-- TRUNCATE TABLE tenants CASCADE;

-- ============================================
-- TENANTS
-- ============================================
INSERT INTO tenants (id, name, document, email, phone, created_at, updated_at) VALUES
('550e8400-e29b-41d4-a716-446655440000', 'Ótica Demo', '12.345.678/0001-90', 'contato@oticademo.com.br', '(11) 3456-7890', NOW() - INTERVAL '1 year', NOW()),
('550e8400-e29b-41d4-a716-446655440001', 'Ótica Centro', '98.765.432/0001-10', 'contato@oticacentro.com.br', '(11) 2345-6789', NOW() - INTERVAL '6 months', NOW()),
('550e8400-e29b-41d4-a716-446655440002', 'Ótica Shopping', '45.678.901/0001-23', 'contato@oticashopping.com.br', '(11) 4567-8901', NOW() - INTERVAL '3 months', NOW());

-- ============================================
-- BRANCHES (Filiais)
-- ============================================
INSERT INTO branches (id, tenant_id, name, address, city, state, zip_code, phone, email, created_at, updated_at) VALUES
('660e8400-e29b-41d4-a716-446655440000', '550e8400-e29b-41d4-a716-446655440000', 'Matriz - São Paulo', 'Rua Augusta, 1000', 'São Paulo', 'SP', '01310-100', '(11) 3456-7890', 'sp@oticademo.com.br', NOW() - INTERVAL '1 year', NOW()),
('660e8400-e29b-41d4-a716-446655440001', '550e8400-e29b-41d4-a716-446655440000', 'Filial - Campinas', 'Av. Brasil, 500', 'Campinas', 'SP', '13010-010', '(19) 3456-7890', 'campinas@oticademo.com.br', NOW() - INTERVAL '8 months', NOW()),
('660e8400-e29b-41d4-a716-446655440002', '550e8400-e29b-41d4-a716-446655440001', 'Matriz - Rio de Janeiro', 'Rua Copacabana, 200', 'Rio de Janeiro', 'RJ', '22040-002', '(21) 2345-6789', 'rj@oticacentro.com.br', NOW() - INTERVAL '6 months', NOW()),
('660e8400-e29b-41d4-a716-446655440003', '550e8400-e29b-41d4-a716-446655440002', 'Matriz - Belo Horizonte', 'Av. Afonso Pena, 300', 'Belo Horizonte', 'MG', '30130-005', '(31) 4567-8901', 'bh@oticashopping.com.br', NOW() - INTERVAL '3 months', NOW());

-- ============================================
-- USERS (Usuários)
-- ============================================
INSERT INTO users (id, tenant_id, branch_id, name, email, phone, role, internal_code, created_at, updated_at) VALUES
('770e8400-e29b-41d4-a716-446655440000', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'Admin Principal', 'admin@oticademo.com.br', '(11) 99999-0001', 'admin', '001', NOW() - INTERVAL '1 year', NOW()),
('770e8400-e29b-41d4-a716-446655440001', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'Vendedor João', 'joao@oticademo.com.br', '(11) 99999-0002', 'seller', '002', NOW() - INTERVAL '10 months', NOW()),
('770e8400-e29b-41d4-a716-446655440002', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440001', 'Vendedor Maria', 'maria@oticademo.com.br', '(19) 99999-0003', 'seller', '003', NOW() - INTERVAL '8 months', NOW()),
('770e8400-e29b-41d4-a716-446655440003', '550e8400-e29b-41d4-a716-446655440001', '660e8400-e29b-41d4-a716-446655440002', 'Admin Rio', 'admin@oticacentro.com.br', '(21) 99999-0004', 'admin', '004', NOW() - INTERVAL '6 months', NOW()),
('770e8400-e29b-41d4-a716-446655440004', '550e8400-e29b-41d4-a716-446655440002', '660e8400-e29b-41d4-a716-446655440003', 'Admin BH', 'admin@oticashopping.com.br', '(31) 99999-0005', 'admin', '005', NOW() - INTERVAL '3 months', NOW());

-- ============================================
-- SELLER PROFILES (Perfis de Vendedor)
-- ============================================
INSERT INTO seller_profiles (id, tenant_id, user_id, commission_rate, target_sales, target_items, created_at, updated_at) VALUES
('880e8400-e29b-41d4-a716-446655440000', '550e8400-e29b-41d4-a716-446655440000', '770e8400-e29b-41d4-a716-446655440001', 5.0, 50000.00, 100, NOW() - INTERVAL '10 months', NOW()),
('880e8400-e29b-41d4-a716-446655440001', '550e8400-e29b-41d4-a716-446655440000', '770e8400-e29b-41d4-a716-446655440002', 4.5, 40000.00, 80, NOW() - INTERVAL '8 months', NOW()),
('880e8400-e29b-41d4-a716-446655440002', '550e8400-e29b-41d4-a716-446655440001', '770e8400-e29b-41d4-a716-446655440003', 6.0, 60000.00, 120, NOW() - INTERVAL '6 months', NOW()),
('880e8400-e29b-41d4-a716-446655440003', '550e8400-e29b-41d4-a716-446655440002', '770e8400-e29b-41d4-a716-446655440004', 5.5, 55000.00, 110, NOW() - INTERVAL '3 months', NOW());

-- ============================================
-- CUSTOMERS (Clientes) - Primeiros 20 do Tenant 1
-- ============================================
INSERT INTO customers (id, tenant_id, name, cpf, phone, email, address, city, state, zip_code, birth_date, risk_score, lifetime_value, created_at, updated_at) VALUES
('990e8400-e29b-41d4-a716-446655440000', '550e8400-e29b-41d4-a716-446655440000', 'Ana Silva', '12345678901', '(11) 91234-5678', 'ana.silva@email.com', 'Rua A, 100', 'São Paulo', 'SP', '01000-000', '1985-03-15', 75, 15000.00, NOW() - INTERVAL '11 months', NOW()),
('990e8400-e29b-41d4-a716-446655440001', '550e8400-e29b-41d4-a716-446655440000', 'Bruno Santos', '23456789012', '(11) 92345-6789', 'bruno.santos@email.com', 'Rua B, 200', 'São Paulo', 'SP', '02000-000', '1990-07-22', 85, 25000.00, NOW() - INTERVAL '10 months', NOW()),
('990e8400-e29b-41d4-a716-446655440002', '550e8400-e29b-41d4-a716-446655440000', 'Carla Oliveira', '34567890123', '(11) 93456-7890', 'carla.oliveira@email.com', 'Rua C, 300', 'São Paulo', 'SP', '03000-000', '1988-11-30', 60, 8000.00, NOW() - INTERVAL '9 months', NOW()),
('990e8400-e29b-41d4-a716-446655440003', '550e8400-e29b-41d4-a716-446655440000', 'Daniel Costa', '45678901234', '(11) 94567-8901', 'daniel.costa@email.com', 'Rua D, 400', 'São Paulo', 'SP', '04000-000', '1995-05-10', 45, 5000.00, NOW() - INTERVAL '8 months', NOW()),
('990e8400-e29b-41d4-a716-446655440004', '550e8400-e29b-41d4-a716-446655440000', 'Eduardo Lima', '56789012345', '(11) 95678-9012', 'eduardo.lima@email.com', 'Rua E, 500', 'São Paulo', 'SP', '05000-000', '1982-09-18', 90, 35000.00, NOW() - INTERVAL '7 months', NOW()),
('990e8400-e29b-41d4-a716-446655440005', '550e8400-e29b-41d4-a716-446655440000', 'Fernanda Pereira', '67890123456', '(11) 96789-0123', 'fernanda.pereira@email.com', 'Rua F, 600', 'São Paulo', 'SP', '06000-000', '1993-02-25', 30, 3000.00, NOW() - INTERVAL '6 months', NOW()),
('990e8400-e29b-41d4-a716-446655440006', '550e8400-e29b-41d4-a716-446655440000', 'Gabriel Almeida', '78901234567', '(11) 97890-1234', 'gabriel.almeida@email.com', 'Rua G, 700', 'São Paulo', 'SP', '07000-000', '1987-08-12', 55, 12000.00, NOW() - INTERVAL '5 months', NOW()),
('990e8400-e29b-41d4-a716-446655440007', '550e8400-e29b-41d4-a716-446655440000', 'Helena Rocha', '89012345678', '(11) 98901-2345', 'helena.rocha@email.com', 'Rua H, 800', 'São Paulo', 'SP', '08000-000', '1991-04-08', 70, 18000.00, NOW() - INTERVAL '4 months', NOW()),
('990e8400-e29b-41d4-a716-446655440008', '550e8400-e29b-41d4-a716-446655440000', 'Igor Martins', '90123456789', '(11) 99012-3456', 'igor.martins@email.com', 'Rua I, 900', 'São Paulo', 'SP', '09000-000', '1989-12-20', 40, 7000.00, NOW() - INTERVAL '3 months', NOW()),
('990e8400-e29b-41d4-a716-446655440009', '550e8400-e29b-41d4-a716-446655440000', 'Julia Nunes', '01234567890', '(11) 99123-4567', 'julia.nunes@email.com', 'Rua J, 1000', 'São Paulo', 'SP', '10000-000', '1994-06-05', 25, 2000.00, NOW() - INTERVAL '2 months', NOW()),
('990e8400-e29b-41d4-a716-446655440010', '550e8400-e29b-41d4-a716-446655440000', 'Kevin Souza', '12345678911', '(11) 99234-5678', 'kevin.souza@email.com', 'Rua K, 1100', 'São Paulo', 'SP', '11000-000', '1986-01-28', 80, 22000.00, NOW() - INTERVAL '1 month', NOW()),
('990e8400-e29b-41d4-a716-446655440011', '550e8400-e29b-41d4-a716-446655440000', 'Larissa Ferreira', '23456789013', '(11) 99345-6789', 'larissa.ferreira@email.com', 'Rua L, 1200', 'São Paulo', 'SP', '12000-000', '1992-10-14', 50, 10000.00, NOW() - INTERVAL '2 months', NOW()),
('990e8400-e29b-41d4-a716-446655440012', '550e8400-e29b-41d4-a716-446655440000', 'Marcos Gomes', '34567890124', '(11) 99456-7890', 'marcos.gomes@email.com', 'Rua M, 1300', 'São Paulo', 'SP', '13000-000', '1984-07-03', 65, 14000.00, NOW() - INTERVAL '3 months', NOW()),
('990e8400-e29b-41d4-a716-446655440013', '550e8400-e29b-41d4-a716-446655440000', 'Natalia Barbosa', '45678901235', '(11) 99567-8901', 'natalia.barbosa@email.com', 'Rua N, 1400', 'São Paulo', 'SP', '14000-000', '1996-03-22', 35, 4000.00, NOW() - INTERVAL '4 months', NOW()),
('990e8400-e29b-41d4-a716-446655440014', '550e8400-e29b-41d4-a716-446655440000', 'Otavio Carvalho', '56789012346', '(11) 99678-9012', 'otavio.carvalho@email.com', 'Rua O, 1500', 'São Paulo', 'SP', '15000-000', '1983-11-11', 95, 40000.00, NOW() - INTERVAL '5 months', NOW()),
('990e8400-e29b-41d4-a716-446655440015', '550e8400-e29b-41d4-a716-446655440000', 'Patricia Rodrigues', '67890123457', '(11) 99789-0123', 'patricia.rodrigues@email.com', 'Rua P, 1600', 'São Paulo', 'SP', '16000-000', '1990-05-17', 45, 6000.00, NOW() - INTERVAL '6 months', NOW()),
('990e8400-e29b-41d4-a716-446655440016', '550e8400-e29b-41d4-a716-446655440000', 'Quiteria Araujo', '78901234568', '(11) 99890-1234', 'quiteria.araujo@email.com', 'Rua Q, 1700', 'São Paulo', 'SP', '17000-000', '1988-09-09', 55, 11000.00, NOW() - INTERVAL '7 months', NOW()),
('990e8400-e29b-41d4-a716-446655440017', '550e8400-e29b-41d4-a716-446655440000', 'Ricardo Pinto', '89012345679', '(11) 99901-2345', 'ricardo.pinto@email.com', 'Rua R, 1800', 'São Paulo', 'SP', '18000-000', '1995-02-14', 70, 19000.00, NOW() - INTERVAL '8 months', NOW()),
('990e8400-e29b-41d4-a716-446655440018', '550e8400-e29b-41d4-a716-446655440000', 'Sabrina Mendes', '90123456780', '(11) 99102-3456', 'sabrina.mendes@email.com', 'Rua S, 1900', 'São Paulo', 'SP', '19000-000', '1992-08-27', 40, 8000.00, NOW() - INTERVAL '9 months', NOW()),
('990e8400-e29b-41d4-a716-446655440019', '550e8400-e29b-41d4-a716-446655440000', 'Thiago Moreira', '01234567891', '(11) 99203-4567', 'thiago.moreira@email.com', 'Rua T, 2000', 'São Paulo', 'SP', '20000-000', '1987-04-02', 85, 28000.00, NOW() - INTERVAL '10 months', NOW());
