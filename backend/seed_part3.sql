-- Script de Seed para Banco de Dados - Parte 3
-- Vendas, Pagamentos, Contas a Receber e Movimentos de Estoque

-- ============================================
-- SALES (Vendas)
-- ============================================
INSERT INTO sales (id, tenant_id, branch_id, customer_id, seller_id, sale_date, total_amount, discount_amount, final_amount, status, payment_method, created_at, updated_at) VALUES
-- Mix de pagamentos: cash, credit_card, debit_card, pix, installment
('cc0e8400-e29b-41d4-a716-446655440000', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', '990e8400-e29b-41d4-a716-446655440000', '770e8400-e29b-41d4-a716-446655440001', NOW() - INTERVAL '10 months', 599.90, 0, 599.90, 'completed', 'cash', NOW() - INTERVAL '10 months', NOW()),
('cc0e8400-e29b-41d4-a716-446655440001', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', '990e8400-e29b-41d4-a716-446655440001', '770e8400-e29b-41d4-a716-446655440001', NOW() - INTERVAL '9 months', 899.90, 45.00, 854.90, 'completed', 'credit_card', NOW() - INTERVAL '9 months', NOW()),
('cc0e8400-e29b-41d4-a716-446655440002', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', '990e8400-e29b-41d4-a716-446655440002', '770e8400-e29b-41d4-a716-446655440001', NOW() - INTERVAL '8 months', 1299.90, 65.00, 1234.90, 'completed', 'debit_card', NOW() - INTERVAL '8 months', NOW()),
('cc0e8400-e29b-41d4-a716-446655440003', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', '990e8400-e29b-41d4-a716-446655440003', '770e8400-e29b-41d4-a716-446655440001', NOW() - INTERVAL '7 months', 149.90, 0, 149.90, 'completed', 'pix', NOW() - INTERVAL '7 months', NOW()),
('cc0e8400-e29b-41d4-a716-446655440004', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', '990e8400-e29b-41d4-a716-446655440004', '770e8400-e29b-41d4-a716-446655440001', NOW() - INTERVAL '6 months', 1599.90, 80.00, 1519.90, 'completed', 'installment', NOW() - INTERVAL '6 months', NOW()),
('cc0e8400-e29b-41d4-a716-446655440005', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440001', '990e8400-e29b-41d4-a716-446655440000', '770e8400-e29b-41d4-a716-446655440002', NOW() - INTERVAL '5 months', 799.90, 40.00, 759.90, 'completed', 'cash', NOW() - INTERVAL '5 months', NOW()),
('cc0e8400-e29b-41d4-a716-446655440006', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440001', '990e8400-e29b-41d4-a716-446655440001', '770e8400-e29b-41d4-a716-446655440002', NOW() - INTERVAL '4 months', 1199.90, 60.00, 1139.90, 'completed', 'credit_card', NOW() - INTERVAL '4 months', NOW()),
('cc0e8400-e29b-41d4-a716-446655440007', '550e8400-e29b-41d4-a716-446655440001', '660e8400-e29b-41d4-a716-446655440002', '990e8400-e29b-41d4-a716-446655440050', '770e8400-e29b-41d4-a716-446655440003', NOW() - INTERVAL '3 months', 1899.90, 95.00, 1804.90, 'completed', 'installment', NOW() - INTERVAL '3 months', NOW()),
('cc0e8400-e29b-41d4-a716-446655440008', '550e8400-e29b-41d4-a716-446655440002', '660e8400-e29b-41d4-a716-446655440003', '990e8400-e29b-41d4-a716-446655440080', '770e8400-e29b-41d4-a716-446655440004', NOW() - INTERVAL '2 months', 1699.90, 85.00, 1614.90, 'completed', 'installment', NOW() - INTERVAL '2 months', NOW()),
('cc0e8400-e29b-41d4-a716-446655440009', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', '990e8400-e29b-41d4-a716-446655440005', '770e8400-e29b-41d4-a716-446655440001', NOW() - INTERVAL '1 month', 299.90, 15.00, 284.90, 'completed', 'pix', NOW() - INTERVAL '1 month', NOW());

-- ============================================
-- SALE ITEMS
-- ============================================
INSERT INTO sale_items (id, sale_id, product_id, quantity, unit_price, discount_amount, total_price, created_at, updated_at) VALUES
('dd0e8400-e29b-41d4-a716-446655440000', 'cc0e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440000', 1, 599.90, 0, 599.90, NOW() - INTERVAL '10 months', NOW()),
('dd0e8400-e29b-41d4-a716-446655440001', 'cc0e8400-e29b-41d4-a716-446655440001', 'aa0e8400-e29b-41d4-a716-446655440001', 1, 899.90, 45.00, 854.90, NOW() - INTERVAL '9 months', NOW()),
('dd0e8400-e29b-41d4-a716-446655440002', 'cc0e8400-e29b-41d4-a716-446655440002', 'aa0e8400-e29b-41d4-a716-446655440003', 1, 1299.90, 65.00, 1234.90, NOW() - INTERVAL '8 months', NOW()),
('dd0e8400-e29b-41d4-a716-446655440003', 'cc0e8400-e29b-41d4-a716-446655440003', 'aa0e8400-e29b-41d4-a716-446655440002', 1, 149.90, 0, 149.90, NOW() - INTERVAL '7 months', NOW()),
('dd0e8400-e29b-41d4-a716-446655440004', 'cc0e8400-e29b-41d4-a716-446655440004', 'aa0e8400-e29b-41d4-a716-446655440010', 1, 1599.90, 80.00, 1519.90, NOW() - INTERVAL '6 months', NOW()),
('dd0e8400-e29b-41d4-a716-446655440005', 'cc0e8400-e29b-41d4-a716-446655440005', 'aa0e8400-e29b-41d4-a716-446655440004', 1, 799.90, 40.00, 759.90, NOW() - INTERVAL '5 months', NOW()),
('dd0e8400-e29b-41d4-a716-446655440006', 'cc0e8400-e29b-41d4-a716-446655440006', 'aa0e8400-e29b-41d4-a716-446655440005', 1, 1199.90, 60.00, 1139.90, NOW() - INTERVAL '4 months', NOW()),
('dd0e8400-e29b-41d4-a716-446655440007', 'cc0e8400-e29b-41d4-a716-446655440007', 'aa0e8400-e29b-41d4-a716-446655440020', 1, 1899.90, 95.00, 1804.90, NOW() - INTERVAL '3 months', NOW()),
('dd0e8400-e29b-41d4-a716-446655440008', 'cc0e8400-e29b-41d4-a716-446655440008', 'aa0e8400-e29b-41d4-a716-446655440030', 1, 1699.90, 85.00, 1614.90, NOW() - INTERVAL '2 months', NOW()),
('dd0e8400-e29b-41d4-a716-446655440009', 'cc0e8400-e29b-41d4-a716-446655440009', 'aa0e8400-e29b-41d4-a716-446655440006', 1, 299.90, 15.00, 284.90, NOW() - INTERVAL '1 month', NOW());

-- ============================================
-- SALE PAYMENTS
-- ============================================
INSERT INTO sale_payments (id, sale_id, payment_method, amount, payment_date, status, created_at, updated_at) VALUES
('ee0e8400-e29b-41d4-a716-446655440000', 'cc0e8400-e29b-41d4-a716-446655440000', 'cash', 599.90, NOW() - INTERVAL '10 months', 'paid', NOW() - INTERVAL '10 months', NOW()),
('ee0e8400-e29b-41d4-a716-446655440001', 'cc0e8400-e29b-41d4-a716-446655440001', 'credit_card', 854.90, NOW() - INTERVAL '9 months', 'paid', NOW() - INTERVAL '9 months', NOW()),
('ee0e8400-e29b-41d4-a716-446655440002', 'cc0e8400-e29b-41d4-a716-446655440002', 'debit_card', 1234.90, NOW() - INTERVAL '8 months', 'paid', NOW() - INTERVAL '8 months', NOW()),
('ee0e8400-e29b-41d4-a716-446655440003', 'cc0e8400-e29b-41d4-a716-446655440003', 'pix', 149.90, NOW() - INTERVAL '7 months', 'paid', NOW() - INTERVAL '7 months', NOW()),
('ee0e8400-e29b-41d4-a716-446655440004', 'cc0e8400-e29b-41d4-a716-446655440004', 'installment', 1519.90, NOW() - INTERVAL '6 months', 'pending', NOW() - INTERVAL '6 months', NOW()),
('ee0e8400-e29b-41d4-a716-446655440005', 'cc0e8400-e29b-41d4-a716-446655440005', 'cash', 759.90, NOW() - INTERVAL '5 months', 'paid', NOW() - INTERVAL '5 months', NOW()),
('ee0e8400-e29b-41d4-a716-446655440006', 'cc0e8400-e29b-41d4-a716-446655440006', 'credit_card', 1139.90, NOW() - INTERVAL '4 months', 'paid', NOW() - INTERVAL '4 months', NOW()),
('ee0e8400-e29b-41d4-a716-446655440007', 'cc0e8400-e29b-41d4-a716-446655440007', 'installment', 1804.90, NOW() - INTERVAL '3 months', 'pending', NOW() - INTERVAL '3 months', NOW()),
('ee0e8400-e29b-41d4-a716-446655440008', 'cc0e8400-e29b-41d4-a716-446655440008', 'installment', 1614.90, NOW() - INTERVAL '2 months', 'pending', NOW() - INTERVAL '2 months', NOW()),
('ee0e8400-e29b-41d4-a716-446655440009', 'cc0e8400-e29b-41d4-a716-446655440009', 'pix', 284.90, NOW() - INTERVAL '1 month', 'paid', NOW() - INTERVAL '1 month', NOW());

-- ============================================
-- ACCOUNTS RECEIVABLE (Contas a Receber) - Para vendas no crediário
-- ============================================
INSERT INTO accounts_receivable (id, tenant_id, customer_id, sale_id, amount, installment_number, total_installments, due_date, status, created_at, updated_at) VALUES
-- Venda 5 - Prada (3x) - 2 pagas, 1 pendente
('ff0e8400-e29b-41d4-a716-446655440000', '550e8400-e29b-41d4-a716-446655440000', '990e8400-e29b-41d4-a716-446655440004', 'cc0e8400-e29b-41d4-a716-446655440004', 506.63, 1, 3, NOW() - INTERVAL '5 months', 'paid', NOW() - INTERVAL '6 months', NOW()),
('ff0e8400-e29b-41d4-a716-446655440001', '550e8400-e29b-41d4-a716-446655440000', '990e8400-e29b-41d4-a716-446655440004', 'cc0e8400-e29b-41d4-a716-446655440004', 506.63, 2, 3, NOW() - INTERVAL '4 months', 'paid', NOW() - INTERVAL '6 months', NOW()),
('ff0e8400-e29b-41d4-a716-446655440002', '550e8400-e29b-41d4-a716-446655440000', '990e8400-e29b-41d4-a716-446655440004', 'cc0e8400-e29b-41d4-a716-446655440004', 506.64, 3, 3, NOW() - INTERVAL '3 months', 'overdue', NOW() - INTERVAL '6 months', NOW()),
-- Venda 8 - Chanel Rio (6x) - 1 paga, 5 pendentes
('ff0e8400-e29b-41d4-a716-446655440003', '550e8400-e29b-41d4-a716-446655440001', '990e8400-e29b-41d4-a716-446655440050', 'cc0e8400-e29b-41d4-a716-446655440007', 300.82, 1, 6, NOW() - INTERVAL '2 months', 'paid', NOW() - INTERVAL '3 months', NOW()),
('ff0e8400-e29b-41d4-a716-446655440004', '550e8400-e29b-41d4-a716-446655440001', '990e8400-e29b-41d4-a716-446655440050', 'cc0e8400-e29b-41d4-a716-446655440007', 300.82, 2, 6, NOW() - INTERVAL '1 month', 'overdue', NOW() - INTERVAL '3 months', NOW()),
('ff0e8400-e29b-41d4-a716-446655440005', '550e8400-e29b-41d4-a716-446655440001', '990e8400-e29b-41d4-a716-446655440050', 'cc0e8400-e29b-41d4-a716-446655440007', 300.82, 3, 6, NOW(), 'pending', NOW() - INTERVAL '3 months', NOW()),
('ff0e8400-e29b-41d4-a716-446655440006', '550e8400-e29b-41d4-a716-446655440001', '990e8400-e29b-41d4-a716-446655440050', 'cc0e8400-e29b-41d4-a716-446655440007', 300.81, 4, 6, NOW() + INTERVAL '1 month', 'pending', NOW() - INTERVAL '3 months', NOW()),
('ff0e8400-e29b-41d4-a716-446655440007', '550e8400-e29b-41d4-a716-446655440001', '990e8400-e29b-41d4-a716-446655440050', 'cc0e8400-e29b-41d4-a716-446655440007', 300.81, 5, 6, NOW() + INTERVAL '2 months', 'pending', NOW() - INTERVAL '3 months', NOW()),
('ff0e8400-e29b-41d4-a716-446655440008', '550e8400-e29b-41d4-a716-446655440001', '990e8400-e29b-41d4-a716-446655440050', 'cc0e8400-e29b-41d4-a716-446655440007', 300.82, 6, 6, NOW() + INTERVAL '3 months', 'pending', NOW() - INTERVAL '3 months', NOW()),
-- Venda 9 - Tom Ford BH (3x) - 1 paga, 2 pendentes
('ff0e8400-e29b-41d4-a716-446655440009', '550e8400-e29b-41d4-a716-446655440002', '990e8400-e29b-41d4-a716-446655440080', 'cc0e8400-e29b-41d4-a716-446655440008', 538.30, 1, 3, NOW() - INTERVAL '1 month', 'paid', NOW() - INTERVAL '2 months', NOW()),
('ff0e8400-e29b-41d4-a716-446655440010', '550e8400-e29b-41d4-a716-446655440002', '990e8400-e29b-41d4-a716-446655440080', 'cc0e8400-e29b-41d4-a716-446655440008', 538.30, 2, 3, NOW(), 'overdue', NOW() - INTERVAL '2 months', NOW()),
('ff0e8400-e29b-41d4-a716-446655440011', '550e8400-e29b-41d4-a716-446655440002', '990e8400-e29b-41d4-a716-446655440080', 'cc0e8400-e29b-41d4-a716-446655440008', 538.30, 3, 3, NOW() + INTERVAL '1 month', 'pending', NOW() - INTERVAL '2 months', NOW());

-- ============================================
-- INVENTORY MOVEMENTS (Movimentos de Estoque)
-- ============================================
INSERT INTO inventory_movements (id, tenant_id, branch_id, product_id, movement_type, quantity, reference_id, reference_type, created_at, updated_at) VALUES
-- Saídas de estoque (sales)
('gg0e8400-e29b-41d4-a716-446655440000', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440000', 'out', 1, 'cc0e8400-e29b-41d4-a716-446655440000', 'sale', NOW() - INTERVAL '10 months', NOW()),
('gg0e8400-e29b-41d4-a716-446655440001', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440001', 'out', 1, 'cc0e8400-e29b-41d4-a716-446655440001', 'sale', NOW() - INTERVAL '9 months', NOW()),
('gg0e8400-e29b-41d4-a716-446655440002', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440003', 'out', 1, 'cc0e8400-e29b-41d4-a716-446655440002', 'sale', NOW() - INTERVAL '8 months', NOW()),
('gg0e8400-e29b-41d4-a716-446655440003', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440002', 'out', 1, 'cc0e8400-e29b-41d4-a716-446655440003', 'sale', NOW() - INTERVAL '7 months', NOW()),
('gg0e8400-e29b-41d4-a716-446655440004', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440010', 'out', 1, 'cc0e8400-e29b-41d4-a716-446655440004', 'sale', NOW() - INTERVAL '6 months', NOW()),
('gg0e8400-e29b-41d4-a716-446655440005', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440001', 'aa0e8400-e29b-41d4-a716-446655440000', 'out', 1, 'cc0e8400-e29b-41d4-a716-446655440005', 'sale', NOW() - INTERVAL '5 months', NOW()),
('gg0e8400-e29b-41d4-a716-446655440006', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440001', 'aa0e8400-e29b-41d4-a716-446655440001', 'out', 1, 'cc0e8400-e29b-41d4-a716-446655440006', 'sale', NOW() - INTERVAL '4 months', NOW()),
('gg0e8400-e29b-41d4-a716-446655440007', '550e8400-e29b-41d4-a716-446655440001', '660e8400-e29b-41d4-a716-446655440002', 'aa0e8400-e29b-41d4-a716-446655440020', 'out', 1, 'cc0e8400-e29b-41d4-a716-446655440007', 'sale', NOW() - INTERVAL '3 months', NOW()),
('gg0e8400-e29b-41d4-a716-446655440008', '550e8400-e29b-41d4-a716-446655440002', '660e8400-e29b-41d4-a716-446655440003', 'aa0e8400-e29b-41d4-a716-446655440030', 'out', 1, 'cc0e8400-e29b-41d4-a716-446655440008', 'sale', NOW() - INTERVAL '2 months', NOW()),
('gg0e8400-e29b-41d4-a716-446655440009', '550e8400-e29b-41d4-a716-446655440000', '660e8400-e29b-41d4-a716-446655440000', 'aa0e8400-e29b-41d4-a716-446655440006', 'out', 1, 'cc0e8400-e29b-41d4-a716-446655440009', 'sale', NOW() - INTERVAL '1 month', NOW());
