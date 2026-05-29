-- Script de Seed para Banco de Dados - Parte 2
-- Produtos e Estoque

-- ============================================
-- PRODUCTS (Produtos)
-- ============================================
INSERT INTO products (id, tenant_id, sku, name, description, category, brand, price, cost, created_at, updated_at) VALUES
-- Tenant 1 - Produtos
('aa0e8400-e29b-41d4-a716-446655440000', '550e8400-e29b-41d4-a716-446655440000', 'OC001', 'Óculos de Sol Ray-Ban Aviator', 'Óculos de sol clássico com lentes polarizadas', 'SOL', 'Ray-Ban', 599.90, 350.00, NOW() - INTERVAL '1 year', NOW()),
('aa0e8400-e29b-41d4-a716-446655440001', '550e8400-e29b-41d4-a716-446655440000', 'OC002', 'Óculos de Grau Oakley', 'Armação leve com lentes anti-reflexo', 'GRAU', 'Oakley', 899.90, 500.00, NOW() - INTERVAL '1 year', NOW()),
('aa0e8400-e29b-41d4-a716-446655440002', '550e8400-e29b-41d4-a716-446655440000', 'OC003', 'Lentes de Contato Acuvue', 'Lentes descartáveis mensais', 'LENTES', 'Acuvue', 149.90, 80.00, NOW() - INTERVAL '1 year', NOW()),
('aa0e8400-e29b-41d4-a716-446655440003', '550e8400-e29b-41d4-a716-446655440000', 'OC004', 'Óculos de Sol Gucci', 'Design elegante com proteção UV400', 'SOL', 'Gucci', 1299.90, 750.00, NOW() - INTERVAL '1 year', NOW()),
('aa0e8400-e29b-41d4-a716-446655440004', '550e8400-e29b-41d4-a716-446655440000', 'OC005', 'Armação Titan Flex', 'Armação flexível e ultra-leve', 'ARMAÇÃO', 'Titan Flex', 799.90, 450.00, NOW() - INTERVAL '1 year', NOW()),
('aa0e8400-e29b-41d4-a716-446655440005', '550e8400-e29b-41d4-a716-446655440000', 'OC006', 'Lentes Multifocais Zeiss', 'Lentes progressivas de alta qualidade', 'LENTES', 'Zeiss', 1199.90, 700.00, NOW() - INTERVAL '1 year', NOW()),
('aa0e8400-e29b-41d4-a716-446655440006', '550e8400-e29b-41d4-a716-446655440000', 'OC007', 'Óculos Infantil Disney', 'Óculos resistentes para crianças', 'INFANTIL', 'Disney', 299.90, 180.00, NOW() - INTERVAL '1 year', NOW()),
('aa0e8400-e29b-41d4-a716-446655440007', '550e8400-e29b-41d4-a716-446655440000', 'OC008', 'Óculos de Esporte Nike', 'Ideal para corrida e esportes', 'ESPORTE', 'Nike', 699.90, 400.00, NOW() - INTERVAL '1 year', NOW()),
('aa0e8400-e29b-41d4-a716-446655440008', '550e8400-e29b-41d4-a716-446655440000', 'OC009', 'Lentes Blue Cut', 'Proteção contra luz azul de telas', 'LENTES', 'Generic', 199.90, 100.00, NOW() - INTERVAL '1 year', NOW()),
('aa0e8400-e29b-41d4-a716-446655440009', '550e8400-e29b-41d4-a716-446655440000', 'OC010', 'Óculos de Leitura', 'Lentes prontas para leitura', 'LEITURA', 'Generic', 149.90, 70.00, NOW() - INTERVAL '1 year', NOW()),
('aa0e8400-e29b-41d4-a716-446655440010', '550e8400-e29b-41d4-a716-446655440000', 'OC011', 'Óculos de Sol Prada', 'Luxo e elegância em uma armação', 'SOL', 'Prada', 1599.90, 900.00, NOW() - INTERVAL '1 year', NOW()),
('aa0e8400-e29b-41d4-a716-446655440011', '550e8400-e29b-41d4-a716-446655440000', 'OC012', 'Armação Acetato', 'Material acetato em diversas cores', 'ARMAÇÃO', 'Generic', 399.90, 220.00, NOW() - INTERVAL '1 year', NOW()),
('aa0e8400-e29b-41d4-a716-446655440012', '550e8400-e29b-41d4-a716-446655440000', 'OC013', 'Lentes Fotocromáticas', 'Lentes que escurecem ao sol', 'LENTES', 'Transitions', 899.90, 500.00, NOW() - INTERVAL '1 year', NOW()),
('aa0e8400-e29b-41d4-a716-446655440013', '550e8400-e29b-41d4-a716-446655440000', 'OC014', 'Óculos de Sol Polaroid', 'Proteção UV com estilo retrô', 'SOL', 'Polaroid', 449.90, 250.00, NOW() - INTERVAL '1 year', NOW()),
('aa0e8400-e29b-41d4-a716-446655440014', '550e8400-e29b-41d4-a716-446655440000', 'OC015', 'Kit Limpeza', 'Kit completo para limpeza de óculos', 'ACESSÓRIOS', 'Generic', 49.90, 20.00, NOW() - INTERVAL '1 year', NOW()),
-- Tenant 2 - Produtos
('aa0e8400-e29b-41d4-a716-446655440020', '550e8400-e29b-41d4-a716-446655440001', 'OC101', 'Óculos de Sol Chanel', 'Elegância francesa em armação', 'SOL', 'Chanel', 1899.90, 1000.00, NOW() - INTERVAL '6 months', NOW()),
('aa0e8400-e29b-41d4-a716-446655440021', '550e8400-e29b-41d4-a716-446655440001', 'OC102', 'Óculos de Grau Dolce & Gabbana', 'Design italiano sofisticado', 'GRAU', 'D&G', 1499.90, 800.00, NOW() - INTERVAL '6 months', NOW()),
('aa0e8400-e29b-41d4-a716-446655440022', '550e8400-e29b-41d4-a716-446655440001', 'OC103', 'Lentes de Contato Air Optix', 'Lentes respiráveis para uso diário', 'LENTES', 'Air Optix', 179.90, 90.00, NOW() - INTERVAL '6 months', NOW()),
('aa0e8400-e29b-41d4-a716-446655440023', '550e8400-e29b-41d4-a716-446655440001', 'OC104', 'Óculos de Sol Versace', 'Armação ousada e estilosa', 'SOL', 'Versace', 1399.90, 780.00, NOW() - INTERVAL '6 months', NOW()),
('aa0e8400-e29b-41d4-a716-446655440024', '550e8400-e29b-41d4-a716-446655440001', 'OC105', 'Armação Metal', 'Armação de metal resistente', 'ARMAÇÃO', 'Generic', 499.90, 280.00, NOW() - INTERVAL '6 months', NOW()),
-- Tenant 3 - Produtos
('aa0e8400-e29b-41d4-a716-446655440030', '550e8400-e29b-41d4-a716-446655440002', 'OC201', 'Óculos de Sol Tom Ford', 'Design moderno e sofisticado', 'SOL', 'Tom Ford', 1699.90, 950.00, NOW() - INTERVAL '3 months', NOW()),
('aa0e8400-e29b-41d4-a716-446655440031', '550e8400-e29b-41d4-a716-446655440002', 'OC202', 'Óculos de Grau Emporio Armani', 'Estilo italiano casual', 'GRAU', 'Emporio Armani', 999.90, 550.00, NOW() - INTERVAL '3 months', NOW()),
('aa0e8400-e29b-41d4-a716-446655440032', '550e8400-e29b-41d4-a716-446655440002', 'OC203', 'Lentes de Contato FreshLook', 'Lentes coloridas naturais', 'LENTES', 'FreshLook', 159.90, 85.00, NOW() - INTERVAL '3 months', NOW()),
('aa0e8400-e29b-41d4-a716-446655440033', '550e8400-e29b-41d4-a716-446655440002', 'OC204', 'Óculos de Sol Fendi', 'Luxo italiano com detalhes exclusivos', 'SOL', 'Fendi', 1799.90, 1000.00, NOW() - INTERVAL '3 months', NOW()),
('aa0e8400-e29b-41d4-a716-446655440034', '550e8400-e29b-41d4-a716-446655440002', 'OC205', 'Armação Plástico', 'Armação de plástico resistente', 'ARMAÇÃO', 'Generic', 349.90, 190.00, NOW() - INTERVAL '3 months', NOW());

