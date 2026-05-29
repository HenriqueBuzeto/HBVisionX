using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSalesExtraColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE sales ADD COLUMN IF NOT EXISTS sale_number text NULL;");
            migrationBuilder.Sql("ALTER TABLE sales ADD COLUMN IF NOT EXISTS subtotal_amount numeric(12,2) NOT NULL DEFAULT 0;");
            migrationBuilder.Sql("ALTER TABLE sales ADD COLUMN IF NOT EXISTS discount_amount numeric(12,2) NOT NULL DEFAULT 0;");
            migrationBuilder.Sql("ALTER TABLE sales ADD COLUMN IF NOT EXISTS notes text NULL;");
            migrationBuilder.Sql("ALTER TABLE sales ADD COLUMN IF NOT EXISTS sold_at timestamp with time zone NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE sales DROP COLUMN IF EXISTS sold_at;");
            migrationBuilder.Sql("ALTER TABLE sales DROP COLUMN IF EXISTS notes;");
            migrationBuilder.Sql("ALTER TABLE sales DROP COLUMN IF EXISTS discount_amount;");
            migrationBuilder.Sql("ALTER TABLE sales DROP COLUMN IF EXISTS subtotal_amount;");
            migrationBuilder.Sql("ALTER TABLE sales DROP COLUMN IF EXISTS sale_number;");
        }
    }
}
