using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations;

public partial class RenamePascalToSnakeCase : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- Helper to convert PascalCase/CamelCase to snake_case
CREATE OR REPLACE FUNCTION public.fn__to_snake_case(p_text text)
RETURNS text
LANGUAGE plpgsql
IMMUTABLE
AS $$
DECLARE
    result text := '';
    ch text;
    i int;
BEGIN
    IF p_text IS NULL OR length(p_text) = 0 THEN
        RETURN p_text;
    END IF;

    FOR i IN 1..length(p_text) LOOP
        ch := substr(p_text, i, 1);
        IF ch ~ '[A-Z]' THEN
            IF i > 1 AND substr(p_text, i - 1, 1) !~ '[_A-Z]' THEN
                result := result || '_';
            END IF;
            result := result || lower(ch);
        ELSE
            result := result || ch;
        END IF;
    END LOOP;

    RETURN result;
END;
$$;

-- Ensure EF migrations history table keeps its expected column names (MigrationId/ProductVersion).
-- This migration must NOT snake_case those columns, otherwise EF can't insert new migration rows.
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM information_schema.tables
        WHERE table_schema = 'public' AND table_name = '__ef_migrations_history'
    ) THEN
        IF EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = '__ef_migrations_history' AND column_name = 'migration_id'
        ) AND NOT EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = '__ef_migrations_history' AND column_name = 'MigrationId'
        ) THEN
            EXECUTE 'ALTER TABLE public.__ef_migrations_history RENAME COLUMN migration_id TO ""MigrationId""';
        END IF;

        IF EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = '__ef_migrations_history' AND column_name = 'product_version'
        ) AND NOT EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = '__ef_migrations_history' AND column_name = 'ProductVersion'
        ) THEN
            EXECUTE 'ALTER TABLE public.__ef_migrations_history RENAME COLUMN product_version TO ""ProductVersion""';
        END IF;
    END IF;
END $$;

-- 1) Rename tables with uppercase letters to snake_case (safe, no data loss)
DO $$
DECLARE
    r record;
    new_name text;
BEGIN
    FOR r IN
        SELECT schemaname, tablename
        FROM pg_tables
        WHERE schemaname = 'public'
          AND tablename ~ '[A-Z]'
          AND tablename <> '__EFMigrationsHistory'
        ORDER BY tablename
    LOOP
        new_name := public.fn__to_snake_case(r.tablename);

        IF new_name <> r.tablename AND NOT EXISTS (
            SELECT 1
            FROM pg_tables t
            WHERE t.schemaname = r.schemaname
              AND t.tablename = new_name
        ) THEN
            EXECUTE format('ALTER TABLE %I.%I RENAME TO %I', r.schemaname, r.tablename, new_name);
        END IF;
    END LOOP;
END $$;

-- 2) Rename columns with uppercase letters to snake_case (safe, no data loss)
DO $$
DECLARE
    r record;
    new_name text;
BEGIN
    FOR r IN
        SELECT table_schema, table_name, column_name
        FROM information_schema.columns
        WHERE table_schema = 'public'
          AND column_name ~ '[A-Z]'
          AND table_name <> '__EFMigrationsHistory'
          AND table_name <> '__ef_migrations_history'
    LOOP
        new_name := public.fn__to_snake_case(r.column_name);
        IF new_name <> r.column_name THEN
            EXECUTE format('ALTER TABLE %I.%I RENAME COLUMN %I TO %I', r.table_schema, r.table_name, r.column_name, new_name);
        END IF;
    END LOOP;
END $$;

-- 3) Rename primary keys to pk_<table>
DO $$
DECLARE
    r record;
    tname text;
    desired text;
BEGIN
    FOR r IN
        SELECT c.oid, c.conname, c.conrelid
        FROM pg_constraint c
        JOIN pg_namespace n ON n.oid = c.connamespace
        WHERE n.nspname = 'public'
          AND c.contype = 'p'
    LOOP
        tname := (SELECT relname FROM pg_class WHERE oid = r.conrelid);
        IF tname IN ('__EFMigrationsHistory','__ef_migrations_history') THEN
            CONTINUE;
        END IF;
        desired := 'pk_' || tname;
        IF r.conname <> desired THEN
            EXECUTE format('ALTER TABLE %I RENAME CONSTRAINT %I TO %I', tname, r.conname, desired);
        END IF;
    END LOOP;
END $$;

-- 4) Rename foreign keys to fk_<table>_<ref_table>_<col>
DO $$
DECLARE
    r record;
    src_table text;
    ref_table text;
    col_name text;
    desired text;
BEGIN
    FOR r IN
        SELECT c.oid, c.conname, c.conrelid, c.confrelid, c.conkey
        FROM pg_constraint c
        JOIN pg_namespace n ON n.oid = c.connamespace
        WHERE n.nspname = 'public'
          AND c.contype = 'f'
    LOOP
        src_table := (SELECT relname FROM pg_class WHERE oid = r.conrelid);
        ref_table := (SELECT relname FROM pg_class WHERE oid = r.confrelid);

        IF src_table IN ('__EFMigrationsHistory','__ef_migrations_history') OR ref_table IN ('__EFMigrationsHistory','__ef_migrations_history') THEN
            CONTINUE;
        END IF;

        SELECT a.attname INTO col_name
        FROM pg_attribute a
        WHERE a.attrelid = r.conrelid
          AND a.attnum = r.conkey[1];

        desired := 'fk_' || src_table || '_' || ref_table || '_' || col_name;
        IF r.conname <> desired THEN
            EXECUTE format('ALTER TABLE %I RENAME CONSTRAINT %I TO %I', src_table, r.conname, desired);
        END IF;
    END LOOP;
