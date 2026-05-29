-- Adicionar seller_profile_id à tabela sales
ALTER TABLE sales 
ADD COLUMN IF NOT EXISTS seller_profile_id uuid NULL;

CREATE INDEX IF NOT EXISTS ix_sales_seller_profile_id 
ON sales(seller_profile_id);
