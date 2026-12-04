# 05 — AUDITORIA DE ENDPOINTS, CONTROLLERS E HANDLERS BACKEND

**Projeto:** HB Vision X — ERP SaaS Multi-Tenant & Multi-Branch para Óticas  
**Snapshot / Branch:** `audit/snapshot-commit-2026-10-22` (Commit: `ff6e9e481d802f5566f65c46fad8289ea6fc0772`)  
**Data:** 22/10/2026  
**Total Físico Auditado:** 133 Controllers C# (.NET 10) + 283 Rotas BFF Next.js (`route.ts`)

---

## 1. CENSO EXATO DOS 133 CONTROLLERS DO BACKEND

O relatório inicial agrupou 112 controllers em categorias funcionais principais. A auditoria física detalhou a totalidade exata dos **133 controllers**, identificando explicitamente os 21 controllers complementares e suas responsabilidades arquiteturais:

### 1.1. Controllers de Infraestrutura, Migração e Validação (15 controllers em `Controllers/AdminSaas/`)
1. `AdminAuthController.cs`: Autenticação e MFA de operadores da plataforma SaaS.
2. `AdminBackupValidationController.cs`: Verificação de integridade e checksum de backups lógicos e físicos.
3. `AdminBackupsController.cs`: Execução e agendamento de dumps de banco de dados.
4. `AdminBillingController.cs`: Painel financeiro consolidado de assinaturas Asaas.
5. `AdminCeoControlPlaneController.cs`: Centro de controle executivo (MRR, Churn, ARR, Health Score).
6. `AdminCouponsController.cs`: Gestão de cupons promocionais para aquisição de novos tenants.
7. `AdminDashboardController.cs`: Métricas em tempo real de requisições e conexões ativas.
8. `AdminFinancialValidationController.cs`: Validação de reconciliação financeira entre Asaas e banco.
9. `AdminMigrationValidationController.cs`: Teste em dry-run de migrations em bancos de staging.
10. `AdminMigrationsController.cs`: Aplicação assistida de scripts DDL.
11. `AdminObservabilityController.cs`: Logs centralizados e rastreamento de erros.
12. `AdminObservabilityValidationController.cs`: Verificação de integridade de telemetria e OpenTelemetry.
13. `AdminTenantsController.cs`: Gestão administrativa do ciclo de vida dos inquilinos.
14. `AdminTrustReleaseController.cs`: Liberação do Modo Confiança e desbloqueio temporário.
15. `AdminUsersController.cs` (Saas): Gestão de usuários internos da equipe HB Vision X.

### 1.2. Mapeamento da Ordem de Serviço em Subpastas
16. `OS/OpticalServiceOrdersController.cs`: Gestão do ciclo de vida da OS óptica (prescrição, montagem e laboratório).

### 1.3. Os 4 Controllers Declarados como APIs Especiais
17. `CommissionsApi.cs`: Endpoints de cálculo e liquidação de comissões de vendedores.
18. `ConventionsApi.cs`: Regras de descontos por convênios e parcerias empresariais.
19. `GiftCardsApi.cs`: Emissão e resgate de vales-presente no PDV.
20. `SalesGoalsApi.cs`: Metas mensais de vendas por atendente e por filial.

