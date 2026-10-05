# Relatório de Auditoria e Plano de Evolução Enterprise: Cadastro de Produtos (Detalhes)

## 1. Diagnóstico e Matriz de GAPs (Phase 0)

| Dimensão | O que já existe no ERP Ótica SaaS | O que a referência B15 / Varejo Óptico exige | Veredito & Ação Arquitetural |
|---|---|---|---|
| **Tela de Listagem** | Listagem enterprise em `app/(app)/cadastros/produtos/page.tsx` com filtros, busca, densidade, exportação. | Listagem padrão de produtos. | **PRESERVAR INTACTA (100% aprovada)**. |
| **Tela de Detalhes (`/cadastros/produtos/[id]`)** | Tabs básicas (Geral, Estoque, Preços, Fiscal, Histórico). Estoque com simulação em memória no front. | Visão 360° com KPI cards, ficha técnica dinâmica por tipo (Armação com diagrama visual A/B/DBL/ED/Haste, Lente com tratamentos/índice/garantia), multi-código de barras/GTIN GS1, múltiplos fornecedores com código de fábrica, auditoria real e movimentações reais via Ledger Estoque V2. | **EVOLUIR INTEGRALMENTE** para arquitetura corporativa e design premium. |
| **Backend: Domínio & Entidades** | `Product`, `Frame`, `Lens`, `ProductBarcode`, `ProductFiscalProfile`, `StockBalance`, `StockMovement`, `Supplier`. | `Frame` precisa de medidas ópticas completas (`MeasureB`, `Ed`) para espelhar perfeitamente `ServiceOrderFrame`. `ProductFiscalProfile` precisa de `Cest`, `OrigemMercadoria`, `CstCsosnDefault`. | **EVOLUIR DTOs e entidades** sem quebrar migrações legadas, garantindo compatibilidade reversa. |
| **Backend: Endpoints & DTOs** | `CatalogController` com endpoints básicos `/api/catalog/products/{id}` que retornam apenas colunas básicas da tabela `Product`. | Endpoint agregado `/api/catalog/products/{id}/details` ou enriquecimento do `GET /api/catalog/products/{id}` retornando DTO completo com `Frame`/`Lens`, `Barcodes`, `FiscalProfile`, `StockBalances` por filial e histórico resumido. | **CRIAR `ProductDetailDto` e endpoints especializados** com OCC e validação de tenant. |
| **Códigos de Barras / GTIN** | Entidade `ProductBarcode` com unicidade por tenant. | Múltiplos códigos de barras (EAN-13, EAN-8, DUN-14, SKU Fornecedor), validação GS1 (dígito verificador mod 10), tratamento estrito como `string` (preservando zeros à esquerda). | **IMPLEMENTAR validador GS1 e grid de códigos adicionais**. |
| **Estoque & Kardex** | Tabelas `StockBalance` e `StockMovement` (Ledger imutável V2). | Proibição total de mutação direta (`product.Stock = x`). Todas as movimentações auditadas e ajustes via `StockAdjustment`. | **CONECTAR a aba de Estoque diretamente aos serviços do Estoque V2 e Kardex real**. |
| **Dados Fiscais** | Tabela `ProductFiscalProfile` e campo `TaxProfile` jsonb. | Separação clara entre **Classificação Permanente do Produto** (NCM, CEST, Origem) e **Regras de Tributação por Operação** (ICMS, PIS/COFINS, CFOP por UF). | **SEPARAR na UI os dados cadastrais fiscais fixos das regras operacionais**. |
| **Permissões (RBAC)** | Catálogo canônico com 153 permissões (`products.view`, `products.edit`, `stock.view`, `stock.cost.view`, `pricing.manage`, `suppliers.view`). | Validação estrita de claims na UI e no backend (ex: ocultar preço de custo sem `stock.cost.view`, bloquear ajuste sem `stock.adjustment.create`). | **APLICAR controle granular de permissões em cada bloco/aba**. |

---

## 2. Plano de Implementação Detalhado (Phase 1)

