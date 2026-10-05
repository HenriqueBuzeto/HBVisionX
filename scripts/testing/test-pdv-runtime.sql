-- PDV Runtime Validation Test Script
-- This script executes runtime tests for the PDV system via SQL

-- Set tenant ID
\set tenant_id '22222222-2222-2222-2222-222222222222'

-- Step 1: Verify tenant exists
DO $$
DECLARE
    v_tenant_exists BOOLEAN;
BEGIN
    SELECT EXISTS (SELECT 1 FROM tenants WHERE id = :'tenant_id' AND deleted_at IS NULL) INTO v_tenant_exists;
    
    IF v_tenant_exists THEN
        RAISE NOTICE '✅ Tenant exists: %', :'tenant_id';
    ELSE
        RAISE NOTICE '❌ Tenant does not exist: %', :'tenant_id';
    END IF;
END $$;

-- Step 2: Get branch ID
DO $$
DECLARE
    v_branch_id UUID;
BEGIN
    SELECT id INTO v_branch_id 
    FROM branches 
    WHERE tenant_id = :'tenant_id' AND deleted_at IS NULL 
    LIMIT 1;
    
    IF v_branch_id IS NOT NULL THEN
        RAISE NOTICE '✅ Branch ID: %', v_branch_id;
    ELSE
        RAISE NOTICE '❌ No branch found for tenant';
    END IF;
END $$;

-- Step 3: Get product ID
DO $$
DECLARE
    v_product_id UUID;
BEGIN
    SELECT id INTO v_product_id 
    FROM products 
    WHERE tenant_id = :'tenant_id' AND deleted_at IS NULL 
    LIMIT 1;
    
    IF v_product_id IS NOT NULL THEN
        RAISE NOTICE '✅ Product ID: %', v_product_id;
    ELSE
        RAISE NOTICE '❌ No product found for tenant';
    END IF;
END $$;

-- Step 4: Check if cash session exists
DO $$
DECLARE
    v_cash_session_id UUID;
    v_cash_session_status TEXT;
BEGIN
    SELECT id, status INTO v_cash_session_id, v_cash_session_status
    FROM cash_sessions
    WHERE tenant_id = :'tenant_id' AND deleted_at IS NULL
    ORDER BY created_at DESC
    LIMIT 1;
    
    IF v_cash_session_id IS NOT NULL THEN
        RAISE NOTICE '✅ Cash Session ID: %, Status: %', v_cash_session_id, v_cash_session_status;
    ELSE
        RAISE NOTICE '❌ No cash session found';
    END IF;
END $$;

-- Step 5: Check existing sales
DO $$
DECLARE
    v_sale_count INT;
    v_completed_count INT;
BEGIN
    SELECT COUNT(*) INTO v_sale_count FROM sales WHERE tenant_id = :'tenant_id' AND deleted_at IS NULL;
    SELECT COUNT(*) INTO v_completed_count FROM sales WHERE tenant_id = :'tenant_id' AND status = 'completed' AND deleted_at IS NULL;
    
    RAISE NOTICE '📊 Total sales: %', v_sale_count;
    RAISE NOTICE '📊 Completed sales: %', v_completed_count;
END $$;

-- Step 6: Check stock movements
DO $$
DECLARE
    v_stock_movement_count INT;
BEGIN
    SELECT COUNT(*) INTO v_stock_movement_count FROM stock_movements WHERE tenant_id = :'tenant_id' AND deleted_at IS NULL;
    
    RAISE NOTICE '📊 Stock movements: %', v_stock_movement_count;
END $$;

-- Step 7: Check cash movements
DO $$
DECLARE
    v_cash_movement_count INT;
BEGIN
    SELECT COUNT(*) INTO v_cash_movement_count FROM cash_movements WHERE tenant_id = :'tenant_id' AND deleted_at IS NULL;
    
    RAISE NOTICE '📊 Cash movements: %', v_cash_movement_count;
END $$;

-- Step 8: Check fiscal documents
DO $$
DECLARE
    v_fiscal_document_count INT;
    v_pending_fiscal_count INT;
BEGIN
    SELECT COUNT(*) INTO v_fiscal_document_count FROM fiscal_documents WHERE tenant_id = :'tenant_id' AND deleted_at IS NULL;
    SELECT COUNT(*) INTO v_pending_fiscal_count FROM fiscal_documents WHERE tenant_id = :'tenant_id' AND status = 'pending_fiscal' AND deleted_at IS NULL;
    
    RAISE NOTICE '📊 Fiscal documents: %', v_fiscal_document_count;
    RAISE NOTICE '📊 Pending fiscal documents: %', v_pending_fiscal_count;
END $$;

-- Step 9: Check fiscal jobs
DO $$
DECLARE
    v_fiscal_job_count INT;
BEGIN
    SELECT COUNT(*) INTO v_fiscal_job_count FROM fiscal_jobs WHERE tenant_id = :'tenant_id' AND deleted_at IS NULL;
    
    RAISE NOTICE '📊 Fiscal jobs: %', v_fiscal_job_count;
END $$;

-- Summary
DO $$
BEGIN
    RAISE NOTICE '';
    RAISE NOTICE '=== Runtime Validation Summary ===';
    RAISE NOTICE 'Tenant ID: %', :'tenant_id';
    RAISE NOTICE 'Status: Database validation completed';
    RAISE NOTICE '';
    RAISE NOTICE 'Next steps:';
    RAISE NOTICE '1. If data exists, validate consistency';
    RAISE NOTICE '2. If no data exists, create test data';
    RAISE NOTICE '3. Execute sale completion via console app or unit tests';
END $$;
