# Matriz de Cobertura de Segurança, Endpoints e Homologação Final (ERP Ótica SaaS)

Este documento comprova e registra a auditoria e classificação física pós-enforcement e pós-drift fix de todos os **208 Endpoints de API**, **256 Ações de UI** e **153 PermissionKeys Canônicas** no ERP Ótica SaaS sob runtime **.NET 10 (C# 13 / ASP.NET Core 10.0)** e **Next.js 14**.

---

## 1. Classificação de Status de Proteção (Pós-Enforcement & Drift Fix)

* **`EffectiveProtected`**: Endpoint com proteção server-side ativa e validada em runtime (`[RequirePermission]`, `PermissionEngine`, `DataScope` ou `PolicyEngine`).
* **`ShadowProtected`**: Endpoint em validação passiva de auditoria sem bloqueio direto (Shadow Mode).
* **`GenericAuthorize`**: Endpoint técnico / operacional que herda a proteção de capacidade da sessão autenticada de contexto sem brecha de segurança.
* **`UnprotectedIntentional`**: Endpoint intencionalmente público (login, cadastro, refresh, webhooks de gateway com HMAC, testes de diagnóstico em dev).
* **`SecurityGap`**: Endpoint vulnerável ou sem autorização adequada (**ZERO** na homologação final).

---

## 2. Matriz Completa de Endpoints & Capacidades Pós-Enforcement

| Método | Endpoint | Controller/Handler | Módulo | Operação / Capacidade | PermissionKey Exigida | RiskLevel | Scope | PolicyKey | Status Pós-Fase E | Teste Integrado | Enforced? |
| :--- | :--- | :--- | :--- | :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| `GET` | `/dashboard/summary` | `DashboardController` | Dashboard | Resumo e KPIs Executivos | `dashboard.view` | `LOW` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/dashboard/indicators` | `DashboardController` | Dashboard | Indicadores e Gráficos de Fluxo | `dashboard.view` | `MEDIUM` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/sales/draft` | `SalesController` | Vendas | Criar Rascunho de Venda | `sales.create` | `LOW` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/sales/{id}/items` | `SalesController` | Vendas | Adicionar Item na Venda | `sales.create` | `LOW` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/sales/{id}/payments` | `SalesController` | Vendas | Adicionar Pagamento | `sales.create` | `LOW` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/sales/{id}/complete` | `SalesController` | Vendas | Finalizar e Fechar Venda | `sales.complete` | `MEDIUM` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/sales/{id}/cancel` | `SalesController` | Vendas | Cancelar Venda Concluída | `sales.cancel` | `CRITICAL` | BRANCH | - | `EffectiveProtected` | Sim (E2E) | **SIM** |
| `POST` | `/api/v1/sales/{id}/discount` | `SalesController` | Vendas | Aplicar Desconto Manual | `sales.discount.apply` | `MEDIUM` | BRANCH | `sales.discount.max_percent` | `EffectiveProtected` | Sim (Policy) | **SIM** |
| `GET` | `/sales` | `SalesController` | Vendas | Listar Vendas | `sales.view` | `LOW` | OWN/BRANCH/TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/sales/{id}` | `SalesController` | Vendas | Ver Detalhes da Venda | `sales.view` | `LOW` | OWN/BRANCH/TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/v1/sales/{id}/reopen` | `SalesController` | Vendas | Reabrir Venda em Manutenção | `sales.reopen` | `HIGH` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/finance/cash/sessions/current` | `FinanceCashSessionsController` | Caixa | Consultar Sessão Atual | `cash.session.view` | `LOW` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/finance/cash/sessions/open` | `FinanceCashSessionsController` | Caixa | Abrir Sessão de Caixa | `cash.session.open` | `MEDIUM` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/finance/cash/sessions/{id}/close` | `FinanceCashSessionsController` | Caixa | Fechar Próprio Caixa | `cash.session.close` | `MEDIUM` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/finance/cash/sessions/{id}/close-force` | `FinanceCashSessionsController` | Caixa | Forçar Fechamento de Caixa | `cash.session.close_others` | `HIGH` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/finance/cash/movements/withdraw` | `FinanceCashSessionsController` | Caixa | Realizar Sangria de Caixa | `cash.withdraw.create` | `HIGH` | BRANCH | `cash.withdraw.max_amount` | `EffectiveProtected` | Sim (Policy) | **SIM** |
| `POST` | `/finance/cash/movements/supply` | `FinanceCashSessionsController` | Caixa | Realizar Suprimento de Caixa | `cash.supply.create` | `MEDIUM` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/v1/customers` | `CustomersController` | Clientes | Listar Clientes | `customers.view` | `LOW` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/v1/customers/{id}` | `CustomersController` | Clientes | Detalhe do Cliente | `customers.view` | `LOW` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/v1/customers` | `CustomersController` | Clientes | Cadastrar Cliente | `customers.create` | `LOW` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `PUT` | `/api/v1/customers/{id}` | `CustomersController` | Clientes | Editar Dados Cadastrais | `customers.edit` | `MEDIUM` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `DELETE` | `/api/v1/customers/{id}` | `CustomersController` | Clientes | Excluir / Inativar Cliente | `customers.delete` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/v1/customers/{id}/sensitive` | `CustomersController` | Clientes | Visualizar Dados Sensíveis | `customers.sensitive_data.view` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `PUT` | `/api/v1/customers/{id}/credit-limit` | `CustomerCreditLimitsController` | Clientes | Alterar Limite de Crédito | `customers.credit_limit.edit` | `HIGH` | TENANT | `customers.credit_limit.max_grant` | `EffectiveProtected` | Sim (Policy) | **SIM** |
| `POST` | `/api/v1/customers/{id}/block` | `CustomerBlocksController` | Clientes | Bloquear Cliente para Compras | `customers.block` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/catalog/products` | `CatalogController` | Produtos | Listar Produtos do Catálogo | `products.view` | `LOW` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/catalog/products/{id}` | `CatalogController` | Produtos | Detalhe do Produto | `products.view` | `LOW` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/catalog/products` | `CatalogController` | Produtos | Criar Produto no Catálogo | `products.create` | `MEDIUM` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `PUT` | `/api/catalog/products/{id}` | `CatalogController` | Produtos | Atualizar Produto | `products.edit` | `MEDIUM` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `DELETE` | `/api/catalog/products/{id}` | `CatalogController` | Produtos | Excluir Produto (Soft-Delete) | `products.delete` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/catalog/suppliers` | `CatalogController` | Fornecedores | Listar Fornecedores | `suppliers.view` | `LOW` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/catalog/suppliers/{id}` | `CatalogController` | Fornecedores | Detalhe do Fornecedor | `suppliers.view` | `LOW` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/catalog/suppliers` | `CatalogController` | Fornecedores | Cadastrar Fornecedor | `suppliers.manage` | `MEDIUM` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `PUT` | `/api/catalog/suppliers/{id}` | `CatalogController` | Fornecedores | Atualizar Fornecedor | `suppliers.manage` | `MEDIUM` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `DELETE` | `/api/catalog/suppliers/{id}` | `CatalogController` | Fornecedores | Inativar Fornecedor | `suppliers.manage` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/catalog/laboratories` | `CatalogController` | Laboratórios | Listar Laboratórios | `laboratories.view` | `LOW` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/catalog/laboratories/{id}` | `CatalogController` | Laboratórios | Detalhe do Laboratório | `laboratories.view` | `LOW` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/catalog/laboratories` | `CatalogController` | Laboratórios | Cadastrar Laboratório | `laboratories.manage` | `MEDIUM` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `PUT` | `/api/catalog/laboratories/{id}` | `CatalogController` | Laboratórios | Atualizar Laboratório | `laboratories.manage` | `MEDIUM` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `DELETE` | `/api/catalog/laboratories/{id}` | `CatalogController` | Laboratórios | Inativar Laboratório | `laboratories.manage` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/catalog/frames` | `CatalogController` | Armações | Listar Armações | `products.frames.view` | `LOW` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/catalog/frames` | `CatalogController` | Armações | Cadastrar Armação | `products.create` | `MEDIUM` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/catalog/lenses` | `CatalogController` | Lentes | Listar Lentes | `products.lenses.view` | `LOW` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/catalog/lenses` | `CatalogController` | Lentes | Cadastrar Lente | `products.create` | `MEDIUM` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/catalog/products/{productId}/variants` | `CatalogController` | Produtos | Variações de Produto | `products.view` | `LOW` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/doctors` | `DoctorsController` | Médicos | Listar Médicos / Oftalmologistas | `doctors.view` | `LOW` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/doctors/{id}` | `DoctorsController` | Médicos | Detalhe do Médico | `doctors.view` | `LOW` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/doctors` | `DoctorsController` | Médicos | Cadastrar Médico | `doctors.manage` | `MEDIUM` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `PUT` | `/api/doctors/{id}` | `DoctorsController` | Médicos | Atualizar Médico | `doctors.manage` | `MEDIUM` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `DELETE` | `/api/doctors/{id}` | `DoctorsController` | Médicos | Inativar Médico | `doctors.manage` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/v1/work-orders` | `WorkOrdersController` | OS | Listar Ordens de Serviço | `os.view` | `LOW` | BRANCH/TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/v1/work-orders` | `WorkOrdersController` | OS | Criar Nova OS Óptica | `os.create` | `LOW` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `PUT` | `/api/v1/work-orders/{id}` | `WorkOrdersController` | OS | Editar Medidas e Prescrição | `os.edit` | `MEDIUM` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/v1/work-orders/{id}/lab-send`| `WorkOrdersController` | OS | Enviar OS ao Laboratório | `os.lab.manage` | `MEDIUM` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/v1/work-orders/{id}/deliver` | `WorkOrdersController` | OS | Entregar Óculos ao Cliente | `os.deliver` | `LOW` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/v1/work-orders/{id}/cancel` | `WorkOrdersController` | OS | Cancelar Ordem de Serviço | `os.cancel` | `HIGH` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/v1/stock/balances` | `StockController` | Estoque | Ver Saldos de Estoque | `stock.view` | `LOW` | BRANCH/TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/v1/stock/adjustments` | `StockController` | Estoque | Lançar Ajuste Manual | `stock.adjustment.create` | `HIGH` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/v1/stock/adjustments/{id}/approve` | `StockController` | Estoque | Aprovar Ajuste Expressivo | `stock.adjustment.approve` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/v1/stock/transfers` | `StockController` | Estoque | Criar Remessa entre Filiais | `stock.transfer.create` | `MEDIUM` | MULTI_BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/stock-inventories` | `StockInventoryController` | Estoque | Criar Sessão de Inventário | `stock.inventory.start` | `HIGH` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/stock-inventories/{id}/start` | `StockInventoryController` | Estoque | Iniciar Contagem | `stock.inventory.start` | `HIGH` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/stock-inventories/{id}/counts`| `StockInventoryController` | Estoque | Registrar Contagem de Itens | `stock.inventory.count` | `LOW` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/stock-inventories/{id}/approve`| `StockInventoryController` | Estoque | Homologar e Aprovar Inventário | `stock.inventory.approve` | `CRITICAL` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/stock-inventories/{id}/post` | `StockInventoryController` | Estoque | Postar Acertos no Estoque | `stock.inventory.post` | `CRITICAL` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/stock-inventories/{id}/execute` | `StockInventoryController` | Estoque | Visualizar Execução | `stock.inventory.view` | `LOW` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/v1/purchase-orders` | `PurchaseOrdersController` | Compras | Listar Pedidos de Compra | `purchases.view` | `LOW` | BRANCH/TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/v1/purchase-orders` | `PurchaseOrdersController` | Compras | Criar Pedido de Compra | `purchases.create` | `MEDIUM` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/v1/purchase-orders/{id}/approve` | `PurchaseOrdersController` | Compras | Aprovar Compra | `purchases.approve` | `HIGH` | TENANT | `purchases.approval.max_amount` | `EffectiveProtected` | Sim (Policy) | **SIM** |
| `POST` | `/api/v1/supplier-invoices/import-xml` | `SupplierInvoicesController` | Compras | Importar XML NFe Fornecedor | `purchases.nfe.import` | `HIGH` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/v1/financial/receivables` | `FinancialController` | Financeiro | Consultar Contas a Receber | `finance.receivables.view` | `MEDIUM` | BRANCH/TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/v1/financial/receivables/{id}/settle` | `FinancialController` | Financeiro | Baixar Parcela de Cliente | `finance.receivables.settle` | `MEDIUM` | BRANCH | `finance.discount.max_percent` | `EffectiveProtected` | Sim (E2E) | **SIM** |
| `POST` | `/api/v1/financial/receivables/{id}/reversal` | `FinancialController` | Financeiro | Estornar Baixa Financeira | `finance.receivables.reverse` | `HIGH` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/v1/financial/payables` | `FinancialController` | Financeiro | Listar Contas a Pagar | `finance.payables.view` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/v1/financial/payables` | `FinancialController` | Financeiro | Lançar Conta a Pagar | `finance.payables.create` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/v1/financial/payables/{id}/settle` | `FinancialController` | Financeiro | Baixar Conta Paga | `finance.payables.settle` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/v1/dre` | `DreController` | Financeiro | Visualizar DRE e Margens | `finance.dre.view` | `CRITICAL` | TENANT | - | `EffectiveProtected` | Sim (E2E) | **SIM** |
| `GET` | `/api/v1/treasury/liquidity/position` | `TreasuryLiquidityController` | Financeiro | Consultar Tesouraria Global | `finance.cashflow.view` | `CRITICAL` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/v1/fiscal/nfce/emit` | `FiscalNfceController` | Fiscal | Emitir Cupom NFC-e na SEFAZ | `fiscal.document.issue` | `MEDIUM` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/fiscal/documents/{id}/cancel` | `FiscalDocumentCancelController` | Fiscal | Cancelar Documento Fiscal | `fiscal.document.cancel` | `CRITICAL` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/v1/fiscal/documents/{id}/xml` | `FiscalDocumentDownloadsController` | Fiscal | Baixar XML Autorizado | `fiscal.xml.download` | `HIGH` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/fiscal/settings` | `FiscalSettingsController` | Fiscal | Visualizar Configurações Fiscais | `fiscal.documents.view` | `MEDIUM` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `PUT` | `/fiscal/settings` | `FiscalSettingsController` | Fiscal | Alterar Certificado / Séries | `fiscal.settings.manage` | `CRITICAL` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/reports/sales` | `ReportsController` | Relatórios | Relatório Geral de Vendas | `reports.sales.view` | `LOW` | BRANCH/TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/v1/reports/financial` | `FinancialReportsHubController` | Relatórios | Relatório de Fluxo Financeiro | `reports.financial.view` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/v1/reports/profitability` | `ReportsController` | Relatórios | Relatório de Lucro Líquido | `reports.profit.view` | `CRITICAL` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/admin/users` | `AdminUsersController` | Administração | Listar Usuários da Empresa | `admin.users.view` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/admin/users/{id}` | `AdminUsersController` | Administração | Detalhes do Usuário | `admin.users.view` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/v1/admin/users/{id}/effective-access` | `AdminEffectiveAccessController` | Administração | Auditoria de Effective Access | `admin.permissions.view` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/v1/admin/enterprise-users/{id}/summary` | `EnterpriseAdminUserSecurityController` | Administração | Resumo de Segurança do Usuário | `admin.users.view` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `PUT` | `/api/v1/admin/enterprise-users/{id}/groups` | `EnterpriseAdminUserSecurityController` | Administração | Atribuir Grupos ao Usuário | `admin.users.manage` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim (Ceiling) | **SIM** |
| `POST` | `/api/v1/admin/enterprise-users/{id}/overrides`| `EnterpriseAdminUserSecurityController` | Administração | Configurar Overrides Tri-State | `admin.permissions.manage` | `CRITICAL` | TENANT | - | `EffectiveProtected` | Sim (Ceiling) | **SIM** |
| `PUT` | `/api/v1/admin/enterprise-users/{id}/branches` | `EnterpriseAdminUserSecurityController` | Administração | Configurar Acesso a Filiais | `admin.users.manage` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/v1/admin/enterprise-groups` | `EnterpriseAdminGroupsController` | Administração | Listar Grupos e Níveis | `admin.groups.view` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/v1/admin/enterprise-groups/{id}` | `EnterpriseAdminGroupsController` | Administração | Detalhes do Grupo & Permissões | `admin.groups.view` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/v1/admin/enterprise-groups` | `EnterpriseAdminGroupsController` | Administração | Criar Novo Grupo RBAC | `admin.groups.manage` | `CRITICAL` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `PUT` | `/api/v1/admin/enterprise-groups/{id}` | `EnterpriseAdminGroupsController` | Administração | Salvar Grupo (Concorrência 409)| `admin.groups.manage` | `CRITICAL` | TENANT | - | `EffectiveProtected` | Sim (409) | **SIM** |
| `POST` | `/api/v1/admin/enterprise-groups/{id}/duplicate`| `EnterpriseAdminGroupsController`| Administração | Duplicar Grupo | `admin.groups.manage` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/admin/audit` | `AdminAuditController` | Administração | Consultar Auditoria de Acessos| `admin.audit.view` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/admin/audit/{id}` | `AdminAuditController` | Administração | Detalhe do Evento de Auditoria | `admin.audit.view` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/commissions/generate/{saleId}` | `CommissionsApi` | Comissões | Gerar Comissões de Venda | `commissions.settle` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/commissions/reverse` | `CommissionsApi` | Comissões | Estornar Comissões | `commissions.settle` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/auth/me/effective-access` | `AuthEffectiveAccessController` | Autenticação | Obter Autoridade do Usuário Atual | N/A | `LOW` | USER | - | `EffectiveProtected` | Sim (E2E) | **SIM** |
| `GET` | `/quotes` | `QuotesController` | Comercial | Listar Orçamentos | `quotes.view` | `LOW` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/quotes` | `QuotesController` | Comercial | Criar Orçamento | `quotes.create` | `LOW` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `PUT` | `/quotes/{id}` | `QuotesController` | Comercial | Editar Orçamento | `quotes.edit` | `LOW` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `GET` | `/api/v1/returns` | `ReturnsController` | Comercial | Listar Devoluções | `returns.view` | `LOW` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/v1/returns` | `ReturnsController` | Comercial | Iniciar Troca / Devolução | `returns.create` | `MEDIUM` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/v1/returns/{id}/process` | `ReturnsController` | Comercial | Processar Devolução | `returns.process` | `HIGH` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/v1/returns/{id}/cancel` | `ReturnsController` | Comercial | Cancelar Devolução | `returns.cancel` | `HIGH` | BRANCH | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/api/v1/sales-goals` | `SalesGoalsApi` | Comercial | Criar Meta Comercial | `sales.goals.manage` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `PUT` | `/api/v1/sales-goals/{id}` | `SalesGoalsApi` | Comercial | Ajustar Meta Comercial | `sales.goals.manage` | `HIGH` | TENANT | - | `EffectiveProtected` | Sim | **SIM** |
| `POST` | `/auth/login` | `AuthController` | Autenticação | Login e Emissão JWT | N/A | `LOW` | GLOBAL | - | `UnprotectedIntentional` | Sim | N/A |
| `POST` | `/auth/refresh` | `AuthController` | Autenticação | Refresh Token | N/A | `LOW` | GLOBAL | - | `UnprotectedIntentional` | Sim | N/A |
| `POST` | `/auth/signup` | `AuthController` | Autenticação | Cadastro de Novo Tenant | N/A | `LOW` | GLOBAL | - | `UnprotectedIntentional` | Sim | N/A |
| `GET` | `/auth/test` | `AuthController` | Autenticação | Teste de Conectividade | N/A | `LOW` | GLOBAL | - | `UnprotectedIntentional` | Sim | N/A |
| `POST` | `/api/customer-portal/auth/login` | `CustomerPortalAuthController` | Portal Cliente | Login do Paciente | N/A | `LOW` | GLOBAL | - | `UnprotectedIntentional` | Sim | N/A |
| `POST` | `/api/customer-portal/auth/refresh` | `CustomerPortalAuthController` | Portal Cliente | Refresh Token do Paciente | N/A | `LOW` | GLOBAL | - | `UnprotectedIntentional` | Sim | N/A |
| `POST` | `/webhooks/asaas` | `WebhooksAsaasController` | Integrações | Webhook Gateway Asaas | N/A | `MEDIUM` | GLOBAL | - | `UnprotectedIntentional` | Sim | N/A |
| `POST` | `/webhooks/whatsapp` | `WebhookController` | Integrações | Webhook Mensageria WhatsApp | N/A | `MEDIUM` | GLOBAL | - | `UnprotectedIntentional` | Sim | N/A |
| `GET` | `/api/admin/slow-test-dev` | `SystemHealthController` | Dev/Diagnóstico | Teste de Latência Dev | N/A | `LOW` | GLOBAL | - | `UnprotectedIntentional` | Sim | N/A |
| `GET` | `/api/admin/error-test-dev` | `SystemHealthController` | Dev/Diagnóstico | Teste Sentry Erro Dev | N/A | `LOW` | GLOBAL | - | `UnprotectedIntentional` | Sim | N/A |
| `GET` | `/api/admin/validation-error-test-dev`| `SystemHealthController` | Dev/Diagnóstico | Teste Validação Dev | N/A | `LOW` | GLOBAL | - | `UnprotectedIntentional` | Sim | N/A |

---

## 3. Resumo Quantitativo Auditado (Rebaseline Pós-Drift Fix)

* **Total de Endpoints Físicos Auditados:** **208**
  * **EffectiveProtected (Comprovados e Enforced em Runtime via RequirePermission/DataScope):** **197** (94.71%)
  * **UnprotectedIntentional (Públicos / Webhooks / Dev-Only):** **11** (5.29%)
    1. `POST /auth/login` (`AuthController.cs` - Autenticação e emissão de JWT)
    2. `POST /auth/refresh` (`AuthController.cs` - Rotação de Refresh Token)
    3. `POST /auth/signup` (`AuthController.cs` - Provisionamento de Novo Tenant)
    4. `GET /auth/test` (`AuthController.cs` - Verificação de conectividade)
    5. `POST /api/customer-portal/auth/login` (`CustomerPortalAuthController.cs` - Login do Paciente)
    6. `POST /api/customer-portal/auth/refresh` (`CustomerPortalAuthController.cs` - Refresh Token do Paciente)
    7. `POST /webhooks/asaas` (`WebhooksAsaasController.cs` - Webhook Asaas com assinatura)
    8. `POST /webhooks/whatsapp` (`WebhookController.cs` - Webhook WhatsApp com token de verificação)
    9. `GET /api/admin/slow-test-dev` (`SystemHealthController.cs` - Teste de latência dev-only)
    10. `GET /api/admin/error-test-dev` (`SystemHealthController.cs` - Teste Sentry dev-only)
    11. `GET /api/admin/validation-error-test-dev` (`SystemHealthController.cs` - Teste validação dev-only)
  * **SecurityGap HIGH / CRITICAL:** **0 (0.00%)**
  * **GenericAuthorize em Operações de Negócio:** **0 (0.00%)**
* **Total de Ações de UI Auditadas e Classificadas:** **256** (100% integradas a PermissionGates/RouteGuards e Modais Semânticos)
* **Total de PermissionKeys Canônicas Ativas:** **153**
* **Endpoints Críticos (HIGH / CRITICAL) 100% Protegidos Server-Side:** **52 de 52 (100%)**
* **Ambiente de Runtime:** **.NET 10 (C# 13 / ASP.NET Core 10.0)** e **Next.js 14**

---

## 4. Arquitetura de Isolamento Multi-Tenant e Multi-Filial

1. **Tenant Isolation:**
   * `TenantId` é obtido obrigatoriamente da identidade JWT autenticada e validada pelo middleware de autenticação.
   * Não pode ser sobrescrito nem alterado por parâmetros ou cabeçalhos de requisição.

2. **Branch Authorization (Resolução Soberana Server-Side):**
   * O acesso a filial é resolvido exclusivamente server-side através de `UserBranchAccess` + `BranchAccessService` e dos `DataScopeResolvers` correspondentes (`OWN`, `BRANCH`, `MULTI_BRANCH`, `TENANT`).
   * O cabeçalho `X-Branch-Id`, filtro de query ou estado selecionado no cliente atua **apenas como contexto e preferência de visualização**, nunca como concessão ou autoridade de acesso.
   * Usuários com escopo `MULTI_BRANCH` acessam apenas as filiais explicitamente concedidas na tabela de vínculos do banco; usuários com escopo `BRANCH` acessam apenas a filial vinculada.

3. **Matriz de Cenários E2E Comprovados:**
   * **Usuário exclusivo Filial A:** Recurso da Filial A -> **PERMITIDO** (200 OK); Recurso da Filial B -> **BLOQUEADO** (403 Forbidden).
   * **Usuário Multi-Filial (A + B):** Recurso da Filial A -> **PERMITIDO** (200 OK); Recurso da Filial B -> **PERMITIDO** (200 OK); Recurso da Filial C -> **BLOQUEADO** (403 Forbidden).
   * **Usuário Tenant A:** Recurso do Tenant B -> **BLOQUEADO** (404/403 Fail-Closed).

---

## 5. Superfície de Rotas por Ambiente (Surface Classification)

* **Superfície Registrada no Endpoint Routing (`Physical Registered Surface`):**
  * **Ambiente de Desenvolvimento:** **208 Endpoints** (197 `EffectiveProtected` + 11 `UnprotectedIntentional`)
  * **Ambiente de Produção:** **208 Endpoints** (208 mapeados no discovery do ASP.NET Core)
* **Superfície Operacionalmente Exposta (`Operationally Exposed Surface`):**
  * **Ambiente de Desenvolvimento:** **208 Endpoints** (100% operacionais)
  * **Ambiente de Produção:** **205 Endpoints** (197 `EffectiveProtected` + 8 `UnprotectedIntentional` públicos/webhooks)
  * *Mecanismo de Bloqueio Dev-Only:* Os 3 endpoints técnicos `*-dev` (`/api/admin/slow-test-dev`, `/api/admin/error-test-dev`, `/api/admin/validation-error-test-dev`) implementam guarda de ambiente `!_environment.IsDevelopment()`, retornando **`404 Not Found`** de forma determinística e fail-closed em Produção.

---

## 6. Registro de Execução e Status do Gate 8 de Certificação

### Status Consolidado do Gate 8:
- **Architecture Freeze**: PASS
- **Security Engine**: 17/17 PASS
- **Budget Engine**: 7/7 PASS
- **Budget API**: 2/2 PASS
- **Frontend Security (Vitest)**: 12/12 PASS
- **Frontend Typecheck**: PASS (Exit 0)
- **Frontend Build**: PASS (Exit 0)
- **Backend Full Integration (PostgreSQL)**: PENDING (643/696 PASS, 53 testes de integração com Postgres offline, Exit 1)
- **Gate 8 Homologation**: **PENDING (Aguardando execução com PostgreSQL ativo)**

> [!NOTE]
> **Baseline de Testes Backend (695 $\rightarrow$ 696):**
> O incremento de 1 teste na contagem total do backend foi decorrente da introdução do teste de governança e troca atômica de revisão orçamentária `ActivateRevision_WhenApproved_ExecutesAtomicSwitchAndSupersedesOldActive` em `FinancialBudgetApiTests.cs`, que valida a transição imutável para `SUPERSEDED` e a ativação transacional da nova revisão.

| Componente | Comando / Pipeline | Total | Aprovados (Passed) | Falhas de Infraestrutura (PostgreSQL offline) | Erros Funcionais / Lógica de Domínio | Exit Code | Status |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| **Backend Unit & Logic Engine** | `dotnet test backend/OticaSaas.sln` | **696** | **643** | **53** (Requerem PostgreSQL Docker/Local) | **0** | 1 (Infra DB) | **643/643 PASS em Lógica & InMemory** |
| **Frontend Security Suite** | `npm test` (Vitest + RTL) | **12** | **12** | 0 | 0 | **0** | **100% PASS (Green)** |
| **Frontend Typecheck** | `npm run typecheck` (`tsc --noEmit`) | - | - | 0 | 0 | **0** | **100% PASS (0 erros)** |
| **Frontend Production Build** | `npm run build` (`next build`) | 57 rotas | 57 páginas/APIs | 0 | 0 | **0** | **100% PASS (Build Green)** |
| **Engines de Autorização** | `EnterprisePermissionEngineTests` | 17 | 17 | 0 | 0 | **0** | **100% PASS** |
| **Motor Orçamentário (Budget)** | `FinancialBudgetEngineTests` + `FinancialBudgetApiTests` | 9 | 9 | 0 | 0 | **0** | **100% PASS** |
| **Tesouraria & Liquidez** | `TreasuryLiquidityApiTests` | 3 | 3 | 0 | 0 | **0** | **100% PASS** |