### Etapa 1: Backend C# .NET — Modelos, DTOs e Endpoints
1. **Entidades & Migrations**:
   - Adicionar propriedades `MeasureB` e `Ed` em `Frame.cs` (se ainda não persistidas) com migração segura.
   - Expandir `ProductFiscalProfile.cs` com `Cest`, `OrigemMercadoria`, `CstCsosnDefault`.
2. **DTOs Especializados**:
   - `ProductDetailDto`: agrega produto, marca, categoria, coleção, dados técnicos de armação/óculos/lente, lista de `ProductBarcodeDto`, `ProductFiscalProfileDto`, resumo de estoque multi-loja (`StockBalanceDto`) e fornecedores vinculados.
   - `UpdateProductDetailCommand` / `UpdateProductDetailDto`: atualização transacional protegida por concorrência otimista (`RowVersion`).
3. **CatalogController & StockController**:
   - Endpoint enriquecido `GET /api/catalog/products/{id}` com `Include` de especificações ópticas, fiscais e códigos.
   - Endpoint `GET /api/stock/products/{id}/movements` integrado ao histórico do Ledger.

### Etapa 2: Camada de Proxy & Schemas (Next.js / TypeScript)
1. **Schemas Zod & Types**:
   - Atualizar `features/registry/entities/produtos/types.ts` e `schemas.ts` com tipagem forte para armação (medidas A, B, DBL, ED, Haste), lentes (grau, índice, tratamentos), códigos GS1 e dados fiscais.
   - Validador GS1 oficial (dígito verificador de EAN-8/13/14).
2. **Proxy API Routes**:
   - Atualizar `app/api/cadastros/produtos/[id]/route.ts` para mapear transparentemente o payload completo entre frontend e backend .NET sem perda de dados.

### Etapa 3: Interface do Usuário (`Cadastro > Produtos > Detalhes`)
1. **Header & KPI Bar**:
   - Identificação do produto, status (Ativo/Inativo/Rascunho), SKU, Categoria, Marca, Coleção.
   - Ações rápidas: Editar, Duplicar, Imprimir Etiqueta, Inativar, Histórico.
   - Quick KPI cards: Estoque Disponível, Preço de Venda, Margem de Contribuição, Giro/Última Venda.
2. **Abas Estruturadas**:
   - **Ficha Geral & Identificação**: Dados cadastrais, múltiplos códigos de barras (grid de GTINs com validação), foto/galeria, descrição.
   - **Ficha Técnica Óptica (Dinâmica)**:
     - *Armações / Solar*: Diagrama interativo SVG com cotas técnicas (Aro A, Altura B, Ponte DBL, Maior Diagonal ED, Haste), Material, Formato, Gênero, Tipo de Aro (Fechado, Fio de Nylon, Parafuso/Balgriff).
     - *Lentes*: Fabricante, Linha, Design (Monofocal, Multifocal, Bifocal), Índice de refração (1.56, 1.67, 1.74), Tratamentos (AR, Filtro Azul, Fotossensível, Polarizado), Garantia.
     - *Outras Categorias*: Grid de atributos dinâmicos chave-valor.
   - **Estoque & Unidades**:
     - Saldos por Filial / Depósito (Estoque Físico, Reservado, Disponível, Ponto de Pedido).
     - Extrato de Movimentações (Kardex) direto do Ledger V2.
     - Ação de Solicitar Ajuste (se tiver permissão `stock.adjustment.create`).
   - **Preços & Comercial**:
     - Preço de Custo (com proteção de permissão `stock.cost.view`), Markup, Margem Bruta, Preço de Venda sugerido e praticado, Tabelas de Preço.
   - **Fiscal**:
     - Classificação Permanente (NCM com validação, CEST, Origem 0..8, Código de Benefício Fiscal).
     - Parâmetros Tributários padrão.
   - **Fornecedores & Compras**:
     - Fornecedor principal e secundários, Código de Referência do Fabricante, Custo da última compra.
   - **Auditoria & Timeline**:
     - Log de alterações com usuário, data/hora e campos modificados.

### Etapa 4: Validação, Testes & Homologação
1. Compilação do backend (`dotnet build`) e testes unitários/integração.
2. Verificação de TypeScript (`tsc --noEmit`) e testes no navegador.
