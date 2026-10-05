# SPRINT 3.0 - DOMAIN MODEL

Este documento apresenta a modelagem de entidades detalhada, incluindo a divisão entre as Sprints 3.0A (Cadastros e Receitas) e 3.0B (Entrada XML e Compras).

---

## 1. Diagrama de Relacionamentos (Sprint 3.0A)

```mermaid
classDiagram
    class Product {
        Guid Id
        string Sku
        string Name
        string ProductType
        decimal Price
        decimal Cost
    }
    class Frame {
        Guid ProductId
        string Model
        string Color
        string Material
        string Gender
        string Shape
        int Bridge
        int Temple
        int EyeSize
        string ManufacturerCode
        string InternalCode
    }
    class Lens {
        Guid ProductId
        string Manufacturer
        string Line
        string LensType
        decimal Index
        string Material
        bool BlueLight
        bool Photosensitive
        bool Polarized
        bool AntiReflective
        int WarrantyMonths
    }
    class Prescription {
        Guid Id
        Guid CustomerId
        Guid DoctorId
        DateTime ExamDate
        DateTime ExpiryDate
        decimal OdSpherical
        decimal OdCylinder
        decimal OdAxis
        decimal OdAddition
        decimal OdPrism
        decimal OeSpherical
        decimal OeCylinder
        decimal OeAxis
        decimal OeAddition
        decimal OePrism
        decimal DnpOd
        decimal DnpOe
        decimal HeightOd
        decimal HeightOe
    }
    class OpticalWorkOrder {
        Guid Id
        Guid? SaleId
        Guid PrescriptionId
        Guid CustomerId
        string Status
        DateTime CreatedAt
    }
    class OpticalWorkOrderItem {
        Guid Id
        Guid OpticalWorkOrderId
        Guid? ProductId
        string Description
        decimal Quantity
        decimal UnitPrice
        string ItemType
    }
    class OpticalWorkOrderStatusHistory {
        Guid Id
        Guid OpticalWorkOrderId
        string PreviousStatus
        string NewStatus
        Guid ChangedBy
        DateTime ChangedAt
        string Reason
        string Notes
    }
    class Supplier {
        Guid Id
        string Name
        string Document
        string StateRegistration
        string Phone
        string Email
        string Address
        string ContactName
        string SupplierType
        bool Active
    }
    class Laboratory {
        Guid Id
        string Name
        string Document
        string Phone
        string Whatsapp
        string Email
        string Address
        string City
        string State
        string ContactName
        int DefaultDeadlineDays
        bool Active
    }

    Product --> Frame : 1-to-1 extension (optional)
    Product --> Lens : 1-to-1 extension (optional)
    Customer --> Prescription : owns
    Doctor --> Prescription : prescribes
    Prescription --> OpticalWorkOrder : references
    OpticalWorkOrder --> OpticalWorkOrderItem : contains
    OpticalWorkOrder --> OpticalWorkOrderStatusHistory : logs status transitions
```

---

## 2. Estrutura de Tabelas (Sprint 3.0A)

### Modificações em Tabelas Existentes

#### Tabela `products`
- Adição da coluna `product_type` (VARCHAR(50), Not Null). Valores válidos:
  - `frame` (Armação)
  - `lens` (Lente)
  - `contact_lens` (Lente de Contato)
  - `accessory` (Acessório)
  - `service` (Serviço)
  - `assembled_glasses` (Óculos Montado)

### Novas Tabelas

#### Tabela `frames` (Armações - Extensão 1:1 de `products`)
- `product_id` (UUID, Primary Key, Foreign Key to `products.id`)
- `model` (VARCHAR(150), Not Null)
- `color` (VARCHAR(100))
- `material` (VARCHAR(100))
- `gender` (VARCHAR(50))
- `shape` (VARCHAR(100))
- `bridge` (INT) - Ponte em mm
- `temple` (INT) - Haste em mm
- `eye_size` (INT) - Aro em mm
- `manufacturer_code` (VARCHAR(100))
- `internal_code` (VARCHAR(100))
- **Campos do `AuditableEntity`**: `tenant_id`, `branch_id`, `created_at`, `created_by`, `updated_at`, `updated_by`, `deleted_at`.

#### Tabela `lenses` (Lentes - Extensão 1:1 de `products`)
- `product_id` (UUID, Primary Key, Foreign Key to `products.id`)
- `manufacturer` (VARCHAR(150), Not Null)
- `line` (VARCHAR(150))
- `lens_type` (VARCHAR(100)) - monofocal, bifocal, multifocal, etc.
- `index` (NUMERIC(5,2)) - Índice de refração (ex: 1.56, 1.67, 1.74)
- `material` (VARCHAR(100))
- `blue_light` (BOOLEAN, Default False)
- `photosensitive` (BOOLEAN, Default False)
- `polarized` (BOOLEAN, Default False)
- `anti_reflective` (BOOLEAN, Default False)
- `warranty_months` (INT)
- **Campos do `AuditableEntity`**: `tenant_id`, `branch_id`, `created_at`, `created_by`, `updated_at`, `updated_by`, `deleted_at`.

