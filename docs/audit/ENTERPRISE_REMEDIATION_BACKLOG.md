# HBVisionX — Enterprise Remediation Backlog (Priorizado)

> Derivado exclusivamente de [`MODULE_AUDIT_MATRIX.csv`](./MODULE_AUDIT_MATRIX.csv) e [`OPERATIONAL_JOURNEYS_MATRIX.csv`](./OPERATIONAL_JOURNEYS_MATRIX.csv).
> **Regra de execução:** nenhum item P2/P3 deve ser iniciado enquanto houver bloqueio P0 aberto na jornada correspondente.

---

## Bloqueios P0 (18 itens — Liberação Bloqueada)

| Ordem | ID | Gate | Módulo | Problema Concreto | Arquivos / Alvos Principais | Critério de Aceite |
| :---: | :---: | :---: | :--- | :--- | :--- | :--- |
| 1 | `AUD-044` | Gate 01 | Banco de Dados | Drift crítico: 48 tabelas no `ModelSnapshot` ausentes no `otica_dev`, 3 tabelas no DB fora do snapshot (`staff_mfa_*`, `service_order_lab_trackings`), 6 migrations órfãs | `backend/src/OticaSaas.Infrastructure/Migrations/*` | Snapshot e PostgreSQL 100% alinhados; migration validada em DB isolado; zero tabelas faltantes |
| 2 | `AUD-005` | Gate 01 | Segurança/Auth | Tabelas `staff_mfa_credentials` e `staff_mfa_sessions` fora do `AppDbContextModelSnapshot.cs` | `AppDbContext.cs`; `Migrations/AppDbContextModelSnapshot.cs` | Entidades MFA mapeadas no snapshot e login+MFA validado ponta a ponta |
| 3 | `AUD-006` | Gate 01 | Segurança/RBAC | 6 BFFs `/api/admin/*` com prefix mismatch (`/api/admin` vs `/admin`) + 15 BFFs com fallback `_access/storage` | `AdminProfilesController.cs`, `AdminSessionsController.cs`, `AdminPermissionChangesController.cs`, `AdminSecurityPoliciesController.cs`, `AdminDemoController.cs`, `app/api/admin/**/route.ts` | Todos os controllers admin aceitando `api/admin/...`; fallback `_access/storage` removido; 0 retornos 403/404 indevidos para Diretor |
| 4 | `AUD-007` | Gate 01 | Segurança/RBAC | 61 controllers (365 endpoints) sem `[RequirePermission]`; 5 controllers com role hardcoding; 154 vs 153 PermissionKeys | `Controllers/**/*.cs`, `Security/Permissions.cs`, `features/admin/rbac/canonicalPermissions.ts` | 100% endpoints protegidos com `[RequirePermission]` ou política explícita; zero `Roles = "..."` hardcoded; catálogo 1:1 |
| 5 | `AUD-008` | Gate 01 | Multi-Tenant | 54 tabelas sem `tenant_id` no schema `public` | Schema PostgreSQL + `AppDbContext.cs` | Matriz formal separando tabelas globais de plataforma vs tenant-scoped; `tenant_id` aplicado onde devido + teste de isolamento |
| 6 | `AUD-016` | Gate 03 | Compras | `PurchaseOrdersController` (15/15 endpoints) sem `[RequirePermission]`; fallback mock no frontend | `PurchaseOrdersController.cs`, `app/(app)/compras/pedidos-compra/page.tsx` | RBAC aplicado nos 15 endpoints; mock removido; auditoria gravada |
| 7 | `AUD-017` | Gate 03 | Compras | `SupplierInvoicesController` (11/11) e `PurchaseReconciliationsController` (11/11) sem `[RequirePermission]`; mocks em recebimentos; CP incompleto | `SupplierInvoicesController.cs`, `PurchaseReconciliationsController.cs`, `app/(app)/compras/recebimentos/**` | RBAC aplicado; mocks removidos; recebimento gera Kardex + Contas a Pagar atomicamente |
| 8 | `AUD-021` | Gate 04 | Comercial | `QuotesController` (11/11) sem `[RequirePermission]` | `QuotesController.cs` | `[RequirePermission]` nos 11 endpoints + teste de conversão Orçamento → Venda |
| 9 | `AUD-024` | Gate 04 | PDV | Links quebrados `/pdv/historico` e `/pdv/pedidos` (404) na Sidebar | `components/layout/Sidebar.tsx`, `app/(app)/pdv/**` | Zero 404 no menu PDV; checkout completo homologado |
| 10 | `AUD-041` | Gate 04 | E-commerce | 7 rotas `/ecommerce/*` na Sidebar retornam 404 imediato | `components/layout/Sidebar.tsx` | Menu E-commerce oculto via feature flag até implementação real; zero links 404 na Sidebar |
| 11 | `AUD-015` | Gate 04 | Precificação | Tabelas de precificação ausentes no DB + BFF `submit-for-approval` aponta `localhost:5000` com mock | `app/api/v1/branches/[branchId]/pricing/discount-exceptions/submit-for-approval/route.ts`, `CommercialPricingController.cs` | Tabelas criadas via migration; BFF usando `fetchBackendJson` autenticado sem mock |
| 12 | `AUD-023` | Gate 04 | Devoluções | Handlers de `Returns` não geram estorno/crédito financeiro (`0`), evento fiscal (`0`) nem auditoria (`0`) | `backend/src/OticaSaas.Application/Modules/Returns/*`, `ReturnsController.cs` | Devolução atômica: estoque + estorno/crédito financeiro + evento fiscal + estorno comissão + auditoria |
| 13 | `AUD-025` | Gate 05 | Óptica / OS | 5 BFFs `optical-service-orders` hardcodam `localhost:5000` sem cookie JWT; `OpticalServiceOrdersController` 26/26 sem `[RequirePermission]` | `app/api/branches/[branchId]/optical-service-orders/**/route.ts`, `OpticalServiceOrdersController.cs` | 5 BFFs migrados para `fetchBackendJson`; 26 endpoints com `[RequirePermission]`; jornada J06 funcional |
| 14 | `AUD-027` | Gate 06 | Financeiro | `FinancialController` (38/38 endpoints) sem `[RequirePermission]` | `FinancialController.cs` | `[RequirePermission]` granular nos 38 endpoints + testes de autorização |
| 15 | `AUD-029` | Gate 06 | Cobrança | 7 BFFs `/api/v1/collections/*` mockados (`localhost:5000`, sem auth); tabelas ausentes no DB; `CollectionController` 10/10 sem RBAC | `app/api/v1/collections/**/route.ts`, `CollectionController.cs` | Tabelas criadas; 7 BFFs via `fetchBackendJson` sem mock; RBAC aplicado |
| 16 | `AUD-030` | Gate 06 | Crédito | 6 BFFs `/api/v1/customers/[customerId]/credit/*` mockados (`localhost:5000`, sem auth); tabelas ausentes no DB | `app/api/v1/customers/[customerId]/credit/**/route.ts`, `CustomerCreditController.cs` | Tabelas criadas; 6 BFFs via `fetchBackendJson` sem mock; RBAC aplicado |
| 17 | `AUD-031` | Gate 06 | DRE/Budget/Forecast | Tabelas `financial_budgets*` e `financial_forecast*` ausentes no `otica_dev` | `Migrations/*`, `FinancialBudgetController.cs`, `FinancialForecastController.cs` | Tabelas criadas via migration; DRE/Budget/Forecast operando com dados reais |
| 18 | `AUD-037` | Gate 10 | Admin SaaS | `GET /api/finance/subscription` retorna 404 em produção/dev; `BillingController` (9/9) sem RBAC; `/admin-saas/transfer` com mock | `app/api/finance/subscription/route.ts`, `BillingController.cs`, `app/(app)/admin-saas/transfer/page.tsx` | Endpoint subscription responde adequadamente; RBAC em BillingController; mock removido |

