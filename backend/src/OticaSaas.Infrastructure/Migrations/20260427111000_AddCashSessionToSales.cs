using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations;

public partial class AddCashSessionToSales : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
ALTER TABLE IF EXISTS public.sales
    ADD COLUMN IF NOT EXISTS cash_session_id uuid NULL;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_constraint
        WHERE conname = 'fk_sales_cash_sessions_cash_session_id'
    ) THEN
        ALTER TABLE public.sales
            ADD CONSTRAINT fk_sales_cash_sessions_cash_session_id
            FOREIGN KEY (cash_session_id)
            REFERENCES public.cash_sessions(id)
            ON DELETE SET NULL;
    END IF;
END $$;

CREATE INDEX IF NOT EXISTS ix_sales_cash_session_id
    ON public.sales (cash_session_id);

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_constraint
        WHERE conname = 'ck_sales_completed_requires_cash_session'
    ) THEN
        ALTER TABLE public.sales
            ADD CONSTRAINT ck_sales_completed_requires_cash_session
            CHECK (status <> 'completed' OR cash_session_id IS NOT NULL);
    END IF;
END $$;
");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
ALTER TABLE IF EXISTS public.sales
    DROP CONSTRAINT IF EXISTS ck_sales_completed_requires_cash_session;

DROP INDEX IF EXISTS public.ix_sales_cash_session_id;

ALTER TABLE IF EXISTS public.sales
    DROP CONSTRAINT IF EXISTS fk_sales_cash_sessions_cash_session_id;

ALTER TABLE IF EXISTS public.sales
    DROP COLUMN IF EXISTS cash_session_id;
");
    }
}
