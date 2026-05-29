-- Marcar a migration como aplicada
INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260508200000_EnhanceSellerProfileFields', '10.0.4')
ON CONFLICT ("MigrationId") DO NOTHING;

-- Aplicar os campos do seller_profile
ALTER TABLE seller_profiles 
ADD COLUMN IF NOT EXISTS avatar text NULL,
ADD COLUMN IF NOT EXISTS color text NULL,
ADD COLUMN IF NOT EXISTS role text NULL,
ADD COLUMN IF NOT EXISTS status text NULL,
ADD COLUMN IF NOT EXISTS supervisor_id uuid NULL,
ADD COLUMN IF NOT EXISTS ranking integer NULL,
ADD COLUMN IF NOT EXISTS kpi_monthly_sales numeric(18,2) NULL,
ADD COLUMN IF NOT EXISTS kpi_monthly_commission numeric(18,2) NULL,
ADD COLUMN IF NOT EXISTS kpi_monthly_deals integer NULL,
ADD COLUMN IF NOT EXISTS kpi_goal_achieved_percent numeric(5,2) NULL;

CREATE INDEX IF NOT EXISTS ix_seller_profiles_supervisor_id 
ON seller_profiles(supervisor_id);
