# Plano de Implementação — Evolução Enterprise do Cadastro de Produtos (Detalhes)

## 1. Diagnóstico e Matriz de Gaps (Fase 0)

### 1.1 O que JÁ EXISTE e ESTÁ CORRETO
1. **Entidades de Domínio Base**:
   - `Product`: Campos canônicos (`Sku`, `Name`, `Description`, `BrandId`, `CategoryId`, `CollectionId`, `Status`, `Price`, `Cost`, `StockControl`, `TaxProfile`, `Attributes`, `ProductType`).
   - `Frame`: Entidade 1:1 com `Product` para Armações (`Model`, `Color`, `Material`, `Gender`, `Shape`, `Bridge`, `Temple`, `EyeSize`, `ManufacturerCode`, `InternalCode`).
   - `Lens`: Entidade 1:1 com `Product` para Lentes de Contato / Lentes de Grau (`Manufacturer`, `Line`, `LensType`, `Index`, `Material`, `BlueLight`, `Photosensitive`, `Polarized`, `AntiReflective`, `WarrantyMonths`).
   - `ProductBarcode`: Suporte nativo a múltiplos códigos de barras / GTIN / EAN por produto com flag `IsPrimary`.
   - `ProductFiscalProfile`: NCM e CFOP padrão associados ao produto.
2. **Estoque V2 e Ledger Contábil**:
   - `StockBalance` (saldo por filial/produto com versionamento e OCC) e `StockMovement` (Kardex auditável). Saldo nunca é mutado diretamente por endpoint de produto.
3. **Ordens de Serviço Ópticas**:
   - `ServiceOrderFrame` e `ServiceOrderLensSpecification` integradas no ecossistema óptico.
4. **Segurança e RBAC**:
   - Catálogo canônico de 153 permissões (`products.view`, `products.edit`, `stock.view`, `pricing.tables.view`, etc.).
5. **Listagem de Produtos**:
   - `app/(app)/cadastros/produtos/page.tsx` está validada e homologada (**NÃO TOCAR**).

---

### 1.2 O que EXISTE mas PRECISA DE EVOLUÇÃO
1. **Backend DTOs & CatalogController**:
   - O endpoint `/api/catalog/products/{id}` retorna um DTO parcial que não inclui todos os dados de `Frame`, `Lens`, `Barcodes`, `FiscalProfile`, `Suppliers` e `StockBalances` por filial.
   - `Frame.cs`: Faltam os campos ópticos padronizados `MeasureB` (Aro B / altura vertical) e `Ed` (maior diagonal efetiva) para alinhar 100% com `ServiceOrderFrame` (`MeasureA`, `MeasureB`, `Dbl`, `Ed`, `TempleLength`).
   - `ProductFiscalProfile.cs`: Necessita dos campos `Cest`, `OrigemMercadoria` (0 a 8) e CST/CSOSN padrão para atender os requisitos fiscais brasileiros.
2. **Next.js Proxy API**:
   - `/app/api/cadastros/produtos/[id]/route.ts`: Perde metadados ópticos, fiscais e de múltiplos códigos de barras na transformação de/para DTO.
3. **Frontend UI de Detalhes (`/cadastros/produtos/[id]/page.tsx`)**:
   - Atualmente possui layout monolítico com abas básicas e mock em memória de movimentações de estoque em vez de consumir o Ledger Real (`StockMovement`).
   - Falta o motor de visualização dinâmica por categoria (Armação com diagrama visual SVG cotado A, B, DBL, ED, Haste; Lente com especificações técnicas ópticas).
   - Falta a separação estrita da aba Fiscal (Classificação permanente do produto vs Regras operacionais).

---

### 1.3 O que NÃO EXISTE (A Ser Criado)
1. **`ProductDetailDto` e Sub-DTOs no Backend**:
   - DTO completo consolidando `Product`, `Category`, `Brand`, `Collection`, `Barcodes`, `FrameDto`, `LensDto`, `FiscalProfileDto`, `SupplierLinks` e `BranchStockSummaries`.
