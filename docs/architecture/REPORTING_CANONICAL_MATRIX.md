# Catálogo Canônico de Relatórios & Matriz de Cobertura 43 $\rightarrow$ 7 Centrais

Este documento consolida a arquitetura analítica do ERP Ótica SaaS, mapeando integralmente os **43 domínios canônicos de relatórios** nas **7 Centrais Analíticas**, com garantia de integridade histórica via **Snapshots de Venda** e isolamento por **DataScope** e **RBAC**.

---

## 1. Princípios de Arquitetura Analítica

1. **Sem Multiplicação Desnecessária de Telas**: Os 43 domínios operam como **visões analíticas, filtros facetados e cortes dimensionais** dentro das 7 Centrais Especializadas no Sidebar.
2. **Imutabilidade Histórica via Snapshots**:
   - Vendas concluídas utilizam as colunas `BrandIdSnapshot`, `BrandNameSnapshot`, `ModelIdSnapshot`, `TaxonomyNodeIdSnapshot`, `ColorIdSnapshot`, `ShapeIdSnapshot`, `GenderIdSnapshot`, `CollectionIdSnapshot` e a tabela `SaleItemAttributeSnapshots` (para materiais e tratamentos).
   - Reclassificar um produto hoje no Master Data **jamais altera o histórico** de faturamento de marcas e categorias passadas.
3. **Contrato Padrão de Requisição e Resposta**:
   - **Filtros Comuns**: `startDate`, `endDate`, `branchId` (ou lista de filiais do escopo), `q`, `page`, `pageSize`, `sortBy`, `sortDirection`.
   - **Resposta Canônica**: `summary` (KPIs), `rows` (dados tabulares), `pagination`, `totals`, `appliedFilters`, `availableDimensions`, `generatedAt`.
4. **RBAC & Mascaramento de Custo**:
   - Visualização do relatório (`reports.sales.view`, `reports.stock.view`) **não faz bypass de sigilo comercial**.
   - Colunas de Custo Cadastral (`Cost`), CMV e Margem Bruta só são preenchidas se o usuário tiver `reports.profit.view` ou `pricing.manage`. Caso contrário, os campos retornam mascarados (`null` / ocultos).
5. **DataScope Multitenant**:
   - `TenantId` é sempre extraído do contexto autenticado via JWT (`TenantUserResolver`), nunca de parâmetros da URL.
   - `BranchScopeResolver` garante o isolamento entre Matriz e Filiais permitidas (`Local` vs `Group` vs `All`).

---

## 2. Matriz de Cobertura Integral (43 Domínios $\rightarrow$ 7 Centrais)

