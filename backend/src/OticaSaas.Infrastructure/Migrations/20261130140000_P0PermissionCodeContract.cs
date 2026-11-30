using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261130140000_P0PermissionCodeContract")]
public sealed class P0PermissionCodeContract : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        ALTER TABLE public.permissions
            DROP CONSTRAINT IF EXISTS ck_permissions_permissions_code_format,
            DROP CONSTRAINT IF EXISTS ck_permissions_code_format;
        ALTER TABLE public.permissions
            ADD CONSTRAINT ck_permissions_code_format
            CHECK (code ~ '^[a-z0-9_]+([.][a-z0-9_]+)+
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        DO $$ BEGIN
            IF EXISTS (SELECT 1 FROM public.permissions WHERE code !~ '^[a-z]+([.][a-z]+)+$') THEN
                RAISE EXCEPTION 'Cannot restore legacy permission grammar while canonical keys require digits or underscores.';
            END IF;
        END $$;
        ALTER TABLE public.permissions
            DROP CONSTRAINT IF EXISTS ck_permissions_permissions_code_format,
            DROP CONSTRAINT IF EXISTS ck_permissions_code_format;
        ALTER TABLE public.permissions
            ADD CONSTRAINT ck_permissions_permissions_code_format CHECK (code ~ '^[a-z]+([.][a-z]+)+
        """);
}
);
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        DO $$ BEGIN
            IF EXISTS (SELECT 1 FROM public.permissions WHERE code !~ '^[a-z]+([.][a-z]+)+$') THEN
                RAISE EXCEPTION 'Cannot restore legacy permission grammar while canonical keys require digits or underscores.';
            END IF;
        END $$;
        ALTER TABLE public.permissions DROP CONSTRAINT ck_permissions_permissions_code_format;
        ALTER TABLE public.permissions ADD CONSTRAINT ck_permissions_permissions_code_format
            CHECK (code ~ '^[a-z]+([.][a-z]+)+$');
        """);
}
),
            ADD CONSTRAINT ck_permissions_code_format CHECK (code ~ '^[a-z0-9_]+([.][a-z0-9_]+)+
        """);
}
);
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        DO $$ BEGIN
            IF EXISTS (SELECT 1 FROM public.permissions WHERE code !~ '^[a-z]+([.][a-z]+)+$') THEN
                RAISE EXCEPTION 'Cannot restore legacy permission grammar while canonical keys require digits or underscores.';
            END IF;
        END $$;
        ALTER TABLE public.permissions DROP CONSTRAINT ck_permissions_permissions_code_format;
        ALTER TABLE public.permissions ADD CONSTRAINT ck_permissions_permissions_code_format
            CHECK (code ~ '^[a-z]+([.][a-z]+)+$');
        """);
}
);
        """);
}
);
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        DO $$ BEGIN
            IF EXISTS (SELECT 1 FROM public.permissions WHERE code !~ '^[a-z]+([.][a-z]+)+$') THEN
                RAISE EXCEPTION 'Cannot restore legacy permission grammar while canonical keys require digits or underscores.';
            END IF;
        END $$;
        ALTER TABLE public.permissions DROP CONSTRAINT ck_permissions_permissions_code_format;
        ALTER TABLE public.permissions ADD CONSTRAINT ck_permissions_permissions_code_format
            CHECK (code ~ '^[a-z]+([.][a-z]+)+$');
        """);
}
