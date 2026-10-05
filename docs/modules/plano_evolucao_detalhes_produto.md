# DIAGNÓSTICO DE AUDITORIA & PLANO DE IMPLEMENTAÇÃO (FASE 0 & FASE 1)
## Evolução Enterprise do Módulo: Cadastro > Produtos > Detalhes

---

### 1. RESUMO EXECUTIVO & ESCOPO

- **Objetivo**: Evolução Enterprise da visualização/gerenciamento de detalhes do produto ([`app/(app)/cadastros/produtos/[id]/page.tsx`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/%28app%29/cadastros/produtos/%5Bid%5D/page.tsx)), integrando dados ópticos avançados (armações com medidas técnicas A, B, DBL, ED, Haste; lentes oftálmicas com tratamentos e curvas), perfil fiscal estruturado, múltiplos códigos de barras/GTIN GS1, auditoria/Kardex via Estoque V2 e fornecedores vinculados.
- **Premissas Inegociáveis**:
  - **Não alterar** a listagem de produtos ([`app/(app)/cadastros/produtos/page.tsx`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/%28app%29/cadastros/produtos/page.tsx)) que já se encontra validada e aprovada.
  - **Não clonar visualmente** o B15; utilizar as telas apenas como insumo funcional de regras de negócio óptico, aplicando UI/UX de alto padrão no Design System existente do ERP.
  - **Isolamento Multi-tenant Estrito**: Todas as consultas e mutações respeitam `tenant_id` e controle de concorrência otimista (OCC).
  - **Integridade de Estoque**: Nenhuma mutação direta de saldo no produto; leitura e movimentações via módulo de Estoque V2 / Ledger.
  - **Tratamento de GTIN**: Sempre como `string` para preservar zeros à esquerda com validação de dígito verificador GS1.
  - **Fiscal Desacoplado**: Parâmetros de classificação do produto (NCM, CEST, Origem) separados de regras dinâmicas de ICMS/PIS/COFINS por estado.

---

### 2. MATRIZ DE GAPS (FASE 0 - DIAGNÓSTICO)

| Recurso / Domínio | Situação Atual no Código | Gaps Identificados | Ação de Evolução Enterprise |
| :--- | :--- | :--- | :--- |
| **Modelos de Dados (Backend)** | [`Product.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/Product.cs), [`Frame.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/Frame.cs), [`Lens.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/Lens.cs), [`ProductBarcode.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/ProductBarcode.cs), [`ProductFiscalProfile.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/ProductFiscalProfile.cs) | `Frame` possui `Bridge`, `Temple`, `EyeSize`, mas faltam `MeasureB` e `Ed` para espelhar perfeitamente `ServiceOrderFrame` da OS óptica. `ProductFiscalProfile` precisa de campos `Cest`, `OrigemMercadoria`, `CstCsosnPadrao`. | Atualizar entidades no Backend Domain com migration / mapeamento EF Core seguro. |
| **API Backend (CatalogController)** | `/api/catalog/products/{id}` retorna DTO plano básico sem navegações para `Frame`, `Lens`, `Barcodes`, `FiscalProfile`, `StockBalances` e `Suppliers`. | Endpoint `/api/catalog/products/{id}` não entrega visão consolidada Enterprise de 360° do produto. | Criar `ProductDetailDto` completo e otimizado com eager loading seguro no [`CatalogController.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Controllers/CatalogController.cs). |
| **Next.js Proxy API** | [`app/api/cadastros/produtos/[id]/route.ts`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/api/cadastros/produtos/%5Bid%5D/route.ts) | Mapeamento `mapBackendToRegistry` descarta campos ópticos e fiscais detalhados ao transitar para o frontend. | Expandir o schema e mapeador de proxy para repassar o payload íntegro `ProductDetailDto`. |
| **UI de Detalhes (`[id]/page.tsx`)** | Monolítica, com mock de movimentação em memória local (`estoqueAtual + qty`) e abas genéricas. | Falta motor dinâmico por categoria (Armação vs Lente vs Acessórios/Geral), ilustração técnica SVG interativa das cotas da armação (A, B, DBL, ED, Haste), aba fiscal enterprise e integração com Ledger de estoque real. | Componentizar a página de Detalhes com abas modulares especializadas, badges dinâmicos de status, SVG schema de medidas ópticas, grid fiscal e histórico auditável de estoque. |
| **Permissões (RBAC)** | `products.view`, `products.edit`, `stock.view`, `stock.cost.view`, `stock.adjustment.create` | Ocultamento condicional de custo/margem baseado em `stock.cost.view` e ações restritas por permissão. | Blindar componentes de visualização de custo, preços de atacado e ações fiscais com as permissões canônicas. |

---

### 3. PLANO DE IMPLEMENTAÇÃO PASSO A PASSO (FASE 1)

#### Etapa 1: Backend Domain & DTOs
1. **Entidades**:
   - Ajustar [`Frame.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/Frame.cs) para incluir `MeasureB` e `Ed` (além de `Bridge`, `Temple`, `EyeSize`).
   - Ajustar [`ProductFiscalProfile.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/ProductFiscalProfile.cs) para incluir `Cest`, `OrigemMercadoria` (código 0 a 8), `NcmDescricao`, `CstCsosnPadrao`.