| # | Domínio Canônico | Central Analítica no Sidebar | Rota Canônica | RouteStatus | Status Implementação | Fonte Primária / Dataset | Fonte Histórica | PermissionKey Requerida | Principais Dimensões | Principais Métricas | Target de Drill-down | Suporte Exportação |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| **01** | **Gestão Executiva / BI** | 1. Gestão & BI | `/relatorios/bi` | PLANNED | MAPPED | `Sales`, `SaleItems`, `FinancialReceivables` | Snapshots `SaleItem` | `reports.sales.view`, `sales.cost.view` | Filial, Período, Canal, Vendedor | Faturamento, Ticket Médio, Margem, Metas | Central Comercial filtrada | XLSX, CSV, PDF |
| **02** | **Clientes** | 3. Clientes & CRM | `/relatorios/clientes` | IMPLEMENTED | IMPLEMENTED | `Customers`, `Sales` | `Sale.CustomerId`, Histórico | `reports.sales.view`, `customers.view` | Cliente, Cidade, UF, Convênio | Qtd Compras, Ticket, Recência, LTV | Ficha do Cliente (`/cadastros/clientes/{id}`) | XLSX, CSV |
| **03** | **CLV / CRM** | 3. Clientes & CRM | `/relatorios/clientes` | IMPLEMENTED | MAPPED | `Customers`, Cohorts de Venda | Histórico de Compras | `reports.sales.view`, `customers.view` | Cohort (Mês 1ª Compra), Segmento RFM | CLV Médio, Taxa Recompra, Churn Risk | Análise Cohort detalhada | XLSX, CSV |
| **04** | **Produtos / Catálogo** | 2. Vendas & Comercial | `/relatorios/comercial` | IMPLEMENTED | IMPLEMENTED | `Products`, `SaleItems`, Master Data | Snapshot + Master Data | `reports.sales.view`, `products.view` | Tipo, Marca, Grupo, Subgrupo, NCM | Qtd Itens, Cadastro Incompleto | Detalhe do Produto (`/cadastros/produtos/{id}`) | XLSX, CSV |
| **05** | **Análise Comercial por Produto**| 2. Vendas & Comercial | `/relatorios/comercial` | IMPLEMENTED | IMPLEMENTED | `SaleItems`, `Sales` | `SaleItem.ProductId`, Snapshots | `reports.sales.view` | Produto, Marca, Modelo, Formato | Qtd Vendida, Faturamento, Curva ABC | Vendas com o Produto | XLSX, CSV |
| **06** | **Vendas** | 2. Vendas & Comercial | `/relatorios/comercial` | IMPLEMENTED | HOMOLOGATED | `Sales`, `SalePayments` | Snapshots `Sale` | `reports.sales.view` | Filial, Vendedor, Forma Pgto, Dia/Hora | Total Vendido, Descontos, Ticket Médio | Detalhes da Venda (`SaleModal`) | XLSX, CSV, PDF |
| **07** | **Orçamentos** | 2. Vendas & Comercial | `/relatorios/comercial` | IMPLEMENTED | MAPPED | `Budgets` (Orçamentos) | Histórico de Orçamentos | `sales.view`, `reports.sales.view` | Vendedor, Filial, Status | Qtd Emitidos, Conversão %, Valor Médio | Orçamento de Origem | XLSX, CSV |
| **08** | **Pedidos** | 2. Vendas & Comercial | `/relatorios/comercial` | IMPLEMENTED | MAPPED | `Orders` / Pedidos PDV | Snapshots do Pedido | `sales.view`, `reports.sales.view` | Status, Filial, Cliente | Lead Time Pedido, Pendências | Pedido Específico | XLSX, CSV |
| **09** | **PDV / Balcão** | 2. Vendas & Comercial | `/relatorios/comercial` | IMPLEMENTED | MAPPED | `Sales`, `CashSessions` | Snapshots Balcão | `sales.view`, `cash.view` | Terminal, Operador, Turno | Cupons Emitidos, Descontos Balcão | Sessão de Caixa | XLSX, CSV |
| **10** | **Caixa** | 6. Financeiro & DRE | `/relatorios/financeiro` | IMPLEMENTED | MAPPED | `CashSessions`, `CashMovements` | Auditoria de Caixa | `reports.financial.view`, `cash.view` | Operador, Filial, Turno | Saldo Inicial, Sangrias, Quebra de Caixa | Extrato da Sessão | XLSX, CSV, PDF |
| **11** | **Ordens de Serviço Óptica** | 5. Laboratório & OS | `/relatorios/laboratorio` | PLANNED | MAPPED | `ServiceOrders` (OS) | Prescrição & Snapshots OS | `reports.os.view`, `laboratories.view` | Laboratório, Tipo Lente, Status | Volume OS, SLA Médio, Atrasadas | Visualizador da OS (`/comercial/ordens-servico/{id}`) | XLSX, CSV |
| **12** | **Montagem / Laboratório / TV** | 5. Laboratório & OS | `/relatorios/laboratorio` | PLANNED | MAPPED | `ServiceOrderSteps`, `Workshops` | Timestamps de Etapas | `reports.os.view`, `laboratories.view` | Técnico, Laboratório Externo | Tempo Médio Montagem, Retrabalhos | Fila do Kanban de Laboratório | XLSX, CSV |
| **13** | **Estoque — Posição** | 4. Estoque & Suprimentos | `/relatorios/estoque` | IMPLEMENTED | IMPLEMENTED | `StockBalances` (projeção/estado atual canônico), `Products` | Saldo Físico Real | `reports.stock.view` | Filial, Depósito, Categoria, Marca | Saldo Físico, Reservado, Disponível | Kardex do Produto | XLSX, CSV |
| **14** | **Estoque — Giro e Cobertura** | 4. Estoque & Suprimentos | `/relatorios/estoque` | IMPLEMENTED | MAPPED | `StockBalances`, `SaleItems` | Consumo Histórico | `reports.stock.view` | Curva ABC, Dias sem Venda | Giro de Estoque, Cobertura em Dias | Sugestão de Reposição | XLSX, CSV |
| **15** | **Kardex / Movimentações** | 4. Estoque & Suprimentos | `/relatorios/estoque` | IMPLEMENTED | MAPPED | `StockMovements` (ledger histórico imutável) | Imutabilidade Kardex | `reports.stock.view`, `stock.movements.view`| Tipo Movimento, Doc Origem, Usuário | Qtd Entrada, Qtd Saída, Saldo Final | Documento de Origem (NF-e/OS) | XLSX, CSV |
| **16** | **Inventário** | 4. Estoque & Suprimentos | `/relatorios/estoque` | IMPLEMENTED | MAPPED | `InventoryCounts`, `InventoryItems` | Contagens Realizadas | `reports.stock.view` | Filial, Auditor, Categoria | Acuracidade %, Sobras, Perdas em R$ | Termo de Inventário | XLSX, CSV |
| **17** | **Reservas de Estoque** | 4. Estoque & Suprimentos | `/relatorios/estoque` | IMPLEMENTED | MAPPED | `StockReservations` | Reservas de OS/Venda | `reports.stock.view` | Origem (Venda/OS), Filial | Qtd Reservada, Reservas Expiradas | Venda/OS Vinculada | XLSX, CSV |
| **18** | **Transferências** | 4. Estoque & Suprimentos | `/relatorios/estoque` | IMPLEMENTED | MAPPED | `StockTransfers` | Guias de Trânsito | `reports.stock.view` | Origem $\rightarrow$ Destino | Qtd em Trânsito, Divergência Entrega | Guia de Transferência | XLSX, CSV |
| **19** | **Ajustes de Estoque** | 4. Estoque & Suprimentos | `/relatorios/estoque` | IMPLEMENTED | MAPPED | `StockAdjustments` | Log de Ajuste | `reports.stock.view` | Motivo de Perda/Ajuste, Usuário | Valor dos Ajustes (+ / -) | Detalhe do Ajuste | XLSX, CSV |
| **20** | **Compras** | 4. Estoque & Suprimentos | `/relatorios/estoque` | IMPLEMENTED | MAPPED | `PurchaseOrders`, `Invoices` | Pedidos de Compra | `reports.stock.view` | Fornecedor, Comprador, Status | Valor Comprado, Lead Time Real, Desvios | Pedido de Compra | XLSX, CSV |
| **21** | **Fornecedores** | 4. Estoque & Suprimentos | `/relatorios/estoque` | IMPLEMENTED | MAPPED | `Suppliers`, `PurchaseOrders` | Histórico Fornecimento | `reports.stock.view` | Fornecedor, Marca Representada | Taxa de Atendimento, Preço Médio | Ficha do Fornecedor | XLSX, CSV |
| **22** | **Contas a Receber** | 6. Financeiro & DRE | `/relatorios/financeiro` | IMPLEMENTED | IMPLEMENTED | `FinancialReceivables` | Histórico Títulos | `reports.financial.view` | Faixa de Atraso (Aging), Cliente, Filial | Títulos em Aberto, Inadimplência % | Título no Financeiro | XLSX, CSV, PDF |
| **23** | **Contas a Pagar** | 6. Financeiro & DRE | `/relatorios/financeiro` | IMPLEMENTED | IMPLEMENTED | `FinancialPayables` | Títulos a Pagar | `reports.financial.view` | Fornecedor, Centro Custo, Vencimento | Saldo Vencido, Próximos Vencimentos | Título a Pagar | XLSX, CSV, PDF |
| **24** | **Fluxo de Caixa** | 6. Financeiro & DRE | `/relatorios/financeiro` | IMPLEMENTED | MAPPED | `CashFlowLedgers`, `Receivables`, `Payables` | Conciliação Real x Proj | `reports.financial.view` | Período (Dia/Sem/Mês), Filial, Conta | Saldo Inicial, Entradas, Saídas, Saldo Final | Lançamentos da Conta | XLSX, CSV, PDF |
| **25** | **DRE / Resultado** | 6. Financeiro & DRE | `/relatorios/financeiro` | IMPLEMENTED | IMPLEMENTED | `Sales`, `FinancialLedgers`, CMV | Competência Contábil | `reports.financial.view`, `sales.cost.view` | Filial, Grupo de Contas | Receita Líquida, CMV, Lucro Operacional | Razão Analítico | XLSX, CSV, PDF |
| **26** | **Conciliação Bancária** | 6. Financeiro & DRE | `/relatorios/financeiro` | IMPLEMENTED | MAPPED | `BankStatements`, `CashSessions` | Extrato OFX/API | `reports.financial.view` | Conta Bancária, Adquirente de Cartão | Lançamentos Conciliados, Divergências | Sessão / Extrato | XLSX, CSV |
| **27** | **Aprovações Financeiras** | 6. Financeiro & DRE | `/relatorios/financeiro` | IMPLEMENTED | MAPPED | `ApprovalRequests` (Descontos, Estornos) | Log de Decisão | `reports.financial.view`, `admin.access` | Aprovador, Alçada, Tipo de Exceção | Qtd Solicitações, SLA Decisão, Rejeitadas | Solicitação Original | XLSX, CSV |
| **28** | **Fiscal** | 7. Fiscal & Auditoria | `/relatorios/fiscal-auditoria` | PLANNED | MAPPED | `FiscalDocuments`, `FiscalEvents` | XML SEFAZ / NFC-e | `reports.sales.view` | CFOP, NCM, Filial Emissora, Status | Faturamento Tributado, Cancelamentos | XML / DANFE | XML, CSV, PDF |
| **29** | **Trocas e Devoluções** | 2. Vendas & Comercial | `/relatorios/comercial` | IMPLEMENTED | MAPPED | `SaleReturns`, `Sales` | Venda Origem x Devolução | `reports.sales.view` | Motivo de Troca, Vendedor, Marca | Qtd Devolvida, Crédito Gerado | Venda Original | XLSX, CSV |
| **30** | **Comissões** | 2. Vendas & Comercial | `/relatorios/comercial` | IMPLEMENTED | MAPPED | `SellerCommissions`, `Sales` | Regra Vigente na Venda | `reports.commissions.view`, `reports.sales.view` | Vendedor, Período, Status Pagamento | Comissão Gerada, Liberada, Estornada | Extrato do Vendedor | XLSX, CSV, PDF |
| **31** | **Metas** | 1. Gestão & BI | `/relatorios/bi` | PLANNED | MAPPED | `CommercialGoals`, `Sales` | Meta Fixada x Realizado | `reports.sales.view` | Filial, Vendedor, Categoria | % Atingido, Gap para Meta, Projeção | Detalhe do Vendedor | XLSX, CSV |
| **32** | **Convênios** | 3. Clientes & CRM | `/relatorios/clientes` | IMPLEMENTED | MAPPED | `CustomerAgreements`, `Sales` | Regra do Convênio | `reports.sales.view` | Empresa Conveniada, Filial | Faturamento Subsidiado, Desconto Médio | Fatura de Convênio | XLSX, CSV |
| **33** | **Vale-Presente** | 2. Vendas & Comercial | `/relatorios/comercial` | IMPLEMENTED | MAPPED | `GiftCards`, `GiftCardMovements` | Log de Emissão e Resgate | `reports.sales.view` | Filial Emissora, Filial Resgate | Vales Ativos, Saldo a Resgatar, Expirados | Movimentações do Vale | XLSX, CSV |
| **34** | **Pricing / Precificação** | 2. Vendas & Comercial | `/relatorios/comercial` | IMPLEMENTED | MAPPED | `Products`, `PriceHistories` | Histórico de Preços | `pricing.tables.view`, `products.view` | Tabela de Preço, Categoria, Marca | Margem Média, Markup Praticado | Tabela de Preço | XLSX, CSV |
| **35** | **Promoções / Descontos** | 2. Vendas & Comercial | `/relatorios/comercial` | IMPLEMENTED | MAPPED | `Sales`, `DiscountAuthorizations` | Desconto Aplicado no Item | `reports.sales.view` | Campanha Promocional, Autorizador | Total Descontos, Impacto na Margem | Venda com Desconto | XLSX, CSV |
| **36** | **Master Data / Qualidade** | 7. Fiscal & Auditoria | `/relatorios/fiscal-auditoria` | PLANNED | MAPPED | `Products`, Master Data Lookups | Integridade de Schema | `products.categories.manage`, `products.view` | Entidade Canônica (Marca/Modelo/Cor) | Itens sem FK, Itens Legados não Classificados | Cadastro do Produto | XLSX, CSV |
| **37** | **Permissões Enterprise** | 7. Fiscal & Auditoria | `/relatorios/fiscal-auditoria` | PLANNED | MAPPED | `UserPermissions`, `SecurityAuditEvents` | Matriz RBAC Vigente | `admin.audit.view`, `admin.permissions.view` | Perfil de Acesso, Usuário, Domínio | Total de Usuários por Alçada, Overrides | Ficha do Usuário | XLSX, CSV, PDF |
| **38** | **Auditoria de Operações**| 7. Fiscal & Auditoria | `/relatorios/fiscal-auditoria` | PLANNED | MAPPED | `AuditLogs`, Concurrency Records | Trilha Imutável de Auditoria | `admin.audit.view` | Operador, Entidade Auditada, Ação | Criações, Alterações, Exclusões, Conflitos OCC | Timeline da Entidade | XLSX, CSV |
| **39** | **Usuários / Operação** | 1. Gestão & BI | `/relatorios/bi` | PLANNED | MAPPED | `AuditLogs`, `Sales`, `WorkOrders` | Produtividade por Turno | `admin.users.view`, `reports.sales.view` | Operador / Colaborador, Filial | Vendas por Hora, Atendimentos, Estornos | Histórico Operacional | XLSX, CSV |
| **40** | **Filiais / Multiempresa** | 1. Gestão & BI | `/relatorios/bi` | PLANNED | MAPPED | `Branches`, `Sales`, `StockBalances` | Consolidador Multi-filial | `admin.branches.manage`, `reports.sales.view` | Filial, Região | Faturamento Filial, Share %, Margem | Painel da Filial | XLSX, CSV |
| **41** | **Rentabilidade Transversal**| 1. Gestão & BI | `/relatorios/bi` | PLANNED | MAPPED | Projeção `SaleItems` + `ProductCost` | Snapshots + Custo na Venda | `sales.cost.view` | Marca, Categoria, Cliente, Vendedor | Receita, CMV, Margem de Contribuição % | Detalhe do Grupo | XLSX, CSV |
| **42** | **Relatórios de Exceção** | Em cada Central + 1. BI | `/relatorios/bi` | PLANNED | MAPPED | Regras de Negócio e Ruptura | Alertas e Desvios | `reports.sales.view`, `reports.stock.view` | Tipo de Exceção (Preço Zerado, Ruptura) | Qtd Desvios Críticos, Risco Financeiro | Registro Inconsistente | XLSX, CSV |
| **43** | **Integridade Técnica** | 7. Fiscal & Auditoria | `/relatorios/fiscal-auditoria` | PLANNED | MAPPED | Health Checks, Migrations, Sync Logs | Logs de Integração e SEFAZ | `admin.audit.view`, `admin.integrations.manage`| Componente de Sistema, Status Conector | Erros de Transmissão, Jobs com Falha | Log de Execução | JSON, CSV |h Checks, Migrations, Sync Logs | Logs de Integração e SEFAZ | `admin.audit.view`, `admin.integrations.manage`| Componente de Sistema, Status Conector | Erros de Transmissão, Jobs com Falha | Log de Execução | JSON, CSV |

