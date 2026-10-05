START TRANSACTION;
ALTER TABLE product_brands ADD code text;

ALTER TABLE product_brands ADD normalized_name text NOT NULL DEFAULT '';

ALTER TABLE product_brands ADD is_active boolean NOT NULL DEFAULT TRUE;

ALTER TABLE product_brands ADD version integer NOT NULL DEFAULT 1;

UPDATE product_brands SET normalized_name = UPPER(REGEXP_REPLACE(TRIM(name), '\s+', ' ', 'g')) WHERE normalized_name = '' OR normalized_name IS NULL;

CREATE UNIQUE INDEX ux_product_brands_tenant_id ON product_brands (tenant_id, id);

CREATE UNIQUE INDEX ux_product_brands_tenant_normalized_name ON product_brands (tenant_id, normalized_name) WHERE "deleted_at" IS NULL;

CREATE TABLE product_models (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    brand_id uuid NOT NULL,
    name text NOT NULL,
    code text NOT NULL,
    normalized_code text NOT NULL DEFAULT '',
    description text,
    is_active boolean NOT NULL DEFAULT TRUE,
    version integer NOT NULL DEFAULT 1,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT pk_product_models PRIMARY KEY (id),
    CONSTRAINT fk_product_models_product_brands_brand_id FOREIGN KEY (tenant_id, brand_id) REFERENCES product_brands (tenant_id, id) ON DELETE RESTRICT
);

CREATE UNIQUE INDEX ux_product_models_tenant_id ON product_models (tenant_id, id);

CREATE UNIQUE INDEX ux_product_models_tenant_brand_code ON product_models (tenant_id, brand_id, normalized_code) WHERE "deleted_at" IS NULL;

ALTER TABLE product_categories ADD code text;

ALTER TABLE product_categories ADD node_type text NOT NULL DEFAULT 'CATEGORY';

ALTER TABLE product_categories ADD normalized_name text NOT NULL DEFAULT '';

ALTER TABLE product_categories ADD sort_order integer NOT NULL DEFAULT 0;

ALTER TABLE product_categories ADD is_active boolean NOT NULL DEFAULT TRUE;

ALTER TABLE product_categories ADD version integer NOT NULL DEFAULT 1;

UPDATE product_categories SET normalized_name = UPPER(REGEXP_REPLACE(TRIM(name), '\s+', ' ', 'g')) WHERE normalized_name = '' OR normalized_name IS NULL;

CREATE UNIQUE INDEX ux_product_categories_tenant_id ON product_categories (tenant_id, id);

CREATE UNIQUE INDEX ux_product_categories_root_normalized_name ON product_categories (tenant_id, normalized_name) WHERE "parent_id" IS NULL AND "deleted_at" IS NULL;

CREATE UNIQUE INDEX ux_product_categories_child_normalized_name ON product_categories (tenant_id, parent_id, normalized_name) WHERE "parent_id" IS NOT NULL AND "deleted_at" IS NULL;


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


ALTER TABLE products ADD model_id uuid;

CREATE UNIQUE INDEX ux_products_tenant_id ON products (tenant_id, id);

CREATE INDEX ix_products_model_id ON products (model_id);

ALTER TABLE products ADD CONSTRAINT fk_products_product_models_model_id FOREIGN KEY (model_id) REFERENCES product_models (id) ON DELETE RESTRICT;

CREATE TABLE frame_materials (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    name text NOT NULL,
    normalized_name text NOT NULL DEFAULT '',
    code text,
    is_active boolean NOT NULL DEFAULT TRUE,
    version integer NOT NULL DEFAULT 1,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT pk_frame_materials PRIMARY KEY (id)
);

CREATE UNIQUE INDEX ux_frame_materials_tenant_id ON frame_materials (tenant_id, id);

CREATE UNIQUE INDEX ux_frame_materials_tenant_name ON frame_materials (tenant_id, normalized_name) WHERE "deleted_at" IS NULL;

CREATE TABLE catalog_colors (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    name text NOT NULL,
    normalized_name text NOT NULL DEFAULT '',
    hex_code text,
    is_active boolean NOT NULL DEFAULT TRUE,
    version integer NOT NULL DEFAULT 1,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT pk_catalog_colors PRIMARY KEY (id)
);

CREATE UNIQUE INDEX ux_catalog_colors_tenant_id ON catalog_colors (tenant_id, id);