#### Tabela `suppliers` (Fornecedores - Expandida)
- `id` (UUID, Primary Key)
- `name` (VARCHAR(150), Not Null)
- `document` (VARCHAR(20))
- `state_registration` (VARCHAR(30))
- `phone` (VARCHAR(20))
- `email` (VARCHAR(100))
- `address` (VARCHAR(250))
- `contact_name` (VARCHAR(100))
- `supplier_type` (VARCHAR(50))
- `active` (BOOLEAN, Default True)
- **Campos do `AuditableEntity`**: `tenant_id`, `branch_id`, `created_at`, `created_by`, `updated_at`, `updated_by`, `deleted_at`.

#### Tabela `laboratories` (Laboratórios - Expandida)
- `id` (UUID, Primary Key)
- `name` (VARCHAR(150), Not Null)
- `document` (VARCHAR(20))
- `phone` (VARCHAR(20))
- `whatsapp` (VARCHAR(20))
- `email` (VARCHAR(100))
- `address` (VARCHAR(250))
- `city` (VARCHAR(100))
- `state` (VARCHAR(2))
- `contact_name` (VARCHAR(100))
- `default_deadline_days` (INT, Default 5)
- `active` (BOOLEAN, Default True)
- **Campos do `AuditableEntity`**: `tenant_id`, `branch_id`, `created_at`, `created_by`, `updated_at`, `updated_by`, `deleted_at`.

#### Tabela `prescriptions` (Receitas)
- `id` (UUID, Primary Key)
- `customer_id` (UUID, Foreign Key to `customers.id`, Not Null)
- `doctor_id` (UUID, Foreign Key to `doctors.id`, Not Null)
- `exam_date` (TIMESTAMPTZ, Not Null)
- `expiry_date` (TIMESTAMPTZ)
- `od_spherical` (NUMERIC(5,2))
- `od_cylinder` (NUMERIC(5,2))
- `od_axis` (INT)
- `od_addition` (NUMERIC(5,2))
- `od_prism` (NUMERIC(5,2))
- `oe_spherical` (NUMERIC(5,2))
- `oe_cylinder` (NUMERIC(5,2))
- `oe_axis` (INT)
- `oe_addition` (NUMERIC(5,2))
- `oe_prism` (NUMERIC(5,2))
- `dnp_od` (NUMERIC(4,1))
- `dnp_oe` (NUMERIC(4,1))
- `height_od` (NUMERIC(4,1))
- `height_oe` (NUMERIC(4,1))
- `notes` (TEXT)
- **Campos do `AuditableEntity`**: `tenant_id`, `branch_id`, `created_at`, `created_by`, `updated_at`, `updated_by`, `deleted_at`.

##### Regras de Validação de Receita:
- **Esférico**: -30.00 até +30.00
- **Cilíndrico**: -10.00 até +10.00
- **Eixo**: 0 até 180 graus
- **Adição**: 0 até +5.00
- **DNP**: 20 até 45 mm por olho
- **Altura**: 5 até 45 mm

#### Tabela `optical_work_orders` (Ordem de Serviço Base)
- `id` (UUID, Primary Key)
- `sale_id` (UUID, Nullable, Foreign Key to `sales.id`)
- `prescription_id` (UUID, Foreign Key to `prescriptions.id`, Not Null)
- `customer_id` (UUID, Foreign Key to `customers.id`, Not Null)
- `status` (VARCHAR(50), Not Null, Default 'draft') - `draft` nesta fase inicial.
- `notes` (TEXT)
- **Campos do `AuditableEntity`**: `tenant_id`, `branch_id`, `created_at`, `created_by`, `updated_at`, `updated_by`, `deleted_at`.

#### Tabela `optical_work_order_items`
- `id` (UUID, Primary Key)
- `optical_work_order_id` (UUID, Foreign Key to `optical_work_orders.id`, Not Null)
- `product_id` (UUID, Nullable, Foreign Key to `products.id`)
- `description` (VARCHAR(150), Not Null)
- `quantity` (NUMERIC(18,4), Not Null)
- `unit_price` (NUMERIC(18,2), Not Null)
- `item_type` (VARCHAR(50), Not Null) - `frame`, `lens`, `treatment`, `service`, `other`
- **Campos do `AuditableEntity`**: `tenant_id`, `branch_id`, `created_at`, `created_by`, `updated_at`, `updated_by`, `deleted_at`.

#### Tabela `optical_work_order_status_history`
- `id` (UUID, Primary Key)
- `tenant_id` (UUID, Not Null)
- `branch_id` (UUID, Not Null)
- `optical_work_order_id` (UUID, Foreign Key to `optical_work_orders.id`, Not Null)
- `previous_status` (VARCHAR(50))
- `new_status` (VARCHAR(50), Not Null)
- `changed_by` (UUID, Not Null)
- `changed_at` (TIMESTAMPTZ, Not Null)
- `reason` (VARCHAR(250))
- `notes` (TEXT)

---

## 3. Estrutura de Tabelas (Sprint 3.0B - Futura)

As tabelas de compra e recebimento de mercadorias serão introduzidas apenas na Sprint 3.0B:
- `purchase_orders`
- `purchase_order_items`
- `supplier_invoices`