---

## 3. Catálogo Canônico de Métricas e Fórmulas

Todas as centrais consomem as mesmas definições matemáticas:

1. **`GrossRevenue` (Faturamento Bruto)**: $\sum (\text{Quantity} \times \text{UnitPrice})$.
2. **`DiscountAmount` (Total de Descontos)**: $\sum \text{DiscountValue}$.
3. **`NetRevenue` (Receita Líquida)**: $\text{GrossRevenue} - \text{DiscountAmount}$.
4. **`COGS` (Custo das Mercadorias Vendidas - CMV)**: $\sum (\text{Quantity} \times \text{ItemUnitCostSnapshot})$.
5. **`GrossProfit` (Lucro Bruto)**: $\text{NetRevenue} - \text{COGS}$.
6. **`GrossMargin` (Margem Bruta %)**: $(\text{GrossProfit} / \text{NetRevenue}) \times 100$ *(se $\text{NetRevenue} > 0$)*.
7. **`AverageTicket` (Ticket Médio)**: $\text{NetRevenue} / \text{SalesCount}$ *(vendas completadas)*.
8. **`Markup` (Markup Praticado %)**: $((\text{UnitPrice} - \text{Cost}) / \text{Cost}) \times 100$.
9. **`InventoryCoverageDays` (Cobertura em Dias)**: $\text{CurrentStock} / \text{AverageDailySales}$.

---

## 4. Dimensões de Agrupamento Dinâmico ("Analisar por")

O motor do relatório de Vendas e Comercial `/relatorios/comercial` expõe agrupamento dinâmico server-side pelas seguintes dimensões canônicas:

- `none` (Lista cronológica de vendas)
- `product` (Por Produto)
- `brand` (Por Marca - via `BrandNameSnapshot`)
- `model` (Por Modelo - via `ModelCodeSnapshot`)
- `category` (Por Categoria / Taxonomia - via `TaxonomyPathSnapshot`)
- `color` (Por Cor - via `ColorNameSnapshot`)
- `shape` (Por Formato - via `ShapeNameSnapshot`)
- `gender` (Por Gênero - via `GenderNameSnapshot`)
- `seller` (Por Vendedor)
- `branch` (Por Filial)
- `paymentMethod` (Por Meio de Pagamento)
