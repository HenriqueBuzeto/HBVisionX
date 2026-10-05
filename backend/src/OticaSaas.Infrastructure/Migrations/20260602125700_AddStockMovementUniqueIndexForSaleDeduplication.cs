using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    public partial class AddStockMovementUniqueIndexForSaleDeduplication : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                CREATE UNIQUE INDEX ux_stock_movements_sale_deduplication 
                ON stock_movements (tenant_id, reference_id, reference_type, movement_type)
                WHERE reference_type = 'sale' AND movement_type = 'sale';
            ");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                DROP INDEX IF EXISTS ux_stock_movements_sale_deduplication;
            ");
        }
    }
}
