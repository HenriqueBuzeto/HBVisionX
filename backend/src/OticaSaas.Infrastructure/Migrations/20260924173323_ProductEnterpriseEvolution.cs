using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ProductEnterpriseEvolution : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Atualizar ProductBrand: NormalizedName, Code, IsActive, Version
            migrationBuilder.AddColumn<string>(
                name: "code",
                table: "product_brands",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "normalized_name",
                table: "product_brands",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "is_active",
                table: "product_brands",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "product_brands",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.Sql("UPDATE product_brands SET normalized_name = UPPER(REGEXP_REPLACE(TRIM(name), '\\s+', ' ', 'g')) WHERE normalized_name = '' OR normalized_name IS NULL;");

            migrationBuilder.CreateIndex(
                name: "ux_product_brands_tenant_id",
                table: "product_brands",
                columns: new[] { "tenant_id", "id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_product_brands_tenant_normalized_name",
                table: "product_brands",
                columns: new[] { "tenant_id", "normalized_name" },
                unique: true,
                filter: "\"deleted_at\" IS NULL");

            // 2. Criar Tabela product_models
            migrationBuilder.CreateTable(
                name: "product_models",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    code = table.Column<string>(type: "text", nullable: false),
                    normalized_code = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    description = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_models", x => x.id);
                    table.ForeignKey(
                        name: "fk_product_models_product_brands_brand_id",
                        columns: x => new { x.tenant_id, x.brand_id },
                        principalTable: "product_brands",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ux_product_models_tenant_id",
                table: "product_models",
                columns: new[] { "tenant_id", "id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_product_models_tenant_brand_code",
                table: "product_models",
                columns: new[] { "tenant_id", "brand_id", "normalized_code" },
                unique: true,
                filter: "\"deleted_at\" IS NULL");

            // 3. Atualizar product_categories com NodeType, SortOrder, IsActive, Version, NormalizedName
            migrationBuilder.AddColumn<string>(
                name: "code",
                table: "product_categories",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "node_type",
                table: "product_categories",
                type: "text",
                nullable: false,
                defaultValue: "CATEGORY");

            migrationBuilder.AddColumn<string>(
                name: "normalized_name",
                table: "product_categories",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "sort_order",
                table: "product_categories",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "is_active",
                table: "product_categories",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "product_categories",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.Sql("UPDATE product_categories SET normalized_name = UPPER(REGEXP_REPLACE(TRIM(name), '\\s+', ' ', 'g')) WHERE normalized_name = '' OR normalized_name IS NULL;");

            migrationBuilder.CreateIndex(
                name: "ux_product_categories_tenant_id",
                table: "product_categories",
                columns: new[] { "tenant_id", "id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_product_categories_root_normalized_name",
                table: "product_categories",
                columns: new[] { "tenant_id", "normalized_name" },
                unique: true,
                filter: "\"parent_id\" IS NULL AND \"deleted_at\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "ux_product_categories_child_normalized_name",
                table: "product_categories",
                columns: new[] { "tenant_id", "parent_id", "normalized_name" },
                unique: true,
                filter: "\"parent_id\" IS NOT NULL AND \"deleted_at\" IS NULL");

            // Trigger PostgreSQL para Invariantes da Taxonomia
            migrationBuilder.Sql(@"
CREATE OR REPLACE FUNCTION trg_fn_enforce_product_category_invariants()
RETURNS TRIGGER AS $$
DECLARE
    v_parent_node_type TEXT;
    v_parent_tenant UUID;
BEGIN
    IF NEW.node_type = 'GROUP' THEN
        IF NEW.parent_id IS NOT NULL THEN
            RAISE EXCEPTION 'Nós do tipo GROUP não podem possuir nó pai (parent_id deve ser NULL). ID: %', NEW.id;
        END IF;
        RETURN NEW;
    END IF;

    IF NEW.parent_id IS NULL THEN
        RAISE EXCEPTION 'Nós do tipo % devem possuir parent_id obrigatório. ID: %', NEW.node_type, NEW.id;
    END IF;

    SELECT node_type, tenant_id INTO v_parent_node_type, v_parent_tenant
    FROM product_categories
    WHERE id = NEW.parent_id;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Nó pai % não encontrado.', NEW.parent_id;
    END IF;

    IF v_parent_tenant <> NEW.tenant_id THEN
        RAISE EXCEPTION 'Violacao de isolamento multi-tenant: pai pertence ao tenant % e filho ao tenant %', v_parent_tenant, NEW.tenant_id;
    END IF;

    IF NEW.node_type = 'CATEGORY' AND v_parent_node_type <> 'GROUP' THEN
        RAISE EXCEPTION 'Nó do tipo CATEGORY só pode ter como pai um nó do tipo GROUP. Pai atual é: %', v_parent_node_type;
    END IF;

    IF NEW.node_type = 'SUBGROUP' AND v_parent_node_type <> 'CATEGORY' THEN
        RAISE EXCEPTION 'Nó do tipo SUBGROUP só pode ter como pai um nó do tipo CATEGORY. Pai atual é: %', v_parent_node_type;
    END IF;

    IF TG_OP = 'UPDATE' AND NEW.parent_id IS NOT NULL THEN
        IF EXISTS (
            WITH RECURSIVE category_tree AS (
                SELECT id, parent_id FROM product_categories WHERE id = NEW.parent_id
                UNION ALL
                SELECT c.id, c.parent_id FROM product_categories c
                JOIN category_tree ct ON c.id = ct.parent_id
            )
            SELECT 1 FROM category_tree WHERE id = NEW.id
        ) THEN
            RAISE EXCEPTION 'Ciclo detectado na taxonomia! O nó % não pode ser descendente de si mesmo.', NEW.id;
        END IF;
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_product_category_invariants ON product_categories;
CREATE TRIGGER trg_product_category_invariants
BEFORE INSERT OR UPDATE ON product_categories
FOR EACH ROW EXECUTE FUNCTION trg_fn_enforce_product_category_invariants();
");

            // 4. Atualizar products: adicionar model_id e composite index
            migrationBuilder.AddColumn<Guid>(
                name: "model_id",
                table: "products",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_products_tenant_id",
                table: "products",
                columns: new[] { "tenant_id", "id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_products_model_id",
                table: "products",
                column: "model_id");

            migrationBuilder.AddForeignKey(
                name: "fk_products_product_models_model_id",
                table: "products",
                column: "model_id",
                principalTable: "product_models",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // 5. Atributos de Armação
            migrationBuilder.CreateTable(
                name: "frame_materials",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    normalized_name = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    code = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_frame_materials", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ux_frame_materials_tenant_id",
                table: "frame_materials",
                columns: new[] { "tenant_id", "id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_frame_materials_tenant_name",
                table: "frame_materials",
                columns: new[] { "tenant_id", "normalized_name" },
                unique: true,
                filter: "\"deleted_at\" IS NULL");

            migrationBuilder.CreateTable(
                name: "catalog_colors",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    normalized_name = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    hex_code = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_catalog_colors", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ux_catalog_colors_tenant_id",
                table: "catalog_colors",
                columns: new[] { "tenant_id", "id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_catalog_colors_tenant_name",
                table: "catalog_colors",
                columns: new[] { "tenant_id", "normalized_name" },
                unique: true,
                filter: "\"deleted_at\" IS NULL");

            migrationBuilder.CreateTable(
                name: "frame_shapes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    normalized_name = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    code = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_frame_shapes", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ux_frame_shapes_tenant_id",
                table: "frame_shapes",
                columns: new[] { "tenant_id", "id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_frame_shapes_tenant_name",
                table: "frame_shapes",
                columns: new[] { "tenant_id", "normalized_name" },
                unique: true,
                filter: "\"deleted_at\" IS NULL");

            migrationBuilder.CreateTable(
                name: "catalog_genders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    code = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_catalog_genders", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ux_catalog_genders_tenant_id",
                table: "catalog_genders",
                columns: new[] { "tenant_id", "id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_catalog_genders_tenant_code",
                table: "catalog_genders",
                columns: new[] { "tenant_id", "code" },
                unique: true,
                filter: "\"deleted_at\" IS NULL");

            migrationBuilder.CreateTable(
                name: "frame_mount_types",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    normalized_name = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    code = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_frame_mount_types", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ux_frame_mount_types_tenant_id",
                table: "frame_mount_types",
                columns: new[] { "tenant_id", "id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_frame_mount_types_tenant_name",
                table: "frame_mount_types",
                columns: new[] { "tenant_id", "normalized_name" },
                unique: true,
                filter: "\"deleted_at\" IS NULL");

            // Atualizar frames com novas FKs
            migrationBuilder.AddColumn<Guid>(
                name: "shape_id",
                table: "frames",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "gender_id",
                table: "frames",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "mount_type_id",
                table: "frames",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "primary_color_id",
                table: "frames",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddForeignKey(
                name: "fk_frames_frame_shapes_shape_id",
                table: "frames",
                column: "shape_id",
                principalTable: "frame_shapes",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_frames_catalog_genders_gender_id",
                table: "frames",
                column: "gender_id",
                principalTable: "catalog_genders",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_frames_frame_mount_types_mount_type_id",
                table: "frames",
                column: "mount_type_id",
                principalTable: "frame_mount_types",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_frames_catalog_colors_primary_color_id",
                table: "frames",
                column: "primary_color_id",
                principalTable: "catalog_colors",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.CreateTable(
                name: "frame_material_assignments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    frame_id = table.Column<Guid>(type: "uuid", nullable: false),
                    material_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_main = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_frame_material_assignments", x => x.id);
                    table.ForeignKey(
                        name: "fk_frame_material_assignments_frames_frame_id",
                        column: x => x.frame_id,
                        principalTable: "frames",
                        principalColumn: "product_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_frame_material_assignments_frame_materials_material_id",
                        columns: x => new { x.tenant_id, x.material_id },
                        principalTable: "frame_materials",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ux_frame_material_assignments_unique",
                table: "frame_material_assignments",
                columns: new[] { "tenant_id", "frame_id", "material_id" },
                unique: true);

            // 6. Atributos de Lente
            migrationBuilder.CreateTable(
                name: "lens_manufacturers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    normalized_name = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    code = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lens_manufacturers", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ux_lens_manufacturers_tenant_id",
                table: "lens_manufacturers",
                columns: new[] { "tenant_id", "id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_lens_manufacturers_tenant_name",
                table: "lens_manufacturers",
                columns: new[] { "tenant_id", "normalized_name" },
                unique: true,
                filter: "\"deleted_at\" IS NULL");

            migrationBuilder.CreateTable(
                name: "lens_lines",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    manufacturer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    normalized_name = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    code = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lens_lines", x => x.id);
                    table.ForeignKey(
                        name: "fk_lens_lines_lens_manufacturers_manufacturer_id",
                        columns: x => new { x.tenant_id, x.manufacturer_id },
                        principalTable: "lens_manufacturers",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ux_lens_lines_tenant_id",
                table: "lens_lines",
                columns: new[] { "tenant_id", "id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_lens_lines_tenant_mfg_name",
                table: "lens_lines",
                columns: new[] { "tenant_id", "manufacturer_id", "normalized_name" },
                unique: true,
                filter: "\"deleted_at\" IS NULL");

            migrationBuilder.CreateTable(
                name: "lens_designs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    normalized_name = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    code = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lens_designs", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ux_lens_designs_tenant_id",
                table: "lens_designs",
                columns: new[] { "tenant_id", "id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_lens_designs_tenant_name",
                table: "lens_designs",
                columns: new[] { "tenant_id", "normalized_name" },
                unique: true,
                filter: "\"deleted_at\" IS NULL");

            migrationBuilder.CreateTable(
                name: "lens_materials",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    normalized_name = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    default_index = table.Column<decimal>(type: "numeric(5,3)", precision: 5, scale: 3, nullable: true),
                    abbe_value = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lens_materials", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ux_lens_materials_tenant_id",
                table: "lens_materials",
                columns: new[] { "tenant_id", "id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_lens_materials_tenant_name",
                table: "lens_materials",
                columns: new[] { "tenant_id", "normalized_name" },
                unique: true,
                filter: "\"deleted_at\" IS NULL");

            migrationBuilder.CreateTable(
                name: "lens_refractive_indexes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    value = table.Column<decimal>(type: "numeric(5,3)", precision: 5, scale: 3, nullable: false),
                    label = table.Column<string>(type: "text", nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lens_refractive_indexes", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ux_lens_refractive_indexes_tenant_id",
                table: "lens_refractive_indexes",
                columns: new[] { "tenant_id", "id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_lens_refractive_indexes_tenant_value",
                table: "lens_refractive_indexes",
                columns: new[] { "tenant_id", "value" },
                unique: true,
                filter: "\"deleted_at\" IS NULL");

            migrationBuilder.CreateTable(
                name: "lens_treatments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    normalized_name = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    category = table.Column<string>(type: "text", nullable: false, defaultValue: "ANTI_REFLECTIVE"),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lens_treatments", x => x.id);
                    table.CheckConstraint("ck_lens_treatments_category", "category IN ('ANTI_REFLECTIVE', 'BLUE_FILTER', 'PHOTOSENSITIVE', 'POLARIZED', 'UV_PROTECTION', 'TINTING')");
                });

            migrationBuilder.CreateIndex(
                name: "ux_lens_treatments_tenant_id",
                table: "lens_treatments",
                columns: new[] { "tenant_id", "id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_lens_treatments_tenant_name",
                table: "lens_treatments",
                columns: new[] { "tenant_id", "normalized_name" },
                unique: true,
                filter: "\"deleted_at\" IS NULL");

            // Atualizar lenses com novas FKs
            migrationBuilder.AddColumn<Guid>(
                name: "manufacturer_id",
                table: "lenses",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "line_id",
                table: "lenses",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "design_id",
                table: "lenses",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "material_id",
                table: "lenses",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "refractive_index_id",
                table: "lenses",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddForeignKey(
                name: "fk_lenses_lens_manufacturers_manufacturer_id",
                table: "lenses",
                column: "manufacturer_id",
                principalTable: "lens_manufacturers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_lenses_lens_lines_line_id",
                table: "lenses",
                column: "line_id",
                principalTable: "lens_lines",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_lenses_lens_designs_design_id",
                table: "lenses",
                column: "design_id",
                principalTable: "lens_designs",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_lenses_lens_materials_material_id",
                table: "lenses",
                column: "material_id",
                principalTable: "lens_materials",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_lenses_lens_refractive_indexes_refractive_index_id",
                table: "lenses",
                column: "refractive_index_id",
                principalTable: "lens_refractive_indexes",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.CreateTable(
                name: "lens_treatment_assignments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    lens_id = table.Column<Guid>(type: "uuid", nullable: false),
                    treatment_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lens_treatment_assignments", x => x.id);
                    table.ForeignKey(
                        name: "fk_lens_treatment_assignments_lenses_lens_id",
                        column: x => x.lens_id,
                        principalTable: "lenses",
                        principalColumn: "product_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_lens_treatment_assignments_lens_treatments_treatment_id",
                        columns: x => new { x.tenant_id, x.treatment_id },
                        principalTable: "lens_treatments",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ux_lens_treatment_assignments_unique",
                table: "lens_treatment_assignments",
                columns: new[] { "tenant_id", "lens_id", "treatment_id" },
                unique: true);

            // 7. SaleItem Snapshots
            migrationBuilder.AddColumn<Guid>(
                name: "brand_id_snapshot",
                table: "sale_items",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "brand_name_snapshot",
                table: "sale_items",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "model_id_snapshot",
                table: "sale_items",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "model_code_snapshot",
                table: "sale_items",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "taxonomy_node_id_snapshot",
                table: "sale_items",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "taxonomy_path_snapshot",
                table: "sale_items",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "color_id_snapshot",
                table: "sale_items",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "color_name_snapshot",
                table: "sale_items",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "shape_id_snapshot",
                table: "sale_items",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "shape_name_snapshot",
                table: "sale_items",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "gender_id_snapshot",
                table: "sale_items",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "gender_name_snapshot",
                table: "sale_items",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "collection_id_snapshot",
                table: "sale_items",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "collection_name_snapshot",
                table: "sale_items",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_sale_items_tenant_id",
                table: "sale_items",
                columns: new[] { "tenant_id", "id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_sale_items_tenant_brand_snapshot",
                table: "sale_items",
                columns: new[] { "tenant_id", "brand_id_snapshot" });

            migrationBuilder.CreateIndex(
                name: "ix_sale_items_tenant_model_snapshot",
                table: "sale_items",
                columns: new[] { "tenant_id", "model_id_snapshot" });

            migrationBuilder.CreateIndex(
                name: "ix_sale_items_tenant_taxonomy_snapshot",
                table: "sale_items",
                columns: new[] { "tenant_id", "taxonomy_node_id_snapshot" });

            migrationBuilder.CreateTable(
                name: "sale_item_attribute_snapshots",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sale_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    attribute_type = table.Column<string>(type: "text", nullable: false),
                    attribute_id = table.Column<Guid>(type: "uuid", nullable: false),
                    attribute_name = table.Column<string>(type: "text", nullable: false),
                    captured_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sale_item_attribute_snapshots", x => x.id);
                    table.CheckConstraint("ck_sale_item_attribute_snapshots_type", "attribute_type IN ('FRAME_MATERIAL', 'LENS_TREATMENT')");
                    table.ForeignKey(
                        name: "fk_sale_item_attribute_snapshots_sale_items_sale_item_id",
                        columns: x => new { x.tenant_id, x.sale_item_id },
                        principalTable: "sale_items",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ux_sale_item_attribute_snapshots_unique",
                table: "sale_item_attribute_snapshots",
                columns: new[] { "tenant_id", "sale_item_id", "attribute_type", "attribute_id" },
                unique: true);

            // 8. Seeds Canônicos Iniciais
            migrationBuilder.Sql(@"
DO $$
DECLARE
    t RECORD;
BEGIN
    FOR t IN SELECT id FROM tenants LOOP
        -- Seed Gêneros Canônicos
        INSERT INTO catalog_genders (id, tenant_id, name, code, is_active, version, created_at, updated_at)
        VALUES 
            (gen_random_uuid(), t.id, 'Feminino', 'FEM', true, 1, now(), now()),
            (gen_random_uuid(), t.id, 'Masculino', 'MASC', true, 1, now(), now()),
            (gen_random_uuid(), t.id, 'Unissex', 'UNI', true, 1, now(), now())
        ON CONFLICT DO NOTHING;

        -- Seed Formatos Canônicos
        INSERT INTO frame_shapes (id, tenant_id, name, normalized_name, code, is_active, version, created_at, updated_at)
        VALUES 
            (gen_random_uuid(), t.id, 'Retangular', 'RETANGULAR', 'RET', true, 1, now(), now()),
            (gen_random_uuid(), t.id, 'Redondo', 'REDONDO', 'RED', true, 1, now(), now()),
            (gen_random_uuid(), t.id, 'Quadrado', 'QUADRADO', 'QUA', true, 1, now(), now()),
            (gen_random_uuid(), t.id, 'Aviador', 'AVIADOR', 'AVI', true, 1, now(), now()),
            (gen_random_uuid(), t.id, 'Gatinho', 'GATINHO', 'GAT', true, 1, now(), now()),
            (gen_random_uuid(), t.id, 'Geométrico', 'GEOMETRICO', 'GEO', true, 1, now(), now()),
            (gen_random_uuid(), t.id, 'Oval', 'OVAL', 'OVA', true, 1, now(), now())
        ON CONFLICT DO NOTHING;

        -- Seed Tipos de Montagem
        INSERT INTO frame_mount_types (id, tenant_id, name, normalized_name, code, is_active, version, created_at, updated_at)
        VALUES 
            (gen_random_uuid(), t.id, 'Aro Fechado', 'ARO FECHADO', 'FULL', true, 1, now(), now()),
            (gen_random_uuid(), t.id, 'Meio Aro (Fio de Nylon)', 'MEIO ARO (FIO DE NYLON)', 'SEMI', true, 1, now(), now()),
            (gen_random_uuid(), t.id, 'Três Peças (Balgriff / Parafusado)', 'TRES PECAS (BALGRIFF / PARAFUSADO)', 'RIMLESS', true, 1, now(), now())
        ON CONFLICT DO NOTHING;

        -- Seed Materiais de Armação
        INSERT INTO frame_materials (id, tenant_id, name, normalized_name, code, is_active, version, created_at, updated_at)
        VALUES 
            (gen_random_uuid(), t.id, 'Acetato', 'ACETATO', 'ACE', true, 1, now(), now()),
            (gen_random_uuid(), t.id, 'Metal', 'METAL', 'MET', true, 1, now(), now()),
            (gen_random_uuid(), t.id, 'Titânio', 'TITANIO', 'TIT', true, 1, now(), now()),
            (gen_random_uuid(), t.id, 'Injetado / Grilamid', 'INJETADO / GRILAMID', 'INJ', true, 1, now(), now()),
            (gen_random_uuid(), t.id, 'Madeira', 'MADEIRA', 'MAD', true, 1, now(), now())
        ON CONFLICT DO NOTHING;

        -- Seed Índices de Refração
        INSERT INTO lens_refractive_indexes (id, tenant_id, value, label, sort_order, is_active, version, created_at, updated_at)
        VALUES 
            (gen_random_uuid(), t.id, 1.500, '1.50 (Resina CR-39)', 1, true, 1, now(), now()),
            (gen_random_uuid(), t.id, 1.560, '1.56 (Intermediário)', 2, true, 1, now(), now()),
            (gen_random_uuid(), t.id, 1.590, '1.59 (Policarbonato)', 3, true, 1, now(), now()),
            (gen_random_uuid(), t.id, 1.600, '1.60 (Alto Índice)', 4, true, 1, now(), now()),
            (gen_random_uuid(), t.id, 1.670, '1.67 (Super Alto Índice)', 5, true, 1, now(), now()),
            (gen_random_uuid(), t.id, 1.740, '1.74 (Ultra Alto Índice)', 6, true, 1, now(), now())
        ON CONFLICT DO NOTHING;

        -- Seed Designs de Lentes
        INSERT INTO lens_designs (id, tenant_id, name, normalized_name, code, is_active, version, created_at, updated_at)
        VALUES 
            (gen_random_uuid(), t.id, 'Visão Simples', 'VISAO SIMPLES', 'SV', true, 1, now(), now()),
            (gen_random_uuid(), t.id, 'Multifocal / Progressiva', 'MULTIFOCAL / PROGRESSIVA', 'PAL', true, 1, now(), now()),
            (gen_random_uuid(), t.id, 'Bifocal', 'BIFOCAL', 'BIF', true, 1, now(), now()),
            (gen_random_uuid(), t.id, 'Ocupacional', 'OCUPACIONAL', 'OCU', true, 1, now(), now())
        ON CONFLICT DO NOTHING;

        -- Seed Tratamentos Canônicos
        INSERT INTO lens_treatments (id, tenant_id, name, normalized_name, category, is_active, version, created_at, updated_at)
        VALUES 
            (gen_random_uuid(), t.id, 'Antirreflexo Padrão', 'ANTIRREFLEXO PADRAO', 'ANTI_REFLECTIVE', true, 1, now(), now()),
            (gen_random_uuid(), t.id, 'Filtro Azul (Blue Light)', 'FILTRO AZUL (BLUE LIGHT)', 'BLUE_FILTER', true, 1, now(), now()),
            (gen_random_uuid(), t.id, 'Fotossensível (Transitions)', 'FOTOSSENSIVEL (TRANSITIONS)', 'PHOTOSENSITIVE', true, 1, now(), now()),
            (gen_random_uuid(), t.id, 'Polarizado', 'POLARIZADO', 'POLARIZED', true, 1, now(), now())
        ON CONFLICT DO NOTHING;
    END LOOP;
END $$;
");

            // 9. Backfill Seguro Determinístico (Writes = 0 para AMBIGUOUS / UNMAPPED)
            migrationBuilder.Sql(@"
-- Backfill de Gênero Exato
UPDATE frames f
SET gender_id = g.id
FROM catalog_genders g
WHERE f.tenant_id = g.tenant_id
  AND (
    (UPPER(TRIM(f.gender)) IN ('FEMININO', 'FEM', 'F') AND g.code = 'FEM') OR
    (UPPER(TRIM(f.gender)) IN ('MASCULINO', 'MASC', 'M') AND g.code = 'MASC') OR
    (UPPER(TRIM(f.gender)) IN ('UNISSEX', 'UNI', 'U') AND g.code = 'UNI')
  )
  AND f.gender_id IS NULL;

-- Backfill de Formato Exato
UPDATE frames f
SET shape_id = s.id
FROM frame_shapes s
WHERE f.tenant_id = s.tenant_id
  AND UPPER(TRIM(f.shape)) = s.normalized_name
  AND f.shape_id IS NULL;

-- Backfill de Materiais Exatos / Determinísticos
INSERT INTO frame_material_assignments (id, tenant_id, frame_id, material_id, is_main)
SELECT gen_random_uuid(), f.tenant_id, f.product_id, m.id, true
FROM frames f
JOIN frame_materials m ON m.tenant_id = f.tenant_id AND UPPER(TRIM(f.material)) = m.normalized_name
WHERE NOT EXISTS (
    SELECT 1 FROM frame_material_assignments a 
    WHERE a.tenant_id = f.tenant_id AND a.frame_id = f.product_id AND a.material_id = m.id
);

-- Backfill de Índice de Refração de Lentes Exato
UPDATE lenses l
SET refractive_index_id = idx.id
FROM lens_refractive_indexes idx
WHERE l.tenant_id = idx.tenant_id
  AND l.index IS NOT NULL
  AND ABS(l.index - idx.value) < 0.005
  AND l.refractive_index_id IS NULL;

-- Backfill de Tratamentos booleanos para N:N
INSERT INTO lens_treatment_assignments (id, tenant_id, lens_id, treatment_id)
SELECT gen_random_uuid(), l.tenant_id, l.product_id, t.id
FROM lenses l
JOIN lens_treatments t ON t.tenant_id = l.tenant_id AND t.category = 'ANTI_REFLECTIVE'
WHERE l.anti_reflective = true
ON CONFLICT DO NOTHING;

INSERT INTO lens_treatment_assignments (id, tenant_id, lens_id, treatment_id)
SELECT gen_random_uuid(), l.tenant_id, l.product_id, t.id
FROM lenses l
JOIN lens_treatments t ON t.tenant_id = l.tenant_id AND t.category = 'BLUE_FILTER'
WHERE l.blue_light = true
ON CONFLICT DO NOTHING;

INSERT INTO lens_treatment_assignments (id, tenant_id, lens_id, treatment_id)
SELECT gen_random_uuid(), l.tenant_id, l.product_id, t.id
FROM lenses l
JOIN lens_treatments t ON t.tenant_id = l.tenant_id AND t.category = 'PHOTOSENSITIVE'
WHERE l.photosensitive = true
ON CONFLICT DO NOTHING;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_product_category_invariants ON product_categories; DROP FUNCTION IF EXISTS trg_fn_enforce_product_category_invariants;");
            
            // Reverter FKs e colunas adicionadas a tabelas existentes
            migrationBuilder.DropForeignKey(name: "fk_products_product_models_model_id", table: "products");
            migrationBuilder.DropIndex(name: "ix_products_model_id", table: "products");
            migrationBuilder.DropIndex(name: "ux_products_tenant_id", table: "products");
            migrationBuilder.DropColumn(name: "model_id", table: "products");

            migrationBuilder.DropForeignKey(name: "fk_frames_frame_shapes_shape_id", table: "frames");
            migrationBuilder.DropForeignKey(name: "fk_frames_catalog_genders_gender_id", table: "frames");
            migrationBuilder.DropForeignKey(name: "fk_frames_frame_mount_types_mount_type_id", table: "frames");
            migrationBuilder.DropForeignKey(name: "fk_frames_catalog_colors_primary_color_id", table: "frames");
            migrationBuilder.DropColumn(name: "shape_id", table: "frames");
            migrationBuilder.DropColumn(name: "gender_id", table: "frames");
            migrationBuilder.DropColumn(name: "mount_type_id", table: "frames");
            migrationBuilder.DropColumn(name: "primary_color_id", table: "frames");

            migrationBuilder.DropForeignKey(name: "fk_lenses_lens_manufacturers_manufacturer_id", table: "lenses");
            migrationBuilder.DropForeignKey(name: "fk_lenses_lens_lines_line_id", table: "lenses");
            migrationBuilder.DropForeignKey(name: "fk_lenses_lens_designs_design_id", table: "lenses");
            migrationBuilder.DropForeignKey(name: "fk_lenses_lens_materials_material_id", table: "lenses");
            migrationBuilder.DropForeignKey(name: "fk_lenses_lens_refractive_indexes_refractive_index_id", table: "lenses");
            migrationBuilder.DropColumn(name: "manufacturer_id", table: "lenses");
            migrationBuilder.DropColumn(name: "line_id", table: "lenses");
            migrationBuilder.DropColumn(name: "design_id", table: "lenses");
            migrationBuilder.DropColumn(name: "material_id", table: "lenses");
            migrationBuilder.DropColumn(name: "refractive_index_id", table: "lenses");

            // Drop child tables first
            migrationBuilder.DropTable(name: "sale_item_attribute_snapshots");
            migrationBuilder.DropTable(name: "lens_treatment_assignments");
            migrationBuilder.DropTable(name: "frame_material_assignments");

            // Drop columns and indexes on sale_items
            migrationBuilder.DropIndex(name: "ux_sale_items_tenant_id", table: "sale_items");
            migrationBuilder.DropIndex(name: "ix_sale_items_tenant_brand_snapshot", table: "sale_items");
            migrationBuilder.DropIndex(name: "ix_sale_items_tenant_model_snapshot", table: "sale_items");
            migrationBuilder.DropIndex(name: "ix_sale_items_tenant_taxonomy_snapshot", table: "sale_items");
            migrationBuilder.DropColumn(name: "brand_id_snapshot", table: "sale_items");
            migrationBuilder.DropColumn(name: "brand_name_snapshot", table: "sale_items");
            migrationBuilder.DropColumn(name: "model_id_snapshot", table: "sale_items");
            migrationBuilder.DropColumn(name: "model_code_snapshot", table: "sale_items");
            migrationBuilder.DropColumn(name: "taxonomy_node_id_snapshot", table: "sale_items");
            migrationBuilder.DropColumn(name: "taxonomy_path_snapshot", table: "sale_items");
            migrationBuilder.DropColumn(name: "color_id_snapshot", table: "sale_items");
            migrationBuilder.DropColumn(name: "color_name_snapshot", table: "sale_items");
            migrationBuilder.DropColumn(name: "shape_id_snapshot", table: "sale_items");
            migrationBuilder.DropColumn(name: "shape_name_snapshot", table: "sale_items");
            migrationBuilder.DropColumn(name: "gender_id_snapshot", table: "sale_items");
            migrationBuilder.DropColumn(name: "gender_name_snapshot", table: "sale_items");
            migrationBuilder.DropColumn(name: "collection_id_snapshot", table: "sale_items");
            migrationBuilder.DropColumn(name: "collection_name_snapshot", table: "sale_items");

            migrationBuilder.DropTable(name: "product_models");
            migrationBuilder.DropTable(name: "frame_materials");
            migrationBuilder.DropTable(name: "catalog_colors");
            migrationBuilder.DropTable(name: "frame_shapes");
            migrationBuilder.DropTable(name: "catalog_genders");
            migrationBuilder.DropTable(name: "frame_mount_types");
            migrationBuilder.DropTable(name: "lens_lines");
            migrationBuilder.DropTable(name: "lens_designs");
            migrationBuilder.DropTable(name: "lens_materials");
            migrationBuilder.DropTable(name: "lens_refractive_indexes");
            migrationBuilder.DropTable(name: "lens_treatments");
            migrationBuilder.DropTable(name: "lens_manufacturers");

            // Reverter colunas e índices adicionados a product_brands e product_categories
            migrationBuilder.DropIndex(name: "ux_product_brands_tenant_id", table: "product_brands");
            migrationBuilder.DropIndex(name: "ux_product_brands_tenant_normalized_name", table: "product_brands");
            migrationBuilder.DropColumn(name: "code", table: "product_brands");
            migrationBuilder.DropColumn(name: "normalized_name", table: "product_brands");
            migrationBuilder.DropColumn(name: "is_active", table: "product_brands");
            migrationBuilder.DropColumn(name: "version", table: "product_brands");

            migrationBuilder.DropIndex(name: "ux_product_categories_tenant_id", table: "product_categories");
            migrationBuilder.DropIndex(name: "ux_product_categories_root_normalized_name", table: "product_categories");
            migrationBuilder.DropIndex(name: "ux_product_categories_child_normalized_name", table: "product_categories");
            migrationBuilder.DropColumn(name: "code", table: "product_categories");
            migrationBuilder.DropColumn(name: "node_type", table: "product_categories");
            migrationBuilder.DropColumn(name: "normalized_name", table: "product_categories");
            migrationBuilder.DropColumn(name: "sort_order", table: "product_categories");
            migrationBuilder.DropColumn(name: "is_active", table: "product_categories");
            migrationBuilder.DropColumn(name: "version", table: "product_categories");
        }
    }
}
