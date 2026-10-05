# DIAGNÓSTICO DE AUDITORIA & PLANO DE IMPLEMENTAÇÃO: EVOLUÇÃO ENTERPRISE DO CADASTRO DE PRODUTOS (DETALHES)

## 1. RESUMO EXECUTIVO DO DIAGNÓSTICO (FASE 0)

Com base na auditoria profunda do repositório, nos requisitos do varejo óptico brasileiro e nas especificações de negócio, levantamos a matriz de GAP entre o estado atual e o estado Enterprise almejado para a tela `Cadastro > Produtos > Detalhes` (`/cadastros/produtos/[id]`).

### Matriz de Diagnóstico (GAP Matrix)

| Dimensão / Módulo | Estado Atual (Existe e Correto) | Estado Atual (Existe mas Requer Evolução) | Faltante (A Implementar) |
|---|---|---|---|
| **Domínio Óptico & Armações** | Entidade `Frame` mapeada com `Model`, `Color`, `Material`, `Gender`, `Shape`, `Bridge`, `Temple`, `EyeSize`. Snapshot em OS existente (`ServiceOrderFrame`). | `Frame` só possui medidas básicas (Aro, Ponte, Haste). Falta mapear formalmente `MeasureB` (altura vertical B) e `Ed` (maior diagonal ED) no produto para paridade 100% com OS. | **Visual Schematics Dinâmico de Medidas Ópticas (A, B, DBL, ED, Haste)** com visualizador SVG interativo e responsivo. |
| **Domínio Óptico & Lentes** | Entidade `Lens` mapeada com `Manufacturer`, `Line`, `LensType`, `Index`, `Material`, tratamentos básicos (Blue, Photo, Polarized, AR). | Interface web atual não expõe tratamentos avançados nem diâmetro/cilindro/esferas típicos de blocos ou tabelas de surfaçagem. | **Grid Óptico Especializado de Lentes & Blocos** com design de lente, índice de refração, campo de visão, garantia e tratamentos integrados. |
| **Identificadores & GTIN** | Entidade `ProductBarcode` com unicidade por tenant. | O frontend trata códigos de forma genérica em string/array simples. | Validação canônica de **Check-digit GS1 (EAN-13, EAN-8, UPC, DUN-14)** com preservação de zeros à esquerda, múltiplos códigos por produto (unidade, caixa, fardo) com identificação de primário. |
| **Fiscal / Tributário** | Entidade `ProductFiscalProfile` com `Ncm`, `CfopSaidaInterna`. | Campos fiscais isolados e misturados no formulário geral; falta separação entre classificação cadastral permanente vs alíquotas operacionais. | **Painel Fiscal Especializado**: NCM com máscara/validação, CEST, Origem da Mercadoria (0 a 8), CST/CSOSN padrão, PIS/COFINS e alerta de desoneração/ST. |
| **Estoque V2 & Kardex** | Ledger canônico no backend (`StockBalance`, `StockMovement`, `StockAdjustment`). | A tela de detalhes web atual (`[id]/page.tsx`) possui simulação mock em memória que somava estoque diretamente sem bater no ledger real do backend. | **Aba Kardex / Movimentações Reais**: Leitura direta do Ledger de Estoque V2 multi-filial (`/api/stock`), cálculo de saldo disponível, reservado e bloqueado, e histórico auditável com autor, tipo de movimento e documento de origem. |
| **Fornecedores & Compras** | Entidades `Supplier` e `ProductSupplier` no backend. | Associação de múltiplos fornecedores por produto não é exibida nem enriquecida no detalhe. | **Aba Fornecedores & Histórico de Compras**: Tabela de fornecedores homologados, código no fornecedor, custo de última compra e tempo de reposição (lead time). |
| **Controle de Acesso (RBAC)** | Catálogo de permissões canônicas em `PERMISSION_CATALOG.md` (`products.view`, `products.edit`, `stock.cost.view`, `pricing.manage`, etc.). | Algumas abas e ações na tela de produto não respeitam granularmente permissões de custo/preço e ajustes. | **Controle Fino de Renderização por Permissão**: Ocultação de custos e margens para quem não possui `stock.cost.view`, bloqueio de ações de edição para quem não tem `products.edit`. |

---

## 2. PLANO DETALHADO DE IMPLEMENTAÇÃO (FASE 1)

### Fase 2: Backend, Domínio e APIs (.NET / EF Core)
1. **Evolução de Entidades de Domínio**:
   - `Frame.cs`: Adicionar propriedades complementares de medição óptica (`MeasureB`, `Ed`) para total compatibilidade com ordens de serviço (`ServiceOrderFrame`).
   - `ProductFiscalProfile.cs`: Adicionar `Cest`, `OrigemMercadoria` (int 0..8), `CstCsosnPadrao`, `BeneficioFiscal`.