CREATE UNIQUE INDEX ux_catalog_colors_tenant_name ON catalog_colors (tenant_id, normalized_name) WHERE "deleted_at" IS NULL;

CREATE TABLE frame_shapes (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    name text NOT NULL,
    normalized_name text NOT NULL DEFAULT '',
    code text,
    is_active boolean NOT NULL DEFAULT TRUE,
    version integer NOT NULL DEFAULT 1,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT pk_frame_shapes PRIMARY KEY (id)
);

CREATE UNIQUE INDEX ux_frame_shapes_tenant_id ON frame_shapes (tenant_id, id);

CREATE UNIQUE INDEX ux_frame_shapes_tenant_name ON frame_shapes (tenant_id, normalized_name) WHERE "deleted_at" IS NULL;

CREATE TABLE catalog_genders (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    name text NOT NULL,
    code text NOT NULL,
    is_active boolean NOT NULL DEFAULT TRUE,
    version integer NOT NULL DEFAULT 1,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT pk_catalog_genders PRIMARY KEY (id)
);

CREATE UNIQUE INDEX ux_catalog_genders_tenant_id ON catalog_genders (tenant_id, id);

CREATE UNIQUE INDEX ux_catalog_genders_tenant_code ON catalog_genders (tenant_id, code) WHERE "deleted_at" IS NULL;

CREATE TABLE frame_mount_types (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    name text NOT NULL,
    normalized_name text NOT NULL DEFAULT '',
    code text,
    is_active boolean NOT NULL DEFAULT TRUE,
    version integer NOT NULL DEFAULT 1,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT pk_frame_mount_types PRIMARY KEY (id)
);

CREATE UNIQUE INDEX ux_frame_mount_types_tenant_id ON frame_mount_types (tenant_id, id);

CREATE UNIQUE INDEX ux_frame_mount_types_tenant_name ON frame_mount_types (tenant_id, normalized_name) WHERE "deleted_at" IS NULL;

ALTER TABLE frames ADD shape_id uuid;

ALTER TABLE frames ADD gender_id uuid;

ALTER TABLE frames ADD mount_type_id uuid;

ALTER TABLE frames ADD primary_color_id uuid;

ALTER TABLE frames ADD CONSTRAINT fk_frames_frame_shapes_shape_id FOREIGN KEY (shape_id) REFERENCES frame_shapes (id) ON DELETE RESTRICT;

ALTER TABLE frames ADD CONSTRAINT fk_frames_catalog_genders_gender_id FOREIGN KEY (gender_id) REFERENCES catalog_genders (id) ON DELETE RESTRICT;

ALTER TABLE frames ADD CONSTRAINT fk_frames_frame_mount_types_mount_type_id FOREIGN KEY (mount_type_id) REFERENCES frame_mount_types (id) ON DELETE RESTRICT;

ALTER TABLE frames ADD CONSTRAINT fk_frames_catalog_colors_primary_color_id FOREIGN KEY (primary_color_id) REFERENCES catalog_colors (id) ON DELETE RESTRICT;

CREATE TABLE frame_material_assignments (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    frame_id uuid NOT NULL,
    material_id uuid NOT NULL,
    is_main boolean NOT NULL DEFAULT TRUE,
    CONSTRAINT pk_frame_material_assignments PRIMARY KEY (id),
    CONSTRAINT fk_frame_material_assignments_frames_frame_id FOREIGN KEY (frame_id) REFERENCES frames (product_id) ON DELETE CASCADE,
    CONSTRAINT fk_frame_material_assignments_frame_materials_material_id FOREIGN KEY (tenant_id, material_id) REFERENCES frame_materials (tenant_id, id) ON DELETE RESTRICT
);

CREATE UNIQUE INDEX ux_frame_material_assignments_unique ON frame_material_assignments (tenant_id, frame_id, material_id);

CREATE TABLE lens_manufacturers (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    name text NOT NULL,
    normalized_name text NOT NULL DEFAULT '',
    code text,
    is_active boolean NOT NULL DEFAULT TRUE,
    version integer NOT NULL DEFAULT 1,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT pk_lens_manufacturers PRIMARY KEY (id)
);

CREATE UNIQUE INDEX ux_lens_manufacturers_tenant_id ON lens_manufacturers (tenant_id, id);

CREATE UNIQUE INDEX ux_lens_manufacturers_tenant_name ON lens_manufacturers (tenant_id, normalized_name) WHERE "deleted_at" IS NULL;