2. **Diagrama Técnico Interativo de Armação (SVG)**:
   - Componente visual com representação técnica da armação destacando dinamicamente as cotas:
     - **A**: Largura do Aro (EyeSize)
     - **B**: Altura do Aro (MeasureB)
     - **DBL**: Ponte (Bridge)
     - **ED**: Maior Diagonal (Effective Diameter)
     - **Haste**: Comprimento da Haste (Temple)
3. **Grid e Ficha Técnica de Lentes**:
   - Painel com Índice de refração (1.56, 1.67, 1.74, etc.), Tipo de Lente (Monofocal, Multifocal, Bifocal, Ocupacional), Tratamentos (AR, Filtro Azul, Fotossensível, Polarizado, Hidrorrepelente) e Garantia.
4. **Aba Fiscal Especializada**:
   - Tabela e cards com NCM, CEST, Origem da Mercadoria, CFOPs internos/externos, regras de PIS/COFINS e ICMS.
5. **Aba Kardex / Histórico de Estoque Integrado**:
   - Consumo em tempo real do histórico auditável de `StockMovement` (entradas, saídas, transferências, inventários e perdas).

---

## 2. Estratégia de Arquitetura & Implementação

### Fase 2: Backend (.NET 9 / EF Core)
1. Atualizar entidade `Frame` (adicionar `MeasureB`, `Ed`) e `ProductFiscalProfile` (adicionar `Cest`, `OrigemMercadoria`).
2. Criar `ProductDetailDto` e aprimorar `CatalogController.GetProductById` para carregar relacionamentos (`.Include(p => p.Barcodes)`, `.Include(p => p.Frame)`, `.Include(p => p.Lens)`, `.Include(p => p.FiscalProfile)`, `.Include(p => p.Category)`, `.Include(p => p.Brand)`).
3. Executar `dotnet build` para validar compilação sem warnings/erros.

### Fase 3: Camada de Integração Next.js / TypeScript
1. Atualizar tipagens em `features/registry/entities/produtos/types.ts` com suporte a `FrameData`, `LensData`, `Barcodes`, `FiscalData`, `StockBalances`.
2. Atualizar Proxy Handler `app/api/cadastros/produtos/[id]/route.ts` para repassar e receber o payload completo.

### Fase 4: Frontend Enterprise (`/cadastros/produtos/[id]/page.tsx`)
1. **Header de Alto Impacto**:
   - Badges de status, SKU, Categoria, Marca, Coleção, Código de Barras Principal (GTIN com validação GS1).
   - Botões de Ação com RBAC (`products.edit`, `stock.adjustment.create`).
2. **Abas Organizadas**:
   - **Geral**: Dados Cadastrais, Preço de Venda, Margem, Markup, Custo Médio, Fornecedores Vinculados.
   - **Ficha Técnica / Óptica (Dinâmica)**:
     - Se Categoria = Armação/Solar: Schema técnico SVG ilustrado com cotas A, B, DBL, ED, Haste + Material, Gênero, Formato, Códigos do Fabricante.
     - Se Categoria = Lente: Ficha técnica completa de refração, tratamentos, desenho óptico e garantia.
     - Se Outras Categorias: Atributos dinâmicos e especificações gerais.
   - **Estoque & Filiais**:
     - Cards de Saldo por Filial, Mínimo/Máximo, Ponto de Pedido.
     - Histórico de Movimentações (Kardex V2).
   - **Fiscal**:
     - Classificação NCM, CEST, Origem (Tabela 0..8), Tributação Padrão.
   - **Histórico & Auditoria**:
     - Linha do tempo de alterações e OCC.

---

## 3. Validação e Homologação
- Testes de build (`dotnet build`).
- Validação no navegador das abas de Armação, Lente, Fiscal e Estoque.
