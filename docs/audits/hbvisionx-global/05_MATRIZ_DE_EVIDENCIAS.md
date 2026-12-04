# HBVisionX — 05 Matriz de Evidências Técnicas
**Relacionamento entre Páginas, Arquivos, Endpoints, Testes e Persistência**

---

| Módulo / Domínio | Arquivo Frontend (Next.js) | Controller / Endpoint (.NET) | Suíte de Testes (.NET / Vitest) | Entidade & Migrations |
|---|---|---|---|---|
| **Dashboard** | `app/(app)/dashboard/page.tsx` | `DashboardController.cs` | Vitest / `OticaSaas.Api.Tests` | Multi-Tenant Data |
| **Clientes** | `app/(app)/cadastros/clientes/page.tsx` | `CustomersController.cs` | `security.test.tsx` | `Customer.cs`, Migration 2026* |
| **Produtos** | `app/(app)/cadastros/produtos/page.tsx` | `CatalogController.cs` | `ProductDetailsEnterprise.test.tsx` | `Product.cs`, Migration 2026* |
| **PDV / Caixa** | `app/(app)/pdv/balcao/page.tsx`, `financeiro/caixa` | `SalesController.cs`, `FinanceCashSessionsController.cs` | `tsk01_fechamento_cego_contraprova.spec.ts` | `CashSession.cs`, `Sale.cs` |
| **Ordens de Serviço** | `app/(app)/comercial/ordens-servico/page.tsx` | `WorkOrdersController.cs` | `OpticalServiceOrderGatePersistenceTests.cs` | `OpticalServiceOrder.cs` |
| **Estoque** | `app/(app)/estoque/geral/page.tsx`, `minimo`, `giro` | `StockController.cs`, `InventoryController.cs` | `turnover-page.test.tsx`, `replenishment-page.test.tsx` | `StockItem.cs`, `StockMovement.cs` |
| **Compras** | `app/(app)/compras/pedidos-compra/page.tsx` | `PurchaseOrdersController.cs` | `OticaSaas.Application.UnitTests` | `PurchaseOrder.cs`, `PurchaseReceipt.cs` |
| **Financeiro** | `app/(app)/financeiro/contas-receber/page.tsx`, `dre` | `FinancialController.cs`, `DreController.cs` | `productFinancials.test.ts` | `ReceivableAccount.cs`, `PayableAccount.cs` |
| **Fiscal** | `app/(app)/fiscal/documentos/page.tsx` | `FiscalDocumentsController.cs` | `NfceDanfePrint.test.tsx` | `FiscalDocument.cs`, `FiscalSeries.cs` |
| **CRM** | `app/(app)/crm/carteira-clientes/page.tsx` | `CrmController.cs`, `CustomerClvController.cs` | `ReportingAnalytics.test.tsx` | `CustomerInteraction.cs` |
| **Relatórios** | `app/(app)/relatorios/bi/page.tsx`, `comercial` | `ReportsController.cs`, `CommercialReportsController.cs` | `reporting-integration.test.ts` | Reporting Views & Data Warehouse |
| **Administração** | `app/(app)/administracao/permissoes/page.tsx` | `AdminPermissionsController.cs` | `session-jwt-isolation.test.ts` | `Permission.cs`, `UserGroup.cs` |
| **Configurações** | `app/(app)/settings/page.tsx`, `company`, `branches` | `SettingsCompanyController.cs`, `BranchesController.cs` | Gate09 Regression Suite | `Company.cs`, `Branch.cs` |

---

## Observações de Arquitetura

1. **Frontend:** Next.js 14/15 com App Router estruturado sob `app/(app)/`.
2. **Backend:** ASP.NET Core (.NET 10.0), arquitetura limpa (Domain, Application, Infrastructure, Api).
3. **Persistência & Migrations:** 236 migrations executáveis em Entity Framework Core com isolamento rígido de tenant e filial.
4. **Governança de Acesso:** 153 chaves canônicas de permissão mapeadas no `Sidebar.tsx` e validadas nos Controllers via `[RequirePermission]`.