---

## Pendências P1 (23 itens — Funcionalidade Essencial Incompleta)

- **Gate 01:** `AUD-009` (RouteGuard nas 192 páginas), `AUD-038` (7 telas `/settings/*` Coming Soon), `AUD-043` (remover Role hardcode em `AdminBackupController`, `HardeningController`, `SystemHealthController`).
- **Gate 02:** `AUD-010` (remover `getMockClienteRecordById` e corrigir BFFs `change-requests`/`agreement-links`), `AUD-011` (LGPD real, bloqueios/limites/tabelas-desconto sem mock/Coming Soon), `AUD-012` (eliminar páginas `[entity]` rotuladas `(mock)`), `AUD-014` (anexos de produtos sem storage local + consolidar `/produtos`).
- **Gate 03:** `AUD-018` (homologar Kardex/ajustes/reservas + auditoria), `AUD-019` (homologar transferências multi-filial e inventário), `AUD-020` (substituir `features/conditional/mockData.ts` por persistência PostgreSQL real).
- **Gate 04:** `AUD-022` (adicionar `AuditEvent` nos handlers de `Sales` e homologar J04/J05).
- **Gate 05:** `AUD-026` (unificar fluxo `WorkOrdersController` vs `OpticalServiceOrdersController` e homologar Lab/Remake).
- **Gate 06:** `AUD-028` (remover estado mockado de `financeiro/conciliacao/page.tsx`).
- **Gate 07:** `AUD-032` (completar telas `/fiscal`, validar worker `FiscalJobs` e homologar emissão/contingência/cancelamento em ambiente de homologação SEFAZ).
- **Gate 08:** `AUD-033` (remover mocks WhatsApp em 4 telas CRM e proteger `CommunicationDashboardController`), `AUD-034` (tabelas CLV/Loyalty + remover mocks dos 2 BFFs + RBAC em `CustomerClvController`), `AUD-035` (corrigir BFF `seller-profiles`, adicionar auditoria em comissões).
- **Gate 09:** `AUD-002` (Agenda real sem `agenda-mock.ts`), `AUD-003` (Alertas reais sem `alerts-mock.ts`), `AUD-004` (homologar 11 painéis do Dashboard Executivo sem fallback).
- **Gate 10:** `AUD-039` (5 tabelas de migração faltantes no DB + RBAC nos 27 endpoints de `AdminDataMigrationsController`).
- **Gate 11:** `AUD-045` (remover `DemoData__AdminKey` de `launchSettings.json`, corrigir certificado Git local, publicar ambiente Cloud de homologação Vercel + Backend + Neon + AI).
- **Gate 12:** `AUD-046` (executar e evidenciar as 12 jornadas reais + segurança + backup/restore).

---

## Pendências P2 (5 itens — Produtividade e Acabamento)

- `AUD-001` (Gate 09): Validação formal de campos nullable e multi-branch no `/dashboard`.
- `AUD-013` (Gate 02): Consolidar rotas duplicadas (`/fornecedores`, `/medicos` vs `/cadastros/*`).
- `AUD-036` (Gate 09): Homologar exportação CSV/PDF e filtros multi-branch nos 7 relatórios.
- `AUD-040` (Gate 08): Homologar chamadas reais Backend → AI Service (`ai-service/`) com fallback seguro.
- `AUD-042` (Gate 10): Padronizar política `CustomerPortal`/`CustomerMobile` removendo role hardcoding.