2. **Criação de DTO Enriquecido (`ProductDetailEnterpriseDto`)**:
   - Agregação completa de `Product`, `Category`, `Brand`, `Collection`, `Frame` (se armação), `Lens` (se lente), `Barcodes` (lista de GTINs com flag `IsPrimary`), `FiscalProfile`, `StockSummary` (saldos por filial obtidos de `StockBalance`), e `Suppliers`.
3. **Novos Endpoints em `CatalogController.cs`**:
   - `GET /api/catalog/products/{id}/details`: Retorna a árvore completa do produto enriquecida para a tela de visualização/edição.
   - `GET /api/catalog/products/{id}/movements`: Retorna o extrato de Kardex real do produto direto da tabela `StockMovement`.
   - `POST /api/catalog/products/{id}/barcodes`: Gerenciamento de múltiplos códigos de barras com validação de formato e unicidade.

### Fase 3: Camada de Integração Next.js / BFF
1. **Proxy API Routes**:
   - Atualizar `/app/api/cadastros/produtos/[id]/route.ts` para servir o DTO enriquecido sem perdas de payload óptico, fiscal ou de estoque.
   - Adicionar endpoint proxy para extrato de estoque `/app/api/cadastros/produtos/[id]/movimentacoes/route.ts`.
2. **Utilitários de Domínio**:
   - `lib/validators/gs1.ts`: Validador canônico de dígitos verificadores GS1 (EAN-13, EAN-8, UPC, DUN-14) garantindo tipo `string` com zeros à esquerda.
   - `features/registry/entities/produtos/types.ts`: Atualização das tipagens TypeScript com todos os campos ópticos, fiscais e de estoque.

### Fase 4: Frontend & Experiência Enterprise (Next.js / React)
1. **Cabeçalho Executivo do Produto (Sticky Header)**:
   - Badge de Status (Ativo, Inativo, Descontinuado), SKU, Tipo de Produto (Armação, Lente, Solar, Acessório, Contato, etc.).
   - Métricas de topo: Preço de Venda, Markup/Margem (protegido por permissão), Saldo Físico Total, Saldo Disponível (Descontadas reservas).
   - Botões de Ação: Editar, Gerar Etiqueta, Imprimir Ficha Técnica, Clonar, Ações Rápidas de Estoque.
2. **Mecanismo Dinâmico por Categoria**:
   - **Para Armações (`Frame`)**: Card de Especificações Técnicas Ópticas com **Visualizador Técnico Ilustrado (SVG)** exibindo as cotas (Aro A, Altura B, Ponte DBL, Maior Diagonal ED e Comprimento da Haste), além de material, formato, gênero e tipo de aro.
   - **Para Lentes (`Lens`)**: Card de Propriedades Ópticas (Tipo de desenho, Índice de refração, Tratamentos antirreflexo, Proteção UV, Filtro Azul, Fotossensível, Polarizado, Diâmetro e Garantia).
   - **Para Outros Produtos**: Layout limpo e contextual sem campos ópticos desnecessários.
3. **Abas Especializadas do Produto**:
   - **Aba 1: Visão Geral & Dados Básicos**: Identificação, Descrição detalhada, Marca/Grife, Coleção, Categoria, Dimensões e Embalagem, Códigos de Barras / GTINs múltiplos.
   - **Aba 2: Estoque & Kardex Real**: Saldos consolidados por Filial/Localização, Tabela de Kardex com histórico real de movimentações (Entradas, Saídas, Ajustes, Vendas, Devoluções) conectado ao backend.
   - **Aba 3: Precificação & Custos**: Preço de Custo, Custos Adicionais (Frete/Impostos), Margem de Lucro Desejada, Preço de Venda à Vista e a Prazo, Regras de Desconto Máximo (respeitando `stock.cost.view`).
   - **Aba 4: Fiscal & Tributário**: Dados cadastrais fixos (NCM, CEST, Origem) separados de regras operacionais de saída, indicativo de Substituição Tributária.
   - **Aba 5: Fornecedores & Histórico de Compras**: Lista de fornecedores vinculados, código de referência do fornecedor, prazos e histórico de compras.
   - **Aba 6: Auditoria & Logs**: Histórico de alterações (OCC, data de criação, última modificação e autor).

### Fase 5: Testes, Validação e Homologação
1. Testes unitários dos validadores GS1 e schemas de payload.
2. Testes de integração de endpoints backend `.NET`.
3. Verificação de permissões RBAC e segurança multi-tenant.