-- ============================================
-- INVENTORY (Estoque)
-- ============================================
INSERT INTO inventory (id, tenant_id, branch_id, product_id, quantity, min_quantity, max_quantity, created_at, updated_at) VALUES
-- Tenant 1 - Branch 1 (SP)
('bb0e8400-e29b-41d4-a716-446655440000', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440000', 45, 10, 100, NOW() - INTERVAL '1 year', NOW()),
('bb0e8400-e29b-41d4-a716-446655440001', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440001', 30, 5, 80, NOW() - INTERVAL '1 year', NOW()),
('bb0e8400-e29b-41d4-a716-446655440002', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440002', 150, 30, 300, NOW() - INTERVAL '1 year', NOW()),
('bb0e8400-e29b-41d4-a716-446655440003', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440003', 15, 3, 30, NOW() - INTERVAL '1 year', NOW()),
('bb0e8400-e29b-41d4-a716-446655440004', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440004', 25, 5, 50, NOW() - INTERVAL '1 year', NOW()),
('bb0e8400-e29b-41d4-a716-446655440005', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440005', 20, 5, 40, NOW() - INTERVAL '1 year', NOW()),
('bb0e8400-e29b-41d4-a716-446655440006', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440006', 35, 10, 70, NOW() - INTERVAL '1 year', NOW()),
('bb0e8400-e29b-41d4-a716-446655440007', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440007', 40, 10, 80, NOW() - INTERVAL '1 year', NOW()),
('bb0e8400-e29b-41d4-a716-446655440008', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440008', 50, 15, 100, NOW() - INTERVAL '1 year', NOW()),
('bb0e8400-e29b-41d4-a716-446655440009', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440009', 100, 25, 200, NOW() - INTERVAL '1 year', NOW()),
('bb0e8400-e29b-41d4-a716-446655440010', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440010', 10, 2, 20, NOW() - INTERVAL '1 year', NOW()),
('bb0e8400-e29b-41d4-a716-446655440011', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440011', 60, 15, 120, NOW() - INTERVAL '1 year', NOW()),
('bb0e8400-e29b-41d4-a716-446655440012', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440012', 25, 5, 50, NOW() - INTERVAL '1 year', NOW()),
('bb0e8400-e29b-41d4-a716-446655440013', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440013', 55, 10, 110, NOW() - INTERVAL '1 year', NOW()),
('bb0e8400-e29b-41d4-a716-446655440014', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440014', 200, 50, 400, NOW() - INTERVAL '1 year', NOW()),
-- Tenant 1 - Branch 2 (Campinas)
('bb0e8400-e29b-41d4-a716-446655440015', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440001', 'aa0e8400-e29b-41d4-a716-446655440000', 30, 8, 60, NOW() - INTERVAL '8 months', NOW()),
('bb0e8400-e29b-41d4-a716-446655440016', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440001', 'aa0e8400-e29b-41d4-a716-446655440001', 20, 4, 50, NOW() - INTERVAL '8 months', NOW()),
('bb0e8400-e29b-41d4-a716-446655440017', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440001', 'aa0e8400-e29b-41d4-a716-446655440002', 100, 25, 200, NOW() - INTERVAL '8 months', NOW()),
('bb0e8400-e29b-41d4-a716-446655440018', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440001', 'aa0e8400-e29b-41d4-a716-446655440003', 10, 2, 20, NOW() - INTERVAL '8 months', NOW()),
('bb0e8400-e29b-41d4-a716-446655440019', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440001', 'aa0e8400-e29b-41d4-a716-446655440004', 15, 3, 30, NOW() - INTERVAL '8 months', NOW()),
-- Tenant 2 - Branch 3 (RJ)
('bb0e8400-e29b-41d4-a716-446655440020', '550e8400-e29b-41d4-a716-446655440001', '660e8400-e29b-41d4-a716-446655440002', 'aa0e8400-e29b-41d4-a716-446655440020', 12, 3, 25, NOW() - INTERVAL '6 months', NOW()),
('bb0e8400-e29b-41d4-a716-446655440021', '550e8400-e29b-41d4-a716-446655440001', '660e8400-e29b-41d4-a716-446655440002', 'aa0e8400-e29b-41d4-a716-446655440021', 18, 4, 35, NOW() - INTERVAL '6 months', NOW()),
('bb0e8400-e29b-41d4-a716-446655440022', '550e8400-e29b-41d4-a716-446655440001', '660e8400-e29b-41d4-a716-446655440002', 'aa0e8400-e29b-41d4-a716-446655440022', 80, 20, 160, NOW() - INTERVAL '6 months', NOW()),
('bb0e8400-e29b-41d4-a716-446655440023', '550e8400-e29b-41d4-a716-446655440001', '660e8400-e29b-41d4-a716-446655440002', 'aa0e8400-e29b-41d4-a716-446655440023', 8, 2, 15, NOW() - INTERVAL '6 months', NOW()),
('bb0e8400-e29b-41d4-a716-446655440024', '550e8400-e29b-41d4-a716-446655440001', '660e8400-e29b-41d4-a716-446655440002', 'aa0e8400-e29b-41d4-a716-446655440024', 22, 5, 45, NOW() - INTERVAL '6 months', NOW()),
-- Tenant 3 - Branch 4 (BH)
('bb0e8400-e29b-41d4-a716-446655440025', '550e8400-e29b-41d4-a716-446655440002', '660e8400-e29b-41d4-a716-446655440003', 'aa0e8400-e29b-41d4-a716-446655440030', 10, 2, 20, NOW() - INTERVAL '3 months', NOW()),
('bb0e8400-e29b-41d4-a716-446655440026', '550e8400-e29b-41d4-a716-446655440002', '660e8400-e29b-41d4-a716-446655440003', 'aa0e8400-e29b-41d4-a716-446655440031', 15, 3, 30, NOW() - INTERVAL '3 months', NOW()),
('bb0e8400-e29b-41d4-a716-446655440027', '550e8400-e29b-41d4-a716-446655440002', '660e8400-e29b-41d4-a716-446655440003', 'aa0e8400-e29b-41d4-a716-446655440032', 60, 15, 120, NOW() - INTERVAL '3 months', NOW()),
('bb0e8400-e29b-41d4-a716-446655440028', '550e8400-e29b-41d4-a716-446655440002', '660e8400-e29b-41d4-a716-446655440003', 'aa0e8400-e29b-41d4-a716-446655440033', 6, 1, 12, NOW() - INTERVAL '3 months', NOW()),
('bb0e8400-e29b-41d4-a716-446655440029', '550e8400-e29b-41d4-a716-446655440002', '660e8400-e29b-41d4-a716-446655440003', 'aa0e8400-e29b-41d4-a716-446655440034', 18, 4, 35, NOW() - INTERVAL '3 months', NOW());
