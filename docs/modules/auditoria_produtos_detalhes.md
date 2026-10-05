# Relatório de Auditoria e Plano de Implementação — Evolução Enterprise do Cadastro de Produtos

**Módulo**: `Cadastro > Produtos > Detalhes` (`/cadastros/produtos/[id]`)  
**Contexto**: Evolução Enterprise mantendo arquitetura de domínios, isolamento multi-tenant, concorrência otimista (OCC), permissões canônicas RBAC e integração com Estoque V2 / OS Óptica.

---

## 1. Diagnóstico de Auditoria (GAP Matrix)

### O Que Já Existe e Está Correto
1. **Entidade Base `Product`**:
   - Campos essenciais presentes (`Sku`, `Name`, `Description`, `BrandId`, `CategoryId`, `CollectionId`, `Status`, `Price`, `Cost`, `StockControl`, `Attributes` [jsonb], `TaxProfile` [jsonb], `ProductType`).
2. **Entidades Ópticas Especializadas (`Frame` e `Lens`)**:
   - `Frame` possui vínculo com `ProductId`, `Model`, `Color`, `Material`, `Gender`, `Shape`, `Bridge`, `Temple`, `EyeSize`, `ManufacturerCode`, `InternalCode`.
   - `Lens` possui `Manufacturer`, `Line`, `LensType`, `Index`, `Material`, `BlueLight`, `Photosensitive`, `Polarized`, `AntiReflective`, `WarrantyMonths`.
3. **Múltiplos Códigos de Barra / GTIN (`ProductBarcode`)**:
   - Suporte a múltiplos códigos de barra com `IsPrimary`, `Type` e unicidade por tenant.
4. **Perfil Fiscal Básico (`ProductFiscalProfile`)**:
   - Vínculo 1:1 com `Product` mapeando NCM e CFOP.
5. **Estoque V2 & Ledger de Movimentação**:
   - Arquitetura baseada em `StockBalance`, `StockMovement` e `StockAdjustment`. Saldos consolidados por filial/tenant sem mutação cega no produto.
6. **Integração com Ordem de Serviço (OS Óptica)**:
   - `ServiceOrderFrame` e `ServiceOrderLensSpecification` prontas para consumir os dados técnicos cadastrados.
7. **Catálogo Canônico de Permissões**:
   - Permissões canônicas registradas: `products.view`, `products.create`, `products.edit`, `products.delete`, `products.frames.view`, `products.lenses.view`, `stock.view`, `stock.cost.view`, `stock.adjustment.create`, `pricing.manage`.

---

### O Que Existe, Mas Precisa Evoluir
1. **Backend DTO & Controller (`CatalogController.cs`)**:
   - O endpoint `GET /api/catalog/products/{id}` atualmente retorna uma projeção simplificada sem carregar `Frame`, `Lens`, `Barcodes`, `FiscalProfile`, fornecedores vinculados ou resumo consolidado de estoque multi-filial do Estoque V2.
2. **Medidas Técnicas da Armação (`Frame.cs`)**:
   - Atualmente possui `EyeSize` (Aro A), `Bridge` (DBL) e `Temple` (Haste).
   - **Evolução necessária**: Adicionar `MeasureB` (Altura vertical B) e `Ed` (Maior diagonal ED) para total paridade com os cálculos de diâmetro e espessura da OS Óptica (`ServiceOrderFrame`).
3. **Campos Fiscais Estruturados (`ProductFiscalProfile.cs`)**:
   - Adicionar `Cest`, `OrigemMercadoria` (Tabela 0 a 8 do SPED) e `CstCsosnDefault`.
4. **Proxy Handler do Next.js (`/api/cadastros/produtos/[id]`)**:
   - Hoje descarta nós técnicos durante serializações parciais. Deve orquestrar os dados completos com tipagem estrita.
5. **Frontend Detalhes do Produto (`/cadastros/produtos/[id]/page.tsx`)**:
   - Atualmente simula movimentações de estoque em memória.
   - **Evolução**: Conectar com a API real de saldo/movimentação (`Estoque V2`), exibir a ilustração técnica interativa da armação (Cotagem SVG A, B, DBL, ED, Haste), ficha técnica da lente, grid fiscal independente e histórico de auditoria/logs.

---

## 2. Plano de Implementação em Fases