CREATE TABLE lens_lines (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    manufacturer_id uuid NOT NULL,
    name text NOT NULL,
    normalized_name text NOT NULL DEFAULT '',
    code text,
    is_active boolean NOT NULL DEFAULT TRUE,
    version integer NOT NULL DEFAULT 1,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT pk_lens_lines PRIMARY KEY (id),
    CONSTRAINT fk_lens_lines_lens_manufacturers_manufacturer_id FOREIGN KEY (tenant_id, manufacturer_id) REFERENCES lens_manufacturers (tenant_id, id) ON DELETE RESTRICT
);

CREATE UNIQUE INDEX ux_lens_lines_tenant_id ON lens_lines (tenant_id, id);

CREATE UNIQUE INDEX ux_lens_lines_tenant_mfg_name ON lens_lines (tenant_id, manufacturer_id, normalized_name) WHERE "deleted_at" IS NULL;

CREATE TABLE lens_designs (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    name text NOT NULL,
    normalized_name text NOT NULL DEFAULT '',
    code text,
    is_active boolean NOT NULL DEFAULT TRUE,
    version integer NOT NULL DEFAULT 1,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT pk_lens_designs PRIMARY KEY (id)
);

CREATE UNIQUE INDEX ux_lens_designs_tenant_id ON lens_designs (tenant_id, id);

CREATE UNIQUE INDEX ux_lens_designs_tenant_name ON lens_designs (tenant_id, normalized_name) WHERE "deleted_at" IS NULL;

CREATE TABLE lens_materials (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    name text NOT NULL,
    normalized_name text NOT NULL DEFAULT '',
    default_index numeric(5,3),
    abbe_value numeric(5,2),
    is_active boolean NOT NULL DEFAULT TRUE,
    version integer NOT NULL DEFAULT 1,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT pk_lens_materials PRIMARY KEY (id)
);

CREATE UNIQUE INDEX ux_lens_materials_tenant_id ON lens_materials (tenant_id, id);

CREATE UNIQUE INDEX ux_lens_materials_tenant_name ON lens_materials (tenant_id, normalized_name) WHERE "deleted_at" IS NULL;

CREATE TABLE lens_refractive_indexes (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    value numeric(5,3) NOT NULL,
    label text NOT NULL,
    sort_order integer NOT NULL DEFAULT 0,
    is_active boolean NOT NULL DEFAULT TRUE,
    version integer NOT NULL DEFAULT 1,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT pk_lens_refractive_indexes PRIMARY KEY (id)
);

CREATE UNIQUE INDEX ux_lens_refractive_indexes_tenant_id ON lens_refractive_indexes (tenant_id, id);

CREATE UNIQUE INDEX ux_lens_refractive_indexes_tenant_value ON lens_refractive_indexes (tenant_id, value) WHERE "deleted_at" IS NULL;

CREATE TABLE lens_treatments (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    name text NOT NULL,
    normalized_name text NOT NULL DEFAULT '',
    category text NOT NULL DEFAULT 'ANTI_REFLECTIVE',
    is_active boolean NOT NULL DEFAULT TRUE,
    version integer NOT NULL DEFAULT 1,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    created_by uuid,
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_by uuid,
    deleted_at timestamp with time zone,
    CONSTRAINT pk_lens_treatments PRIMARY KEY (id),
    CONSTRAINT ck_lens_treatments_category CHECK (category IN ('ANTI_REFLECTIVE', 'BLUE_FILTER', 'PHOTOSENSITIVE', 'POLARIZED', 'UV_PROTECTION', 'TINTING'))
);

CREATE UNIQUE INDEX ux_lens_treatments_tenant_id ON lens_treatments (tenant_id, id);

CREATE UNIQUE INDEX ux_lens_treatments_tenant_name ON lens_treatments (tenant_id, normalized_name) WHERE "deleted_at" IS NULL;

ALTER TABLE lenses ADD manufacturer_id uuid;

ALTER TABLE lenses ADD line_id uuid;

ALTER TABLE lenses ADD design_id uuid;

ALTER TABLE lenses ADD material_id uuid;

ALTER TABLE lenses ADD refractive_index_id uuid;

ALTER TABLE lenses ADD CONSTRAINT fk_lenses_lens_manufacturers_manufacturer_id FOREIGN KEY (manufacturer_id) REFERENCES lens_manufacturers (id) ON DELETE RESTRICT;

