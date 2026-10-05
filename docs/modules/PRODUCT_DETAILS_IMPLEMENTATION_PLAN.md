# Implementation Plan (Homologado): Evolução Enterprise — Cadastro de Produtos (Detalhes)

> **Módulo Alvo:** `Cadastro > Produtos > Detalhes` (`/cadastros/produtos/[id]`)  
> **Status:** GATE ARQUITETURAL FINAL: APROVADO PARA IMPLEMENTAÇÃO  
> **Listagem de Produtos:** Intocada e Preservada (`/cadastros/produtos/page.tsx`).  
> **Data de Homologação:** 24/09/2026  

---

## 1. Fechamento dos 5 Pontos do Gate Arquitetural

### 1.1 OCC Canônico Confirmado + Evidência
- **Padrão Canônico do ERP:** Conforme registrado no Knowledge Item [`occ_configuration.md`](file:///C:/Users/HB%20Studio%20Dev/.gemini/antigravity-ide/knowledge/ef_core_occ_test_isolation/artifacts/occ_configuration.md) e implementado nas entidades canônicas do sistema ([`OpticalServiceOrder.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/OpticalServiceOrder.cs), [`PurchaseOrder.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/PurchaseOrder.cs), [`StockReservation.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/StockReservation.cs), [`FinancialReceivable.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/FinancialReceivable.cs)):
  - O controle de concorrência utiliza uma propriedade inteira `public int Version { get; set; } = 1;` com mapeamento explícito `builder.Property(x => x.Version).IsConcurrencyToken();`.
- **Decisão no Produto:**
  - Adicionar `public int Version { get; set; } = 1;` na entidade [`Product.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/Product.cs).
  - Mapear `builder.Property(x => x.Version).IsConcurrencyToken();` em [`ProductConfiguration.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Infrastructure/Persistence/Configurations/ProductConfiguration.cs).
  - Em cada comando de atualização (PUT), o cliente envia `version`. O backend compara, incrementa `product.Version++` antes de `SaveChangesAsync()`, capturando `DbUpdateConcurrencyException` e respondendo com `HTTP 409 Conflict`.
  - `UpdatedAt` é mantido estritamente para auditoria temporal, sem sobrecarga de concorrência.

---

### 1.2 `product_type` Confirmado + Valores Reais Auditados
- **Evidência no Código:** No arquivo [`AppDbContext.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Infrastructure/Persistence/AppDbContext.cs) (linha 475), já existe a Check Constraint física do banco:
  ```csharp
  entity.ToTable(t => t.HasCheckConstraint("CK_Product_ProductType", 
      "product_type IN ('frame', 'lens', 'contact_lens', 'accessory', 'service', 'assembled_glasses')"));
  ```
- **Valores Existentes e Homologados no Domínio:**
  1. `frame` $\rightarrow$ Armação de Grau / Solar (renderiza especificações ópticas com ilustração técnica vetorial SVG $A, B, DBL, ED, Haste$).
  2. `lens` $\rightarrow$ Lente Oftálmica (renderiza especificações técnicas de lentes: Fabricante, Linha, Tipo, Índice, Tratamentos AR/Blue/Foto/Pola, Garantia).
  3. `contact_lens` $\rightarrow$ Lente de Contato (especificações de curvatura, diâmetro, descarte).
  4. `accessory` $\rightarrow$ Acessórios (estojo, flanela, cordão, limpador).
  5. `service` $\rightarrow$ Serviços (montagem, conserto, coloração).
  6. `assembled_glasses` $\rightarrow$ Óculos Montado / Produto Composto.
- **Garantia:** Não há termos especulativos. O discriminador `product_type` já é a coluna canônica do banco.

---

### 1.3 Constraints Finais de Código de Barras / GTIN
- **Invariante 1 (Unicidade Global de Barcode por Tenant):**
  - Índice físico existente em [`ProductBarcodeConfiguration.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Infrastructure/Persistence/Configurations/ProductBarcodeConfiguration.cs):
    ```csharp
    builder.HasIndex(x => new { x.TenantId, x.Barcode })
        .IsUnique()
        .HasDatabaseName("ux_product_barcodes_tenant_barcode")
        .HasFilter("\"deleted_at\" IS NULL");
    ```
- **Invariante 2 (Exatamente Um Código Principal Ativo por Produto):**
  - Novo índice único parcial em banco:
    ```csharp
    builder.HasIndex(x => new { x.TenantId, x.ProductId })
        .IsUnique()
        .HasDatabaseName("ux_product_barcodes_tenant_product_primary")
        .HasFilter("\"is_primary\" = true AND \"deleted_at\" IS NULL");
    ```
- **Validação de Domínio:** `GtinValidator` valida comprimentos (8, 12, 13, 14), zeros à esquerda como `string` e cálculo GS1 do check digit.

---

### 1.4 Origem Real do Lookup NCM (Sem Integração Externa Fictícia)
- **Diagnóstico da Auditoria:** O projeto possui tabela legada `public.ncm` (11.039 linhas no dump de dados), mas ainda não possui microserviço/API externa de catálogo homologada.
- **Regra da Fase Atual:**
  - Validação estrita de formato (máscara 8 dígitos `9003.11.00`), persistência normalizada no `ProductFiscalProfile` e consulta direta à tabela local de NCMs se presente no banco.
  - **NÃO** inventar chamadas REST externas ou providers fictícios.
  - O enriquecimento com tributação dinâmica e lookup avançado fica explicitamente delimitado ao módulo Fiscal.

---

### 1.5 Matriz de Permissões Canônicas por Campo de Custo

Para garantir fail-closed em nível de API e UI, os campos de custo são protegidos pelas chaves canônicas reais de [`Permissions.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Security/Permissions.cs):

| Campo / Métrica | Origem do Dado | PermissionKey Canônica | Comportamento se Sem Permissão |
|---|---|---|---|
| **Custo de Cadastro (`Product.Cost`)** | `products.cost` | `sales.cost.view` | Omitido no DTO (null) / Oculto na UI |
| **Custo Médio de Estoque** | `StockBalance` / Ledger | `stock.cost.view` | Omitido no DTO (null) / Oculto na UI |
| **Custo da Última Compra** | `SupplierInvoiceItem` | `purchases.view` + `sales.cost.view` | Omitido no DTO (null) / Oculto na UI |
| **Custo de Reposição Fornecedor** | `ProductSupplier.LastCost` | `suppliers.view` + `sales.cost.view` | Omitido no DTO (null) / Oculto na UI |
| **Margem de Lucro (%)** | Derivado $\frac{Preço - Custo}{Preço}$ | `sales.cost.view` | **Oculto** (Não calculado sem custo) |
| **Markup (%)** | Derivado $\frac{Preço - Custo}{Custo}$ | `sales.cost.view` | **Oculto** (Não calculado sem custo) |

---

## 2. Contrato Canônico de Medidas de Armação (`Frame`)

| Parâmetro Técnico | Nomenclatura Canônica (DTO/UI/OS) | Campo no Banco (`frames`) | Tipo SQL / EF Core | Nullability | Descrição |
|---|---|---|---|---|---|
| **A (Aro Horizontal)** | `measureA` (Aro / A) | `eye_size` | `numeric(6,2)` | Nullable | Largura horizontal máxima da lente (mm) |
| **B (Altura Vertical)** | `measureB` (Altura / B) | `measure_b` | `numeric(6,2)` | Nullable | Altura vertical máxima da lente (mm) |
| **DBL (Ponte)** | `dbl` (Ponte / DBL) | `bridge` | `numeric(6,2)` | Nullable | Distância entre as lentes (mm) |
| **ED (Diagonal Maior)** | `ed` (Diagonal Efetiva / ED) | `ed` | `numeric(6,2)` | Nullable | Diâmetro efetivo da lente (mm) |
| **Haste** | `templeLength` (Haste) | `temple` | `numeric(6,2)` | Nullable | Comprimento da haste da armação (mm) |

---

## 3. Endpoints Especializados por Seção (Sem PUT Monolítico)

- `GET /api/catalog/products/{id}/details` $\rightarrow$ Leitura Core rápida.
- `GET /api/catalog/products/{id}/movements?page=1&pageSize=20` $\rightarrow$ Kardex paginado (via Ledger Estoque V2).
- `GET /api/catalog/products/{id}/suppliers` $\rightarrow$ Fornecedores vinculados.
- `GET /api/catalog/products/{id}/media` $\rightarrow$ Galeria de imagens via `attachments`.
- `GET /api/catalog/products/{id}/audit-timeline` $\rightarrow$ Timeline oficial via `audit_events`.
- `PUT /api/catalog/products/{id}/general` $\rightarrow$ Nome, SKU, Categoria, Marca, Status + OCC `Version`.
- `PUT /api/catalog/products/{id}/optical-specification` $\rightarrow$ Medidas A, B, DBL, ED, Haste ou dados da Lente.
- `PUT /api/catalog/products/{id}/commercial` $\rightarrow$ Preço de venda e custo cadastral + OCC `Version`.
- `PUT /api/catalog/products/{id}/fiscal` $\rightarrow$ Classificação NCM, CEST, Origem + OCC `Version`.
- `POST /api/catalog/products/{id}/barcodes` & `DELETE .../barcodes/{barcodeId}` $\rightarrow$ Códigos de barras atômicos.
- `POST /api/catalog/products/{id}/suppliers` & `DELETE .../suppliers/{supplierId}` $\rightarrow$ Vínculo comercial com fornecedores.
- **Estoque:** Proibida mutação de saldo em endpoints de catálogo. Ajustes exclusivamente via `POST /api/stock/adjustments`.

---

## 4. Estrutura de Arquivos

### Arquivos a Modificar:
1. `backend/src/OticaSaas.Domain/Entities/Product.cs` (Adicionar `Version = 1`).
2. `backend/src/OticaSaas.Domain/Entities/Frame.cs` (Adicionar `MeasureB`, `Ed`, ajustar medidas para `decimal?`).
3. `backend/src/OticaSaas.Domain/Entities/ProductFiscalProfile.cs` (Adicionar `Cest`, `OriginCode`, `TaxUnit`).
4. `backend/src/OticaSaas.Infrastructure/Persistence/Configurations/ProductConfiguration.cs` (Mapear `Version.IsConcurrencyToken()`).
5. `backend/src/OticaSaas.Infrastructure/Persistence/Configurations/ProductBarcodeConfiguration.cs` (Índice de barcode principal único).
6. `backend/src/OticaSaas.Infrastructure/Persistence/AppDbContext.cs` (Mapeamentos EF Core).
7. `backend/src/OticaSaas.Api/Controllers/CatalogController.cs` (Novos endpoints especializados por seção).
8. `app/(app)/cadastros/produtos/[id]/page.tsx` (Interface enterprise em abas).

### Arquivos a Criar:
1. `backend/src/OticaSaas.Domain/Validation/GtinValidator.cs` (Validador GS1).
2. `backend/src/OticaSaas.Domain/Entities/ProductSupplier.cs` (Entidade de associação com fornecedores).
3. `backend/src/OticaSaas.Infrastructure/Persistence/Configurations/ProductSupplierConfiguration.cs` (Mapeamento EF Core).
4. `features/registry/entities/produtos/components/ProductFrameSpecifications.tsx` (Ilustração técnica SVG interativa).
5. `features/registry/entities/produtos/components/ProductLensSpecifications.tsx` (Ficha técnica de lentes).
6. `features/registry/entities/produtos/components/ProductFiscalSection.tsx` (Grid Fiscal Exclusiva).
7. `features/registry/entities/produtos/components/ProductCommercialSection.tsx` (Preço, custos, margem e markup).
8. `features/registry/entities/produtos/components/ProductInventorySection.tsx` (Estoque multi-filial e Kardex oficial).
9. `features/registry/entities/produtos/components/ProductSuppliersSection.tsx` (Gestão de fornecedores).
10. `features/registry/entities/produtos/components/ProductAuditTimeline.tsx` (Timeline de auditoria).

---

## 5. Ordem de Execução Homologada

1. **Passo 1:** Criar `GtinValidator.cs`, estender `Product.cs`, `Frame.cs`, `ProductFiscalProfile.cs` e criar `ProductSupplier.cs`.
2. **Passo 2:** Configurar mapeamentos no EF Core (`ProductConfiguration`, `ProductBarcodeConfiguration`, `AppDbContext`) e gerar migration.
3. **Passo 3:** Implementar endpoints especializados no `CatalogController.cs` com validação de OCC `Version` e autorização por `PermissionKey`.
4. **Passo 4:** Executar e validar suíte de testes de backend (`dotnet test`).
5. **Passo 5:** Implementar componentes frontend de especificações ópticas, grid fiscal, comercial, estoque e auditoria.
6. **Passo 6:** Refatorar a página `/cadastros/produtos/[id]/page.tsx` integrando os fluxos de leitura, edição e feedback de 409.
7. **Passo 7:** Executar typecheck e testes de frontend.
8. **Passo 8:** Homologação e emissão do `walkthrough.md`.
