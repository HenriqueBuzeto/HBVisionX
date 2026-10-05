# Auditoria de Domínio & Matriz de GAP — Cadastro de Produtos (Detalhes)

> **Módulo:** `Cadastro > Produtos > Detalhes` (`/cadastros/produtos/[id]`)  
> **Status da Listagem:** Aprovada e Intocada (`/cadastros/produtos/page.tsx`)  
> **Referência Funcional:** B15 / Optidados (Imagens de apoio)  
> **Data:** 24/09/2026  

---

## 1. Mapeamento Arquitetural Atual

### 1.1 Frontend (Next.js / TypeScript / Tailwind / shadcn/ui)
- **Listagem de Produtos (INTOCADA):** [`app/(app)/cadastros/produtos/page.tsx`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/%28app%29/cadastros/produtos/page.tsx)
- **Detalhes / Visualização & Edição (ALVO):** [`app/(app)/cadastros/produtos/[id]/page.tsx`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/%28app%29/cadastros/produtos/%5Bid%5D/page.tsx) e subpáginas `/editar` / `/novo`.
- **Rotas Proxy Next.js BFF:**
  - [`app/api/cadastros/produtos/route.ts`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/api/cadastros/produtos/route.ts)
  - [`app/api/cadastros/produtos/[id]/route.ts`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/api/cadastros/produtos/%5Bid%5D/route.ts)
- **Schemas e Definições de Registro:**
  - [`features/registry/entities/produtos/types.ts`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/features/registry/entities/produtos/types.ts)
  - [`features/registry/entities/produtos/schemas.ts`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/features/registry/entities/produtos/schemas.ts)
  - [`features/registry/entities/produtos/definitions.ts`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/features/registry/entities/produtos/definitions.ts)

### 1.2 Backend (.NET 9 / EF Core / PostgreSQL / Multi-Tenant / OCC)
- **Entidades de Domínio:**
  - [`Product.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/Product.cs): Tabela `products` com SKU, Name, Description, BrandId, CategoryId, CollectionId, Status, Price, Cost, StockControl, TaxProfile (jsonb), Attributes (jsonb), RowVersion / UpdatedAt.
  - [`Frame.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/Frame.cs): Tabela `frames` (Model, Color, Material, Gender, Shape, Bridge, Temple, EyeSize, ManufacturerCode, InternalCode).
  - [`Lens.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/Lens.cs): Tabela `lenses` (Manufacturer, Line, LensType, Index, Material, BlueLight, Photosensitive, Polarized, AntiReflective, WarrantyMonths).
  - [`ProductBarcode.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/ProductBarcode.cs): Tabela `product_barcodes` com `Barcode` (string 64), `IsPrimary`, `Type` (ean/gtin), `ProductId`.
  - [`ProductFiscalProfile.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/ProductFiscalProfile.cs): Tabela `product_fiscal_profiles` (Ncm, CfopSaidaInterna, ProductId).
  - [`ServiceOrderFrame.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/ServiceOrderFrame.cs): Domínio canônico de medidas ópticas (`MeasureA`, `MeasureB`, `Dbl`, `Ed`, `TempleLength`).
  - [`StockBalance.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/StockBalance.cs) & [`StockMovement.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/StockMovement.cs): Estoque V2 canônico (ledger imutável).
- **Controllers:**
  - [`CatalogController.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Controllers/CatalogController.cs): Rotas REST `/api/catalog/products`, `/api/catalog/frames`, `/api/catalog/lenses`, `/api/catalog/suppliers`.
  - [`StockController.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Controllers/StockController.cs): Balanços, ajustes com razão contábil/motivo e histórico Kardex.

---

## 2. Matriz de GAP