END $$;

-- 5) Rename check constraints to ck_<table>_<snake_case(existing_name_without_prefix)>
DO $$
DECLARE
    r record;
    src_table text;
    desired text;
    base_name text;
BEGIN
    FOR r IN
        SELECT c.oid, c.conname, c.conrelid
        FROM pg_constraint c
        JOIN pg_namespace n ON n.oid = c.connamespace
        WHERE n.nspname = 'public'
          AND c.contype = 'c'
    LOOP
        src_table := (SELECT relname FROM pg_class WHERE oid = r.conrelid);

        IF src_table IN ('__EFMigrationsHistory','__ef_migrations_history') THEN
            CONTINUE;
        END IF;

        base_name := r.conname;
        base_name := regexp_replace(base_name, '^(CK_|ck_)', '');
        base_name := public.fn__to_snake_case(base_name);

        desired := 'ck_' || src_table || '_' || base_name;
        desired := regexp_replace(desired, '_+', '_', 'g');

        IF r.conname <> desired THEN
            EXECUTE format('ALTER TABLE %I RENAME CONSTRAINT %I TO %I', src_table, r.conname, desired);
        END IF;
    END LOOP;
END $$;

-- 6) Rename indexes that were generated as IX_* or UX_* to ix_/ux_ snake_case.
--    We purposely skip expression indexes (e.g. lower(email)) and any index already in the desired format.
DO $$
DECLARE
    r record;
    desired text;
    cols text;
    prefix text;
BEGIN
    FOR r IN
        SELECT i.relname AS index_name,
               t.relname AS table_name,
               ix.indisunique,
               pg_get_indexdef(i.oid) AS index_def,
               i.oid AS index_oid,
               ix.indkey
        FROM pg_class i
        JOIN pg_index ix ON ix.indexrelid = i.oid
        JOIN pg_class t ON t.oid = ix.indrelid
        JOIN pg_namespace n ON n.oid = t.relnamespace
        WHERE n.nspname = 'public'
          AND (i.relname LIKE 'IX\_%' OR i.relname LIKE 'UX\_%')
    LOOP
        IF r.table_name IN ('__EFMigrationsHistory','__ef_migrations_history') THEN
            CONTINUE;
        END IF;

        -- Skip expression indexes
        IF r.index_def ~ '[(]' THEN
            CONTINUE;
        END IF;

        SELECT string_agg(a.attname, '_' ORDER BY x.n)
        INTO cols
        FROM unnest(r.indkey) WITH ORDINALITY AS x(attnum, n)
        JOIN pg_attribute a ON a.attrelid = (SELECT oid FROM pg_class WHERE relname = r.table_name AND relnamespace = (SELECT oid FROM pg_namespace WHERE nspname='public'))
                          AND a.attnum = x.attnum
        WHERE x.attnum > 0;

        prefix := CASE WHEN r.indisunique THEN 'ux_' ELSE 'ix_' END;
        desired := prefix || r.table_name || '_' || coalesce(cols, '');

        -- Avoid trailing underscore if cols is null
        desired := regexp_replace(desired, '_$', '');

        IF r.index_name <> desired THEN
            EXECUTE format('ALTER INDEX %I RENAME TO %I', r.index_name, desired);
        END IF;
    END LOOP;
END $$;

-- 7) Standard updated_at trigger
CREATE OR REPLACE FUNCTION public.trg_set_updated_at()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    NEW.updated_at = now();
    RETURN NEW;
END;
$$;

DO $$
DECLARE
    r record;
    trg_name text;
BEGIN
    FOR r IN
        SELECT c.table_name
        FROM information_schema.columns c
        WHERE c.table_schema = 'public'
          AND c.column_name = 'updated_at'
        GROUP BY c.table_name
    LOOP
        trg_name := 'trg_set_updated_at__' || r.table_name;

        IF NOT EXISTS (
            SELECT 1
            FROM pg_trigger t
            JOIN pg_class tbl ON tbl.oid = t.tgrelid
            JOIN pg_namespace n ON n.oid = tbl.relnamespace
            WHERE n.nspname = 'public'
              AND tbl.relname = r.table_name
              AND t.tgname = trg_name
              AND NOT t.tgisinternal
        ) THEN
            EXECUTE format('CREATE TRIGGER %I BEFORE UPDATE ON %I FOR EACH ROW EXECUTE FUNCTION public.trg_set_updated_at()', trg_name, r.table_name);
        END IF;
    END LOOP;
END $$;

-- 6) Clean up helper function (keep it for future use)
");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Down is intentionally left empty: reversing a full snake_case standardization safely is not supported.
    }
}