### Fase 1 — Evolução do Domínio & Backend C# (.NET)
1. **Modelos de Domínio**:
   - Ajustar `Frame.cs` para incluir `MeasureB` e `Ed` (em mm, decimais/inteiros de alta precisão).
   - Ajustar `ProductFiscalProfile.cs` para incluir `Cest` e `OrigemMercadoria`.
2. **DTOs Especializados**:
   - Criar `ProductDetailDto` contendo:
     - `ProductBase` (Identificação, status, classificação, marca, categoria, coleção)
     - `FrameDetailsDto` (Medidas A, B, DBL, ED, Haste, materiais, formato, cor)
     - `LensDetailsDto` (Tipo, índice de refração, tratamentos, filtro azul, garantia)
     - `FiscalDetailsDto` (NCM, CEST, Origem, CFOP padrão)
     - `BarcodesDto[]` (EAN-13, EAN-8, Código Interno com validação GS1)
     - `StockSummaryDto` (Saldo por filial, quantidade reservada, disponível, custo médio)
     - `SuppliersDto[]` (Fornecedores e laboratórios homologados)
3. **Query & Handler no `CatalogController.cs`**:
   - Implementar endpoint enriquecido `GET /api/catalog/products/{id}/details` com validação de permissões canônicas (`products.view`, `products.frames.view`, `products.lenses.view`, `stock.view`).
   - Implementar endpoint `PUT /api/catalog/products/{id}/optical-specs` e `PUT /api/catalog/products/{id}/fiscal-profile`.

---

### Fase 2 — Next.js Proxy & Camada de Integração Frontend
1. **Tipagem TypeScript Canônica (`features/registry/entities/produtos/types.ts`)**:
   - Adicionar interfaces para `ProductDetail`, `FrameTechnicalSpecs`, `LensTechnicalSpecs`, `FiscalClassification`, `StockBranchSummary`.
2. **Validação GS1 & String Barcodes**:
   - Garantir preservação de zeros à esquerda em EAN/GTIN e validação de dígito verificador GS1.
3. **Rotas de API no Next.js**:
   - Atualizar rotas proxy `/api/cadastros/produtos/[id]` para repassar o payload completo ao backend C#.

---

### Fase 3 — UI/UX Enterprise do Detalhe do Produto
1. **Header & Badges**:
   - Identificação do produto, SKU, Categoria, Marca, Status (Ativo/Inativo), Preço de Venda, Margem de Lucro e Estoque Total Disponível.
2. **Abas Modulares Especializadas**:
   - **Aba 1: Ficha Geral & Comercial**:
     - Dados cadastrais, categoria, marca, coleção, código de barras/GTIN, preço de custo, preço de venda, markup calculado.
   - **Aba 2: Especificações Técnicas Ópticas (Dinâmica por Categoria)**:
     - *Se Armação / Solar*: Diagrama técnico óptico em SVG interativo demonstrando as cotas da armação (Aro A, Altura B, Ponte DBL, Maior Diagonal ED, Haste), material da armação, tipo de aro (fechado, fio de náilon, parafusado/três peças), gênero e formato.
     - *Se Lente*: Tipo de desenho (Monofocal, Multifocal, Bifocal), Índice de refração (1.50, 1.56, 1.60, 1.67, 1.74), Tratamentos aplicados (Antirreflexo, Blue UV, Fotossensível/Transitions, Polarizado), Linha/Fabricante e Garantia.
     - *Outras Categorias (Lentes de Contato, Acessórios)*: Campos técnicos adaptados.
   - **Aba 3: Estoque & Movimentações (Estoque V2)**:
     - Tabela por filial com Saldo Físico, Reservado (OSs em andamento) e Disponível.
     - Extrato Kardex recente de movimentações (Entradas, Saídas, Ajustes homologados) consumindo a API do Ledger.
   - **Aba 4: Dados Fiscais**:
     - Classificação fiscal permanente do produto: NCM, CEST, Origem da Mercadoria (Nacional/Importada), CFOP padrão de saída. Separação clara entre cadastro fiscal do produto e regras operacionais de venda.
   - **Aba 5: Fornecedores & Compras**:
     - Histórico de fornecedores associados, código do produto no fornecedor e último custo de entrada.
   - **Aba 6: Histórico & Auditoria**:
     - Log de alterações, data de criação, usuário responsável e versão do registro (OCC).

---

### Fase 4 — Validação, Testes & Homologação
1. Compilação e testes no backend .NET (`dotnet build`).
2. Testes de renderização no Next.js.
3. Verificação de permissões e segurança multi-tenant.