| Requisito / Domínio | Status | Situação no Código Atual | Ação Necessária |
|---|---|---|---|
| **Listagem de Produtos** | `EXISTE E ESTÁ CORRETO` | `/cadastros/produtos/page.tsx` aprovada e integrada. | **NÃO TOCAR.** Manter 100% intacta. |
| **Entidade Base Product** | `EXISTE E ESTÁ CORRETO` | `Product.cs` possui TenantId, SKU, Price, Cost, Status, OCC. | Preservar invariantes e isolamento. |
| **Isolamento Multi-Tenant & RBAC** | `EXISTE E ESTÁ CORRETO` | TenantId obrigatório, global query filters, canonical PermissionCatalog (`products.view`, `products.edit`, etc.). | Fail-closed, sem roles hardcoded. |
| **Estoque V2 (Ledger & Movimentos)** | `EXISTE E ESTÁ CORRETO` | `StockBalance` e `StockMovement` registram entradas/saídas por depósito. | Impedir mutação direta de saldo. Consumir ledger para Kardex e ajustes. |
| **Semântica Óptica da OS** | `EXISTE E ESTÁ CORRETO` | `ServiceOrderFrame` usa `MeasureA`, `MeasureB`, `Dbl`, `Ed`, `TempleLength`. | Alinhar as medidas do produto exatamente com estes 5 parâmetros canônicos. |
| **Especificação de Armação (`Frame`)** | `EXISTE MAS PRECISA EVOLUIR` | `Frame.cs` possui `EyeSize` (A), `Bridge` (DBL), `Temple` (Haste), mas faltam `MeasureB` (altura) e `Ed` (diagonal maior) numéricos. | Adicionar `MeasureB` e `Ed` em `Frame` e sincronizar DTOs/Migrations. |
| **Especificação de Lente (`Lens`)** | `EXISTE MAS PRECISA EVOLUIR` | `Lens.cs` possui tipo, índice, tratamentos básicos, mas falta expor campos na UI de detalhes. | Criar seção especializada para lentes com parâmetros ópticos e tratamentos. |
| **Código de Barras / GTIN (GS1)** | `EXISTE MAS PRECISA EVOLUIR` | `ProductBarcode.cs` persiste string, mas falta validação GS1 (check digit) e diferenciação limpa "sem GTIN". | Implementar validador GS1 no backend e UI (GTIN-8/12/13/14 como string com zeros à esquerda). |
| **Perfil Fiscal** | `EXISTE MAS PRECISA EVOLUIR` | `ProductFiscalProfile.cs` tem apenas `Ncm` e `Cfop`. Falta `Cest`, `OrigemMercadoria` (código 0..8) e separação clara de dados fixos vs regras. | Expandir `ProductFiscalProfile` com `Cest`, `OrigemMercadoria` estruturada e criar Tab Fiscal Exclusiva. |
| **Fornecedores do Produto** | `EXISTE MAS PRECISA EVOLUIR` | `Supplier.cs` existe, mas relacionamento N:N ou de referência do produto precisa de endpoints dedicados. | Suportar vínculo de múltiplos fornecedores (código/referência no fornecedor, custo, prazo). |
| **OCC (409 Conflict)** | `EXISTE MAS PRECISA EVOLUIR` | Backend tem `RowVersion` / `UpdatedAt`, mas frontend precisa tratar HTTP 409 com feedback amigável. | Integrar payload de versão no PUT e capturar 409 na UI com diálogo de recarga. |
| **Mídia / Imagens do Produto** | `EXISTE MAS PRECISA EVOLUIR` | UI possui upload em mock/base64 em alguns pontos. | Conectar com armazenamento/URL estruturada e galeria com foto principal. |
| **Formulário Monolítico da UI** | `NÃO EXISTE (A CRIAR)` | `/cadastros/produtos/[id]/page.tsx` hoje mistura tudo em seções não especializadas. | Refatorar em abas/cards enterprise: `[ Geral ]`, `[ Especificações Ópticas (Dinâmica) ]`, `[ Comercial ]`, `[ Fiscal ]`, `[ Estoque & Kardex ]`, `[ Fornecedores ]`, `[ Arquivos ]`, `[ Auditoria ]`. |
| **Ilustração Técnica de Armação** | `NÃO EXISTE (A CRIAR)` | Nenhuma representação visual limpa das cotas A, B, DBL, ED, Haste. | Criar componente SVG moderno integrado ao Design System indicando as medidas. |
| **Campos não ópticos desnecessários (ex: ANP, Densidade em óculos)** | `NÃO SE APLICA AO ERP` | Referência B15 traz campos de postos/farmácia/química genérica sem uso em óptica. | Omitir poluição desnecessária, focando no domínio de varejo óptico enterprise. |

---

## 3. Estratégia de Implementação (Fase 1: Plano de Execução)

1. **Backend & Domínio:**
   - Atualizar `Frame.cs` para incluir `MeasureB` e `Ed` em milímetros numéricos.
   - Atualizar `ProductFiscalProfile.cs` para incluir `Cest` e `OrigemMercadoria` (0 a 8).
   - Criar `ProductDetailDto`, `UpdateProductDetailCommand` no `CatalogController` com suporte a `Frame`, `Lens`, `Barcodes`, `FiscalProfile`, `Suppliers` e balanços de estoque multi-filial.
   - Adicionar migration EF Core e testes unitários/de integração para regras de negócio (GTIN GS1, OCC, NCM/CEST, Tenant isolation).

2. **Frontend & Design System:**
   - Criar componentes modulares sob `features/registry/entities/produtos/components/`:
     - `ProductGeneralSection.tsx`: SKU, Nome, Marca, Categoria, Status, Coleção, Gênero.
     - `ProductFrameSpecifications.tsx`: Ilustração vetorial técnica (A, B, DBL, ED, Haste), Material, Montagem, Formato, Cores.
     - `ProductLensSpecifications.tsx`: Fabricante, Linha, Tipo/Design, Índice de Refração, Tratamentos (AR, UV, Blue, Fotossensível), Garantia.
     - `ProductCommercialSection.tsx`: Custo de Aquisição, Reposição, Médio, Preço de Venda, Margem e Markup calculados dinamicamente com formatação BRL.
     - `ProductFiscalSection.tsx`: Grid Fiscal Exclusiva (NCM com busca/descrição, CEST, Origem estruturada, indicação clara de regras tributárias).
     - `ProductInventorySection.tsx`: Resumo de estoque multi-filial e Kardex paginado oficial (via Ledger Estoque V2).
     - `ProductSuppliersSection.tsx`: Gestão de fornecedores vinculados, referências do fornecedor e custo de compra.
     - `ProductAuditTimeline.tsx`: Linha do tempo de alterações auditáveis.
   - Refatorar [`app/(app)/cadastros/produtos/[id]/page.tsx`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/%28app%29/cadastros/produtos/%5Bid%5D/page.tsx) com modos de Visualização e Edição, feedback de OCC 409, loading skeletons e toasts contextuais.
