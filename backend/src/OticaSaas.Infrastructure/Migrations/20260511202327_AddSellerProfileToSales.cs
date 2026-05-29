using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSellerProfileToSales : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                @"DO $$
                BEGIN
                    -- Adicionar coluna seller_profile_id se não existir
                    IF NOT EXISTS (
                        SELECT 1 FROM information_schema.columns 
                        WHERE table_name = 'sales' AND column_name = 'seller_profile_id'
                    ) THEN
                        ALTER TABLE sales ADD COLUMN seller_profile_id UUID;
                    END IF;

                    -- Criar índice se não existir (case-insensitive)
                    IF NOT EXISTS (
                        SELECT 1 FROM pg_indexes 
                        WHERE tablename = 'sales' AND lower(indexname) = 'ix_sales_seller_profile_id'
                    ) THEN
                        CREATE INDEX IX_sales_seller_profile_id ON sales(seller_profile_id);
                    END IF;

                    -- Adicionar FK se não existir (case-insensitive)
                    IF NOT EXISTS (
                        SELECT 1 FROM information_schema.table_constraints 
                        WHERE table_name = 'sales' AND lower(constraint_name) = 'fk_sales_seller_profiles_seller_profile_id'
                    ) THEN
                        ALTER TABLE sales 
                        ADD CONSTRAINT fk_sales_seller_profiles_seller_profile_id 
                        FOREIGN KEY (seller_profile_id) REFERENCES seller_profiles(id) 
                        ON DELETE SET NULL;
                    END IF;
                END $$;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                @"DO $$
                BEGIN
                    -- Remover FK se existir
                    IF EXISTS (
                        SELECT 1 FROM information_schema.table_constraints 
                        WHERE table_name = 'sales' AND constraint_name = 'fk_sales_seller_profiles_seller_profile_id'
                    ) THEN
                        ALTER TABLE sales DROP CONSTRAINT fk_sales_seller_profiles_seller_profile_id;
                    END IF;

                    -- Remover índice se existir
                    IF EXISTS (
                        SELECT 1 FROM pg_indexes 
                        WHERE tablename = 'sales' AND indexname = 'IX_sales_seller_profile_id'
                    ) THEN
                        DROP INDEX IX_sales_seller_profile_id;
                    END IF;

                    -- Remover coluna se existir
                    IF EXISTS (
                        SELECT 1 FROM information_schema.columns 
                        WHERE table_name = 'sales' AND column_name = 'seller_profile_id'
                    ) THEN
                        ALTER TABLE sales DROP COLUMN seller_profile_id;
                    END IF;
                END $$;");
        }
    }
}