2. **DTOs & Query de Detalhes**:
   - Criar `ProductDetailResponseDto` no backend com:
     - Dados cadastrais (Identificação, Marca, Categoria, Coleção, Linha, Status, Tags).
     - Precificação e Margens (Preço Venda, Custo, Margem %, Markup %, Preço Mínimo, Preço Atacado).
     - Detalhes Ópticos (Polimórfico: `FrameDetailsDto` ou `LensDetailsDto` ou `ContactLensDetailsDto` ou `GenericAttributes`).
     - Lista de Códigos de Barras (`ProductBarcodeDto` com flags `is_primary`, `type`).
     - Perfil Fiscal (`ProductFiscalDto` com NCM, CEST, Origem, CFOP padrão).
     - Saldo de Estoque Multi-filial (`BranchStockSummaryDto` consolidado de `StockBalance`).
     - Fornecedores Vinculados (`ProductSupplierDto`).
   - Atualizar `GetById` em [`CatalogController.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Controllers/CatalogController.cs).

#### Etapa 2: Proxy API & Tipagens Frontend
1. Atualizar [`features/registry/entities/produtos/types.ts`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/features/registry/entities/produtos/types.ts) e [`schemas.ts`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/features/registry/entities/produtos/schemas.ts) com os tipos estritos de `ProductDetail`.
2. Atualizar o proxy [`app/api/cadastros/produtos/[id]/route.ts`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/api/cadastros/produtos/%5Bid%5D/route.ts) para preservar e entregar a estrutura enriquecida.

#### Etapa 3: Componentes de UI de Alta Performance & Visual WOW
1. **Header Enterprise**:
   - Breadcrumb, SKU/Código interno em destaque com botão de cópia rápida.
   - Badges de Status (Ativo, Inativo, Fora de Linha, Sob Encomenda) e Tipo de Produto (Armação, Lente Oftálmica, Lente de Contato, Solar, Acessório, Serviço).
   - Botões de Ação com RBAC: Editar, Duplicar, Imprimir Etiqueta de Código de Barras (ZPL/PDF preview), Histórico / Auditoria.
2. **Cards Superiores de KPI**:
   - Preço de Venda & Margem Operacional estimada (protegido por `stock.cost.view`).
   - Saldo Total em Estoque (Disponível, Reservado em OS, Em Trânsito).
   - Localização Física / Gaveta padrão.
3. **Abas Modulares Especializadas**:
   - **Aba 1: Visão Geral & Cadastro**:
     - Dados básicos, Marca, Coleção, Linha, Fabricante/Fornecedor principal, Descrição comercial e técnica.
     - Grade de Códigos de Barras (EAN-13, SKU de Fábrica, QR Code) com status e indicação de primário.
   - **Aba 2: Especificações Técnicas Ópticas (Dinâmica por Categoria)**:
     - **Se Armação / Solar**:
       - Esquema Gráfico SVG Interativo demonstrando: Aro (A), Altura (B), Ponte (DBL), Diagonal Maior (ED) e Haste.
       - Tabela de especificações: Formato (Retangular, Redondo, Gatinho, Aviador, etc.), Tipo de Aro (Fechado, Fio de Nylon, Três Peças/Balgriff), Material (Acetato, Titânio, Metal, TR-90, Injetado), Gênero, Curva Base.
     - **Se Lente Oftálmica**:
       - Tipo (Monofocal, Multifocal/Progressiva, Bifocal), Índice de Refração (1.50, 1.56, 1.60, 1.67, 1.74), Material (Resina, Policarbonato, Trivex, Cristal), Diâmetro, Adição (Mín/Máx), Tratamentos incluídos (AR, Filtro Azul, Fotossensível/Transitions, Polarizado), Garantia do fabricante.
     - **Se Outra Categoria**:
       - Atributos dinâmicos em formato chave-valor estruturado.
   - **Aba 3: Estoque Multi-filial & Kardex**:
     - Tabela por filial/loja: Saldo Físico, Reservado (OS em andamento), Disponível, Ponto de Pedido, Estoque Máximo.
     - Extrato recente de movimentações (Entradas de NF-e, Saídas por Venda/OS, Ajustes manuais autorizados).
   - **Aba 4: Fiscal & Tributário**:
     - NCM com descrição oficial, CEST, Código de Origem da Mercadoria (Nacional, Importação Direta, etc.), CFOP padrão interno/interestadual.
     - Alíquotas e regimes de tributação aplicáveis no cadastro base.
   - **Aba 5: Fornecedores & Histórico de Compras**:
     - Fornecedores homologados, código do produto no fabricante, última compra (Data, Preço de Custo, NF-e, Lead time).

#### Etapa 4: Validação, Testes & Homologação
1. Compilação do Backend (`dotnet build backend/OticaSaas.sln`).
2. Type-checking e lint do Frontend (`npm run build` ou `npx tsc --noEmit`).
3. Verificação com Browser Subagent para validar renderização visual, responsividade, SVG interativo e navegação de abas.