### 1.4. Controllers Especializados do ERP (113 controllers na raiz `Controllers/`)
- **Vendas e Atendimento (8):** `SalesController.cs`, `SalesOrdersController.cs`, `QuotesController.cs`, `PdvOperatorsController.cs`, `SellerProfilesController.cs`, `ReturnsController.cs`, `DiscountApprovalController.cs`, `DiscountTablesController.cs`.
- **Estoque Enterprise V3 (10):** `StockController.cs`, `StockAlertsController.cs`, `StockAuditController.cs`, `StockImportController.cs`, `StockInventoryController.cs`, `InventoryController.cs`, `PurchaseOrdersController.cs`, `PurchaseReceiptsController.cs`, `PurchaseFinancialPlanController.cs`, `SupplierInvoicesController.cs`.
- **Financeiro da Loja (14):** `FinancialController.cs`, `FinanceCashSessionsController.cs`, `FinancialBudgetController.cs`, `FinancialForecastController.cs`, `FinancialPeriodCloseController.cs`, `FinancialApprovalController.cs`, `FinancialDashboardController.cs`, `FinancialReportsHubController.cs`, `DreController.cs`, `TreasuryLiquidityController.cs`, `ReconciliationController.cs`, `PurchaseReconciliationsController.cs`, `PurchaseReconciliationWorkflowController.cs`, `CollectionController.cs`.
- **Cadastros e Catálogo Técnico (12):** `CustomersController.cs`, `CatalogController.cs`, `MasterDataCatalogController.cs`, `DoctorsController.cs`, `PrescriptionsController.cs`, `ProfessionsController.cs`, `OriginsController.cs`, `CustomerTagsController.cs`, `CustomerGroupsController.cs`, `CustomerBlocksController.cs`, `CustomerCreditLimitsController.cs`, `CustomerConsentController.cs`.
- **CRM e Inteligência (6):** `CrmController.cs`, `CustomerClvController.cs`, `CommunicationDashboardController.cs`, `CommunicationGovernanceController.cs`, `CustomerTrackingController.cs`, `CustomerAgreementLinksController.cs`.
- **Fiscal e Tributário (11):** `FiscalDocumentsController.cs`, `FiscalNfceController.cs`, `FiscalCertificatesController.cs`, `FiscalSeriesController.cs`, `FiscalSettingsController.cs`, `FiscalProviderSettingsController.cs`, `FiscalJobsController.cs`, `FiscalFilesController.cs`, `FiscalDocumentCancelController.cs`, `FiscalDocumentDownloadsController.cs`, `FiscalDashboardController.cs`.
- **Segurança, Usuários e RBAC (14):** `AuthController.cs`, `UsersController.cs`, `PermissionsController.cs`, `BranchesController.cs`, `TenantsController.cs`, `CompanyProfileController.cs`, `EnterpriseAdminGroupsController.cs`, `EnterpriseAdminUserSecurityController.cs`, `AdminSecurityPoliciesController.cs`, `AdminSessionsController.cs`, `AdminPermissionChangesController.cs`, `AdminEffectiveAccessController.cs`, `AuthEffectiveAccessController.cs`, `LgpdController.cs`.
- **Portal do Cliente e Mobile (4):** `CustomerPortalController.cs`, `CustomerPortalAuthController.cs`, `CustomerMobileController.cs`, `CustomerCommercialContextController.cs`.
- **Webhooks e Integrações (5):** `PaymentWebhooksController.cs`, `WebhooksAsaasController.cs`, `WebhookController.cs`, `EcosystemController.cs`, `HardeningController.cs`.
- **Relatórios e Telemetria (9):** `ReportsController.cs`, `CommercialReportsController.cs`, `CommercialPricingController.cs`, `CommercialDashboardController.cs`, `DashboardController.cs`, `TelemetryController.cs`, `SystemHealthController.cs`, `AdminDataMigrationsController.cs`, `AdminDataMigrationTemplatesController.cs`.

---

## 2. AUDITORIA DA CAMADA BFF NEXT.JS (`app/api/**/route.ts`)

- **Total de Rotas BFF:** 283 rotas.
- **Mecanismo de Encaminhamento:** Todas as rotas utilizam a biblioteca centralizada `fetchBackendJson` ou `fetchBackendRaw` em `app/api/_proxy/backendFetch.ts`.
- **Isolamento de Segurança:**
  - Extração do token JWT dos cookies HTTP-only da sessão.
  - Injeção obrigatória dos headers `X-Tenant-Id` e `X-Branch-Id` derivados de forma soberana do payload do token, impossibilitando que o frontend force dados de outra ótica.
  - Injeção do header de rastreamento `X-Correlation-Id` em 100% das chamadas.
- **Achado Crítico de Idempotência no BFF:**
  - O endpoint de finalização de vendas (`/api/sales/[id]/complete`) repassa o body da requisição, mas o backend C# busca o `Idempotency-Key` no header HTTP. Se o frontend não enviar explicitamente o header `Idempotency-Key` no fetch para o BFF, e o BFF não repassar esse header específico para o backend C#, o backend recai na geração de um `Guid.NewGuid()`.
  - **Ação Obrigatória:** O BFF deve repassar expressamente o header `Idempotency-Key` recebido da tela, e o frontend deve gerá-lo de forma estável por tentativa de checkout.

---

## 3. MATRIZ DE SEGURANÇA E AUTORIZAÇÃO DOS ENDPOINTS

| Endpoint | Método | Permissão Exigida (`RequirePermission`) | Tenant Scope | Verificação de Filial |
|---|:---:|---|:---:|:---:|
| `/api/sales` | POST | `Permissions.Sales.Create` | Obrigatório | Sim (`sale.BranchId`) |
| `/api/sales/{id}/complete` | POST | `Permissions.Sales.Complete` | Obrigatório | Sim (Caixa da Filial) |
| `/api/quotes/{id}/convert-to-sale` | POST | `Permissions.Quotes.Manage` | Obrigatório | Sim (`quote.BranchId`) |
| `/api/stock/adjust` | POST | `Permissions.Stock.Manage` | Obrigatório | Sim (`balance.BranchId`) |
| `/api/stock/transfers` | POST | `Permissions.Stock.Manage` | Obrigatório | Sim (Origem e Destino) |
| `/api/financial/receivables/{id}/pay` | POST | `Permissions.Financial.Manage` | Obrigatório | Sim (`receivable.BranchId`) |
| `/api/optical-service-orders` | POST | `Permissions.WorkOrders.Create` | Obrigatório | Sim (`order.BranchId`) |
| `/api/admin/trust-release` | POST | `AdminPolicy.TrustRelease` | Plataforma SaaS | N/A (Escopo Global) |