ALTER TABLE lenses ADD CONSTRAINT fk_lenses_lens_lines_line_id FOREIGN KEY (line_id) REFERENCES lens_lines (id) ON DELETE RESTRICT;

ALTER TABLE lenses ADD CONSTRAINT fk_lenses_lens_designs_design_id FOREIGN KEY (design_id) REFERENCES lens_designs (id) ON DELETE RESTRICT;

ALTER TABLE lenses ADD CONSTRAINT fk_lenses_lens_materials_material_id FOREIGN KEY (material_id) REFERENCES lens_materials (id) ON DELETE RESTRICT;

ALTER TABLE lenses ADD CONSTRAINT fk_lenses_lens_refractive_indexes_refractive_index_id FOREIGN KEY (refractive_index_id) REFERENCES lens_refractive_indexes (id) ON DELETE RESTRICT;

CREATE TABLE lens_treatment_assignments (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    lens_id uuid NOT NULL,
    treatment_id uuid NOT NULL,
    CONSTRAINT pk_lens_treatment_assignments PRIMARY KEY (id),
    CONSTRAINT fk_lens_treatment_assignments_lenses_lens_id FOREIGN KEY (lens_id) REFERENCES lenses (product_id) ON DELETE CASCADE,
    CONSTRAINT fk_lens_treatment_assignments_lens_treatments_treatment_id FOREIGN KEY (tenant_id, treatment_id) REFERENCES lens_treatments (tenant_id, id) ON DELETE RESTRICT
);

CREATE UNIQUE INDEX ux_lens_treatment_assignments_unique ON lens_treatment_assignments (tenant_id, lens_id, treatment_id);

ALTER TABLE sale_items ADD brand_id_snapshot uuid;

ALTER TABLE sale_items ADD brand_name_snapshot text;

ALTER TABLE sale_items ADD model_id_snapshot uuid;

ALTER TABLE sale_items ADD model_code_snapshot text;

ALTER TABLE sale_items ADD taxonomy_node_id_snapshot uuid;

ALTER TABLE sale_items ADD taxonomy_path_snapshot text;

ALTER TABLE sale_items ADD color_id_snapshot uuid;

ALTER TABLE sale_items ADD color_name_snapshot text;

ALTER TABLE sale_items ADD shape_id_snapshot uuid;

ALTER TABLE sale_items ADD shape_name_snapshot text;

ALTER TABLE sale_items ADD gender_id_snapshot uuid;

ALTER TABLE sale_items ADD gender_name_snapshot text;

ALTER TABLE sale_items ADD collection_id_snapshot uuid;

ALTER TABLE sale_items ADD collection_name_snapshot text;

CREATE UNIQUE INDEX ux_sale_items_tenant_id ON sale_items (tenant_id, id);

CREATE INDEX ix_sale_items_tenant_brand_snapshot ON sale_items (tenant_id, brand_id_snapshot);

CREATE INDEX ix_sale_items_tenant_model_snapshot ON sale_items (tenant_id, model_id_snapshot);

CREATE INDEX ix_sale_items_tenant_taxonomy_snapshot ON sale_items (tenant_id, taxonomy_node_id_snapshot);

CREATE TABLE sale_item_attribute_snapshots (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    tenant_id uuid NOT NULL,
    sale_item_id uuid NOT NULL,
    attribute_type text NOT NULL,
    attribute_id uuid NOT NULL,
    attribute_name text NOT NULL,
    captured_at timestamp with time zone NOT NULL DEFAULT (now()),
    CONSTRAINT pk_sale_item_attribute_snapshots PRIMARY KEY (id),
    CONSTRAINT ck_sale_item_attribute_snapshots_type CHECK (attribute_type IN ('FRAME_MATERIAL', 'LENS_TREATMENT')),
    CONSTRAINT fk_sale_item_attribute_snapshots_sale_items_sale_item_id FOREIGN KEY (tenant_id, sale_item_id) REFERENCES sale_items (tenant_id, id) ON DELETE RESTRICT
);

CREATE UNIQUE INDEX ux_sale_item_attribute_snapshots_unique ON sale_item_attribute_snapshots (tenant_id, sale_item_id, attribute_type, attribute_id);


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


INSERT INTO __ef_migrations_history ("MigrationId", "ProductVersion")
VALUES ('20260924173323_ProductEnterpriseEvolution', '10.0.4');

COMMIT;

