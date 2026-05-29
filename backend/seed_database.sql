-- Script de Seed Completo para Banco de Dados
-- Este script popula o banco com dados de teste interconectados
-- 
-- Instruções:
-- 1. Faça backup do banco antes de executar
-- 2. Execute cada parte em ordem: seed_part1.sql, seed_part2.sql, seed_part3.sql, seed_part4.sql
-- 3. Ou execute este arquivo principal que inclui todas as partes
--
-- ATENÇÃO: Se quiser limpar o banco antes de popular, descomente os TRUNCATE statements abaixo

-- ============================================
-- LIMPAR DADOS EXISTENTES (CUIDADO EM PRODUÇÃO!)
-- ============================================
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
-- EXECUTAR PARTES EM ORDEM
-- ============================================

-- Parte 1: Tenants, Branches, Users, Seller Profiles, Customers
\i seed_part1.sql

-- Parte 2: Products e Inventory
\i seed_part2.sql

-- Parte 3: Sales, Sale Items, Sale Payments, Accounts Receivable, Inventory Movements
\i seed_part3.sql

-- Parte 4: CRM Campaigns e Targets
\i seed_part4.sql

-- ============================================
-- VERIFICAÇÃO
-- ============================================

-- Verificar contagem de registros
SELECT 'Tenants' as tabela, COUNT(*) as total FROM tenants
UNION ALL
SELECT 'Branches', COUNT(*) FROM branches
UNION ALL
SELECT 'Users', COUNT(*) FROM users
UNION ALL
SELECT 'Seller Profiles', COUNT(*) FROM seller_profiles
UNION ALL
SELECT 'Customers', COUNT(*) FROM customers
UNION ALL
SELECT 'Products', COUNT(*) FROM products
UNION ALL
SELECT 'Inventory', COUNT(*) FROM inventory
UNION ALL
SELECT 'Sales', COUNT(*) FROM sales
UNION ALL
SELECT 'Sale Items', COUNT(*) FROM sale_items
UNION ALL
SELECT 'Sale Payments', COUNT(*) FROM sale_payments
UNION ALL
SELECT 'Accounts Receivable', COUNT(*) FROM accounts_receivable
UNION ALL
SELECT 'Inventory Movements', COUNT(*) FROM inventory_movements
UNION ALL
SELECT 'CRM Campaigns', COUNT(*) FROM crm_campaigns
UNION ALL
SELECT 'CRM Targets', COUNT(*) FROM crm_campaign_targets;

-- ============================================
-- RESUMO DOS DADOS CRIADOS
-- ============================================

-- Mix de pagamentos (para testar dashboard de pagamentos)
SELECT payment_method, COUNT(*) as quantidade, SUM(final_amount) as total
FROM sales
GROUP BY payment_method;

-- Status das contas a receber (para testar pós-venda)
SELECT status, COUNT(*) as quantidade, SUM(amount) as total
FROM accounts_receivable
GROUP BY status;

-- Status das campanhas CRM (para testar CRM)
SELECT 
    c.name as campanha,
    COUNT(ct.id) as targets,
    SUM(CASE WHEN ct.status = 'sent' THEN 1 ELSE 0 END) as enviados,
    SUM(CASE WHEN ct.status = 'responded' THEN 1 ELSE 0 END) as respondidos,
    SUM(CASE WHEN ct.status = 'converted' THEN 1 ELSE 0 END) as convertidos
FROM crm_campaigns c
LEFT JOIN crm_campaign_targets ct ON c.id = ct.campaign_id
GROUP BY c.name;

-- Clientes com vendas no crediário (para testar contas a receber)
SELECT 
    c.name,
    c.phone,
    COUNT(ar.id) as parcelas_pendentes,
    SUM(CASE WHEN ar.status = 'pending' THEN ar.amount ELSE 0 END) as total_pendente,
    SUM(CASE WHEN ar.status = 'overdue' THEN ar.amount ELSE 0 END) as total_atrasado
FROM customers c
JOIN accounts_receivable ar ON c.id = ar.customer_id
WHERE ar.status IN ('pending', 'overdue')
GROUP BY c.id, c.name, c.phone;
