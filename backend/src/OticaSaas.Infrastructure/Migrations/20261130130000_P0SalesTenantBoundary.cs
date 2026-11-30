using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Infrastructure.Migrations;

// Additional database-only constraints preserve existing EF navigation mappings
// and delete actions. PostgreSQL validates existing rows; no silent data repair.
[DbContext(typeof(AppDbContext))]
[Migration("20261130130000_P0SalesTenantBoundary")]
public sealed class P0SalesTenantBoundary : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE UNIQUE INDEX ux_p0_branches_scope ON branches (tenant_id, id);
            CREATE UNIQUE INDEX ux_p0_customers_scope ON customers (tenant_id, id);
            CREATE UNIQUE INDEX ux_p0_doctors_scope ON doctors (tenant_id, id);
            CREATE UNIQUE INDEX ux_p0_users_scope ON users (tenant_id, id);
            CREATE UNIQUE INDEX ux_p0_seller_profiles_scope ON seller_profiles (tenant_id, id);
            CREATE UNIQUE INDEX ux_p0_cash_sessions_scope ON cash_sessions (tenant_id, branch_id, id);
            CREATE UNIQUE INDEX ux_p0_sales_scope ON sales (tenant_id, branch_id, id);
            CREATE UNIQUE INDEX ux_p0_products_scope ON products (tenant_id, id);
            CREATE UNIQUE INDEX ux_p0_product_variants_scope ON product_variants (tenant_id, id);
            ALTER TABLE sales ADD CONSTRAINT fk_p0_sales_branch FOREIGN KEY (tenant_id, branch_id) REFERENCES branches (tenant_id, id) DEFERRABLE INITIALLY IMMEDIATE;
            ALTER TABLE sales ADD CONSTRAINT fk_p0_sales_customer FOREIGN KEY (tenant_id, customer_id) REFERENCES customers (tenant_id, id) DEFERRABLE INITIALLY IMMEDIATE;
            ALTER TABLE sales ADD CONSTRAINT fk_p0_sales_doctor FOREIGN KEY (tenant_id, doctor_id) REFERENCES doctors (tenant_id, id) DEFERRABLE INITIALLY IMMEDIATE;
            ALTER TABLE sales ADD CONSTRAINT fk_p0_sales_seller FOREIGN KEY (tenant_id, seller_user_id) REFERENCES users (tenant_id, id) DEFERRABLE INITIALLY IMMEDIATE;
            ALTER TABLE sales ADD CONSTRAINT fk_p0_sales_seller_profile FOREIGN KEY (tenant_id, seller_profile_id) REFERENCES seller_profiles (tenant_id, id) DEFERRABLE INITIALLY IMMEDIATE;
            ALTER TABLE sales ADD CONSTRAINT fk_p0_sales_cash FOREIGN KEY (tenant_id, branch_id, cash_session_id) REFERENCES cash_sessions (tenant_id, branch_id, id) DEFERRABLE INITIALLY IMMEDIATE;
            ALTER TABLE cash_sessions ADD CONSTRAINT fk_p0_cash_sessions_branch FOREIGN KEY (tenant_id, branch_id) REFERENCES branches (tenant_id, id) DEFERRABLE INITIALLY IMMEDIATE;
            ALTER TABLE sale_items ADD CONSTRAINT fk_p0_sale_items_sale FOREIGN KEY (tenant_id, branch_id, sale_id) REFERENCES sales (tenant_id, branch_id, id) DEFERRABLE INITIALLY IMMEDIATE;
            ALTER TABLE sale_items ADD CONSTRAINT fk_p0_sale_items_product FOREIGN KEY (tenant_id, product_id) REFERENCES products (tenant_id, id) DEFERRABLE INITIALLY IMMEDIATE;
            ALTER TABLE sale_items ADD CONSTRAINT fk_p0_sale_items_variant FOREIGN KEY (tenant_id, product_variant_id) REFERENCES product_variants (tenant_id, id) DEFERRABLE INITIALLY IMMEDIATE;
            ALTER TABLE sale_payments ADD CONSTRAINT fk_p0_sale_payments_sale FOREIGN KEY (tenant_id, branch_id, sale_id) REFERENCES sales (tenant_id, branch_id, id) DEFERRABLE INITIALLY IMMEDIATE;
            ALTER TABLE sale_payments ADD CONSTRAINT fk_p0_sale_payments_cash FOREIGN KEY (tenant_id, branch_id, cash_session_id) REFERENCES cash_sessions (tenant_id, branch_id, id) DEFERRABLE INITIALLY IMMEDIATE;
            ALTER TABLE user_branch_accesses ADD CONSTRAINT fk_p0_user_branch_accesses_branch FOREIGN KEY (tenant_id, branch_id) REFERENCES branches (tenant_id, id) DEFERRABLE INITIALLY IMMEDIATE;
            ALTER TABLE user_branch_accesses ADD CONSTRAINT fk_p0_user_branch_accesses_user FOREIGN KEY (tenant_id, user_id) REFERENCES users (tenant_id, id) DEFERRABLE INITIALLY IMMEDIATE;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE user_branch_accesses DROP CONSTRAINT fk_p0_user_branch_accesses_user;
            ALTER TABLE user_branch_accesses DROP CONSTRAINT fk_p0_user_branch_accesses_branch;
            ALTER TABLE sale_payments DROP CONSTRAINT fk_p0_sale_payments_cash;
            ALTER TABLE sale_payments DROP CONSTRAINT fk_p0_sale_payments_sale;
            ALTER TABLE sale_items DROP CONSTRAINT fk_p0_sale_items_variant;
            ALTER TABLE sale_items DROP CONSTRAINT fk_p0_sale_items_product;
            ALTER TABLE sale_items DROP CONSTRAINT fk_p0_sale_items_sale;
            ALTER TABLE cash_sessions DROP CONSTRAINT fk_p0_cash_sessions_branch;
            ALTER TABLE sales DROP CONSTRAINT fk_p0_sales_cash;
            ALTER TABLE sales DROP CONSTRAINT fk_p0_sales_seller_profile;
            ALTER TABLE sales DROP CONSTRAINT fk_p0_sales_seller;
            ALTER TABLE sales DROP CONSTRAINT fk_p0_sales_doctor;
            ALTER TABLE sales DROP CONSTRAINT fk_p0_sales_customer;
            ALTER TABLE sales DROP CONSTRAINT fk_p0_sales_branch;
            DROP INDEX ux_p0_product_variants_scope;
            DROP INDEX ux_p0_products_scope;
            DROP INDEX ux_p0_sales_scope;
            DROP INDEX ux_p0_cash_sessions_scope;
            DROP INDEX ux_p0_seller_profiles_scope;
            DROP INDEX ux_p0_users_scope;
            DROP INDEX ux_p0_doctors_scope;
            DROP INDEX ux_p0_customers_scope;
            DROP INDEX ux_p0_branches_scope;
            """);
    }
}
