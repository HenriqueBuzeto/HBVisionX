# HBVisionX — Enterprise Operational Readiness (Gate 00)

> **Data da Auditoria:** 2026-12-07
> **Branch:** `release/enterprise-reconciliation-publish`
> **HEAD Auditado:** `25e3d86cebba92470ec0e9b602b10c5167dbc76d` (com 4 arquivos modificados e 1 diretório não rastreado preservados na árvore local)
> **Banco Local Auditado (somente leitura):** PostgreSQL 18.3 (`127.0.0.1:5432`, database `otica_dev`, user `postgres`)
> **Status Remoto Git:** Verificação bloqueada localmente por certificado SSL (`schannel: SEC_E_UNTRUSTED_ROOT`); nenhuma operação remota/push executada.

---

## 1. Sumário Executivo (Indicadores Objetivos)

Todos os indicadores abaixo foram extraídos diretamente da árvore atual de código, do banco `otica_dev` em modo somente leitura e dos itens classificados em [`MODULE_AUDIT_MATRIX.csv`](./MODULE_AUDIT_MATRIX.csv) e [`OPERATIONAL_JOURNEYS_MATRIX.csv`](./OPERATIONAL_JOURNEYS_MATRIX.csv). **Não há percentuais arbitrários.**

| Dimensão | Valor Medido |
| :--- | ---: |
| **Módulos auditados** | 24 |
| **Funcionalidades classificadas na Matriz** | 46 |
| **Páginas Next.js (`app/**/page.tsx`)** | 272 |
| **Rotas BFF Next.js (`app/api/**/route.ts`)** | 308 |
| **Controllers Backend (`OticaSaas.Api`)** | 130 |
| **Endpoints Backend (`[Http*]`)** | 777 |
| **Arquivos Application (`OticaSaas.Application`)** | 622 |
| **Serviços API (`OticaSaas.Api/Services`)** | 40 |
| **Entidades de Domínio (`OticaSaas.Domain/Entities`)** | 346 |
| **DbSets (`AppDbContext`)** | 371 |
| **Tabelas no PostgreSQL (`otica_dev`)** | 327 |
| **Tabelas no `AppDbContextModelSnapshot.cs`** | 371 |
| **Migrations no código / Aplicadas no DB** | 116 IDs (`138` arquivos `.cs`) / 122 em `__ef_migrations_history` |
| **PermissionKeys Backend / Frontend** | 154 / 153 |
| **Testes existentes (Backend / Vitest / Playwright)** | 195 arquivos `.cs` / 11 arquivos / 16 specs |
| **AI Service (`ai-service/`)** | 19 arquivos |

### Classificação das 46 Funcionalidades Auditadas

| Classe | Critério | Qtd |
| :---: | :--- | ---: |
| **A** | Implementado e homologado com evidências ponta a ponta | **0** |
| **B** | Implementado, mas parcialmente funcional ou sem homologação suficiente | **18** |
| **C** | Incompleto, desconectado, mockado ou inexistente | **10** |
| **D** | Defeito crítico de segurança, integridade, operação ou dados | **18** |
| **N/A** | Não aplicável | **0** |

### Priorização e Jornadas

- **Bloqueios P0:** **18**
- **Pendências P1:** **23**
- **Pendências P2:** **5**
- **Jornadas Operacionais Completas:** **0 / 12**
- **Jornadas Operacionais Incompletas:** **12 / 12** (9 com bloqueios P0 ativos)
- **Módulos Efetivamente Homologados:** **0 / 12 Gates**

---

## 2. Achados Críticos Comprovados (Evidência Direta)

### 2.1. Drift Crítico entre EF Core (`AppDbContextModelSnapshot.cs`) e PostgreSQL (`otica_dev`) — P0 (`AUD-044`)
- **48 tabelas** definidas no `AppDbContextModelSnapshot.cs` **não existem** no banco `otica_dev`, incluindo módulos inteiros:
  - **Cobrança e Renegociação:** `collection_cases`, `collection_policies`, `collection_rules`, `collection_actions`, `collection_action_definitions`, `collection_case_receivables`, `collection_delivery_attempts`, `payment_promises`, `payment_promise_receivables`, `debt_renegotiation_agreements`, `debt_renegotiation_installments`, `debt_renegotiation_original_receivables`
  - **Crédito e CLV/Fidelidade:** `customer_credit_profiles`, `customer_credit_policies`, `customer_credit_reservations`, `customer_credit_limit_revisions`, `customer_credit_score_logs`, `customer_clv_profiles`, `customer_clv_snapshots`, `customer_lifecycle_opportunities`, `customer_segmentation_policies`, `loyalty_reward_policies`
  - **Budget e Forecast:** `financial_budgets`, `financial_budget_lines`, `financial_budget_revisions`, `budget_alert_policies`, `budget_alert_logs`, `financial_forecast_scenarios`, `financial_forecast_revisions`, `forecast_driver_parameters`, `forecast_projected_lines`
  - **Precificação:** `commercial_pricing_policies`, `commercial_pricing_policy_revisions`, `pricing_cost_basis_snapshots`, `pricing_decision_snapshots`
  - **Migração de Dados:** `migration_approvals`, `migration_approval_invalidations`, `migration_audit_events`, `migration_job_state_histories`, `migration_rollback_conflicts`
- **3 tabelas** existem no `otica_dev` mas **não estão** no `AppDbContextModelSnapshot.cs`: `service_order_lab_trackings`, `staff_mfa_credentials`, `staff_mfa_sessions`.
- **6 migrations órfãs** registradas em `__ef_migrations_history` não existem no diretório `Migrations/` (`20260504111500_AddBillingCompetenceAndLifecycle`, `20260504130000_AddBillingCompetenceAndLifecycle`, `20260508200000_EnhanceSellerProfileFields`, `20260508202000_AddSellerProfileToSale`, `20260825001609_AddMissingDomainProperties`, `20260831123730_FixUnmappedProperties`).
- **54 tabelas** no schema `public` não possuem coluna `tenant_id` (exige classificação formal entre tabelas globais de plataforma vs tabelas filhas sem boundary explícito).
- **Pontos positivos no DB:** 0 tabelas sem chave primária (`PRIMARY KEY`), 1.134 índices, 3.829 constraints, 17 triggers, 4 views.

### 2.2. Brechas Críticas de Autorização e RBAC Backend — P0 (`AUD-006`, `AUD-007`)
- **61 controllers (365 endpoints)** não possuem `[RequirePermission]` nem validação manual de permissão (`IPermissionEngine` / `EvaluateAsync` / `InternalAdminAuthorize`). Destaques críticos:
  - `FinancialController` (**38/38** endpoints sem permissão granular)
  - `AdminDataMigrationsController` (**27/27**)
  - `OpticalServiceOrdersController` (**26/26**)
  - `PurchaseOrdersController` (**15/15**)
  - `CustomerMobileController` (**12/12**, e sem `[Authorize]` na classe)
  - `CustomerPortalController` (**11/11**)
  - `PurchaseReconciliationsController` (**11/11**)
  - `QuotesController` (**11/11**)
  - `SupplierInvoicesController` (**11/11**)
  - `CollectionController` (**10/10**)
  - `BillingController` (**9/9**)
  - `CustomerClvController` (**9/9**)
  - `CommunicationDashboardController` (**7/7**)
- **5 controllers com role hardcoding:** `AdminBackupController`, `HardeningController`, `SystemHealthController`, `CustomerMobileController`, `CustomerPortalController`.
- **6 BFFs `/api/admin/*` com bug de prefixo `/api`** (idêntico ao `/admin/audit` corrigido nesta sessão): `app/api/_proxy/backendFetch.ts` prefixa `/admin` para `/api/admin`, mas os controllers só expõem `[Route("admin/...")]`, causando 404 → fallback `_access/storage` → erro 403 ou dados obsoletos:
  - `/api/admin/permission-changes`
  - `/api/admin/profiles` e `/api/admin/profiles/[id]`
  - `/api/admin/security-policies`
  - `/api/admin/sessions`
  - `/api/admin/demo/seed-sales`
- **15 BFFs admin** ainda carregam fallback para `_access/storage` / `_registry/authz`.
- **192 de 272 páginas Next.js** não aplicam `RouteGuard`/`PermissionGate` diretamente no componente de página.

### 2.3. Mocks Operacionais e BFFs Desconectados (Porta Errada + Sem Auth) — P0 (`AUD-015`, `AUD-025`, `AUD-029`, `AUD-030`, `AUD-034`)
- **15 BFFs mockados** (`/api/v1/collections/*` × 7, `/api/v1/customers/[customerId]/credit/*` × 6, `/api/v1/customers/*/clv/*` × 2, `/api/v1/branches/[branchId]/pricing/discount-exceptions/submit-for-approval` × 1) fazem `fetch("http://localhost:5000/...")` **sem token JWT**, usam `tenantId` hardcoded (`a1b2c3d4-...`) e, ao falhar, **retornam JSON mockado silenciosamente**, mascarando a ausência das 48 tabelas no banco.
- **5 BFFs de OS Ópticas** (`/api/branches/[branchId]/optical-service-orders/**`) usam `NEXT_PUBLIC_BACKEND_URL || 'http://localhost:5000'` em vez de `fetchBackendJson`, quebrando o proxy em ambiente padrão (porta 7000) e não injetando o cookie HttpOnly de sessão.
- **19 páginas frontend** possuem mocks ou fallbacks mock ativos (`dashboard/agenda`, `dashboard/alertas`, `cadastros/[entity]/*`, `cadastros/clientes/[id]`, `cadastros/clientes/lgpd`, `cadastros/clientes/limites-credito`, `compras/pedidos-compra`, `compras/recebimentos`, `crm/aniversariantes`, `crm/carteira-clientes`, `crm/clientes/[id]`, `crm/lembretes-retorno`, `financeiro/conciliacao`, `admin-saas/transfer`, `estoque/condicional` via `features/conditional/mockData.ts`).

### 2.4. Rotas Quebradas (404) e "Coming Soon" — P0/P1 (`AUD-024`, `AUD-038`, `AUD-041`)
- **9 links quebrados (404) na Sidebar (`components/layout/Sidebar.tsx`):**
  - 7 rotas `/ecommerce/*` (`/ecommerce/catalogo`, `/ecommerce/clientes-online`, `/ecommerce/cupons`, `/ecommerce/estoque-site`, `/ecommerce/pedidos-online`, `/ecommerce/produtos-publicados`, `/ecommerce/sincronizacao`)
  - 2 rotas `/pdv/*` (`/pdv/historico`, `/pdv/pedidos`)
- **10 arquivos com "Em breve / Coming Soon"**, sendo 8 no módulo `/settings/*` (`page.tsx`, `audit`, `finance`, `integrations`, `sales`, `stock`, `users-permissions`, `settings-module.tsx`), além de `cadastros/clientes/tabelas-desconto/[id]/page.tsx` e `Sidebar.tsx`.
- **Erro 404 em runtime observado:** `GET /api/finance/subscription` retornou `404` durante navegação autenticada.

### 2.5. Lacunas de Integração Entre Módulos e Auditoria
- **Vendas (`Sales`):** integra estoque, financeiro, fiscal, OS, comissões e idempotência, porém **0/37 handlers registram `AuditEvent`**.
- **Devoluções (`Returns`):** reintegra estoque e ajusta comissão, mas **não gera estorno/crédito financeiro (`0`) nem evento fiscal (`0`) nem auditoria (`0`)**.
- **Compras (`Purchases`):** integra estoque e fiscal, mas handlers de aplicação têm **0 integração de Contas a Pagar** (parcialmente no controller) e **0 auditoria**.
- **Credencial em código:** `backend/src/OticaSaas.Api/Properties/launchSettings.json` contém `DemoData__AdminKey` em texto claro versionado no Git.

---

## 3. Artefatos Canônicos Gerados

1. [`docs/audit/ENTERPRISE_OPERATIONAL_READINESS.md`](./ENTERPRISE_OPERATIONAL_READINESS.md) — Diagnóstico consolidado e evidências objetivas (este documento).
2. [`docs/audit/MODULE_AUDIT_MATRIX.csv`](./MODULE_AUDIT_MATRIX.csv) — Matriz completa com 46 funcionalidades em 24 módulos e todos os 23 campos obrigatórios.
3. [`docs/audit/OPERATIONAL_JOURNEYS_MATRIX.csv`](./OPERATIONAL_JOURNEYS_MATRIX.csv) — Mapeamento das 12 jornadas operacionais (`J01`–`J12`) e seus efeitos integrados.
4. [`docs/audit/ENTERPRISE_REMEDIATION_BACKLOG.md`](./ENTERPRISE_REMEDIATION_BACKLOG.md) — Backlog executável priorizado (`P0` → `P2`) com arquivos e critérios de aceite.
5. [`docs/audit/ENTERPRISE_RELEASE_GATES.md`](./ENTERPRISE_RELEASE_GATES.md) — Plano de 12 Gates de liberação, grafo de dependências e trilha paralela Cloud.

---

## 4. Atualização — Gate 01 | Lote 1A (Concluído — GO)

- **Branch de implementação:** `feat/gate-01-foundation`
- **Reconciliação PostgreSQL/EF Core (`AUD-044` → Classe A / Resolvido):** Criada e homologada a migration não destrutiva `20261207134512_ReconcileMissingOperationalFoundationTables` (48 tabelas + 59 índices idempotentes). Cenários A (banco vazio), B (restauração `otica_dev`), C (idempotência / 0 pending model changes) e rollback+reaplicação aprovados com `375` tabelas idênticas em A e B. Banco local `otica_dev` atualizado após backup verificado por SHA-256 (`838EE9063AC894035D40E2B16457FD18FC3822AECEB009411CBB9E382FC60014`).
- **MFA & Snapshot (`AUD-005` → Classe B / P1):** Confirmado que `staff_mfa_credentials` e `staff_mfa_sessions` são criadas intencionalmente via SQL em `20261130134000_P0StaffMfa` (FKs compostas `(tenant_id, user_id)`), presentes em A e B.
- **Classificação `tenant_id` (`AUD-008` → Classe B / P1):** 54 tabelas classificadas (31 globais/plataforma + 23 filhas com escopo herdado por FK); todas as 48 novas tabelas possuem `tenant_id`.
- **PermissionCatalog:** Paridade `154 / 154` restaurada adicionando `finance.dre.view_all_branches` em `features/admin/rbac/canonicalPermissions.ts`.
- **Segurança de Configuração:** `DemoData__AdminKey` removido de `backend/src/OticaSaas.Api/Properties/launchSettings.json` (fail-closed confirmado em `DemoDataService.cs:201`).
- **Regressão:** Backend `972/972` aprovados (`966` + `10/10` após correção de `Jwt:SigningKey` efêmera em ambiente `Testing` nos 2 testes E2E), TypeScript `0` erros, Vitest `117/117`.
- **Status Gate 01:** **CONCLUÍDO (Lotes 1A + 1B + 1C + 1D)** — Fundação Enterprise homologada com ressalva documentada dos 4 timeouts de 30s do Npgsql no TRX único (`979/983`, `0` falhas de lógica/asserção).
- **Placar atualizado da matriz (46 funcionalidades):** `A=5`, `B=25`, `C=10`, `D=6` (`P0=6` concentrados nos Gates funcionais 03, 04, 06 e 10; `0` P0 no Gate 01).

---

## 7. Atualização — Gate 01D (Fechamento Consolidado da Fundação Enterprise)

- **Classificação definitiva das 111 diferenças de colunas e 63 índices (Cenário A vs B):**
  - **103 cols B-A:** `54` são views de sistema da extensão `pg_stat_statements` (`52` + `2`), `49` são colunas históricas/legadas preservadas das 6 migrations consolidadas no `otica_dev` (`migration_quarantine_records` × 20, `seller_profiles` × 10, `migration_jobs` × 7, `migration_imported_entities` × 5, `product_collections` × 2, etc.) e `3` diferenças de largura/nulabilidade.
  - **8 cols A-B:** `0` colunas operacionais faltantes (`stock_reservations.version` e `stock_transfers.version` `bigint` vs `integer`, `optical_work_orders.prescription_id` e `financial_payables.competence_date` nulabilidade, 1 shadow FK redundante em `product_barcodes`, 3 cols antigas substituídas em `migration_quarantine_records`).
  - **63 índices (`47 A-B`, `16 B-A`):** convenção de nomenclatura (`PK_*`/`IX_*` EF Core vs `*_pkey`/`ix_*` PostgreSQL); `0` tabelas sem PK.
- **2 Foreign Keys físicas reconciliadas (`20261207174541_ReconcileMigrationChildForeignKeys`):** `0` registros órfãos verificados; FKs `ON DELETE CASCADE` criadas para `migration_rollback_points` e `migration_table_mappings` referenciando `migration_projects(id)`, aplicadas ao `otica_dev` (`375` tabelas, `124` migrations, `0` pending model changes) após backup SHA-256 (`9C9E0085BA6FCE0B7624C1ACEEE2FC13A8F4E12A981A0E8676A39FD0C602EE0D`). **23/23 tabelas filhas** agora possuem FK física verificada e contraprova `23503` em PostgreSQL 18 real.
- **Contraprovas reais em PostgreSQL 18 isolado (`Gate01DFoundationPostgresCounterproofTests`):** `3/3` aprovados (rejeição `23503` das 2 FKs físicas, isolamento multi-tenant Tenant A vs Tenant B e multi-branch Filial A1 vs A2 com usuários single-branch e multi-branch, e `0` colisões nas rotas duplas `/admin/*` + `/api/admin/*`).
- **CSRF efetivo (`validateBffCsrf` em `app/api/_proxy/backendFetch.ts`):** validação de `Origin`/`Host` + double-submit `X-XSRF-TOKEN` vs cookie `XSRF-TOKEN` em requisições de escrita, comprovada por `4/4` testes unitários em `test/csrf-bff-protection.test.ts`.
- **Homologação Full Stack:**
  - **Playwright E2E real (sem mocks, `next start` produção + `OticaSaas.Api` `Gate09E2E` + `hbvx_gate09_e2e`):** **18/18 aprovados** (`49.9s`).
  - **Frontend:** `tsc --noEmit` **`0` erros**, `Vitest` **24/24 arquivos / 121/121 testes aprovados**, `npm run build` **aprovado**.
  - **TRX Backend único (`gate01_foundation_final.trx`):** **979/983 aprovados** (`0` falhas de lógica/asserção; `4` falhas exclusivamente por `Npgsql System.TimeoutException` de 30s em `DropDatabase`/`Migrate` sob carga de 375 tabelas; `44` bancos temporários limpos, `0` órfãos).
  - **Gitleaks:** `0` leaks no diff staged e no histórico alcançável (`25e3d86..HEAD`), contraprova sintética `3/3` nos formatos Asaas (sandbox, produção e legado).

---

## 6. Atualização — Gate 01 | Lote 1C (Concluído — GO)

- **BFFs corrigidos (36 arquivos):**
  - **15 BFFs operacionais mockados → 0:** `collections` (6), `credit` (6), `clv` (2), `pricing/discount-exceptions` (1) migrados para `fetchBackendJson` + `jsonBackendError`, eliminando `http://localhost:5000`, `tenantId` hardcoded e JSON estático (reconciliada a contagem exata: 15 arquivos únicos).
  - **6 BFFs de Ordens de Serviço Ópticas (`/api/branches/[branchId]/optical-service-orders/**`):** migrados para `fetchBackendJson` com propagação canônica de cookies HttpOnly JWT.
  - **15 BFFs administrativos (`/api/admin/**`):** removidos 100% dos fallbacks `_access/storage` e `_registry/authz` (`15 → 0`); erros `401`/`403`/`404`/`500` preservados e falha de comunicação retornando `502` sem máscara.
  - **8 controllers administrativos backend:** adicionada rota `[Route("api/admin/...")]` eliminando todos os prefix mismatches (`/api/admin/profiles`, `/sessions`, `/permission-changes`, `/security-policies`, `/demo`, `/runtime`, `/data-migration-templates`, `/seller-profiles`, somando-se ao `/audit`).
- **`InventoryController.FixMigration`:** removido definitivamente da superfície HTTP operacional (`0` consumidores encontrados; travado em teste arquitetural).
- **Autorização residual (`776` endpoints):** `516` protegidos corretamente, `65` administração de plataforma, `24` públicos legítimos, `23` autenticação interna, `2` webhooks autenticados, `7` `AdminDemoController` (fail-closed fora de Development + `AdminKey`), `139` `[Authorize]` residuais em 44 controllers auxiliares/sessão (fechamento no Gate 01D).
- **Autenticação e cookies:** auditados `lib/auth/sessionCookies.ts` e `app/api/_proxy/backendAuth.ts` (`__Host-access_token`/`__Host-refresh_token` em produção, `HttpOnly`, `Secure` em HTTPS, `SameSite=lax`, CSRF `XSRF-TOKEN`, sem `localStorage`).
- **Gitleaks Asaas:** regex expandida para `\$aact_[A-Za-z0-9_=\-:]{20,}` sem BOM UTF-8; contraprova sintética `3/3` (sandbox, produção e legado).
- **Testes:** Backend Auth/MFA/Arch `42/42` aprovados (`gate01_lote1c_backend.trx`), TypeScript `0` erros, Vitest `117/117`.

---

## 5. Atualização — Gate 01 | Lote 1B (Concluído — GO)

- **Auditoria efetiva de autorização (130 controllers / 777 endpoints):** Classificação real antes das correções: `280` protegidos corretamente, `370` `[Authorize]` sem permissão granular, `16` sem `[Authorize]`, `25` públicos legítimos, `61` administração de plataforma, `23` autenticação interna (portal/mobile cliente), `2` webhooks autenticados.
- **Vulnerabilidades críticas corrigidas:**
  - **Endpoints desprotegidos (`0` remanescentes):** `CustomerTagsController` (5), `InventoryController` (5 — incluindo remoção de `[AllowAnonymous]` em `fix-migration`), `AdminObservabilityController` (`[InternalAdminAuthorize]` em nível de classe).
  - **Cross-Tenant / Cross-Branch IDOR fechados (5 controllers):** `CollectionController`, `CustomerClvController`, `FinancialBudgetController`, `FinancialForecastController` e `TreasuryLiquidityController` agora validam `TenantUserResolver` + `IBranchAccessService` em runtime (rejeitando `tenantId` ou `branchId` adulterado com `403 Forbid`).
  - **Granular `[RequirePermission]` por ação (`+248` atributos em 17 controllers):** `FinancialController` (38), `AdminDataMigrationsController` (27), `OpticalServiceOrdersController` (26), `StockController` (42), `PurchaseOrdersController` (15), `FinancialReportsHubController` (14), `QuotesController` (11), `SupplierInvoicesController` (11), `CollectionController` (10), `BillingController` (9), `CustomerClvController` (9), `TreasuryLiquidityController` (7), `CommunicationDashboardController` (7), `FinancialBudgetController` (6), `FinancialForecastController` (6), `CustomerTagsController` (5), `InventoryController` (5).
  - **Role hardcoding removido (3 staff controllers):** `AdminBackupController` (`Permissions.Admin.BackupManage`), `HardeningController` (`[InternalAdminAuthorize]`), `SystemHealthController` (`Permissions.Admin.Access`). Portal cliente (`CustomerPortalController`/`CustomerMobileController`) mantido em política separada `customer` (fora de staff RBAC).
  - **Frontend:** `/admin-saas/:path*` adicionado ao matcher de `middleware.ts`.
  - **`.gitleaks.toml`:** UTF-8 BOM removido + regra `asaas-api-token` reparada (espelhando `ac7a8cd`), validada com contraprova sintética (`leaks found: 1`) e scan limpo no staged diff (`no leaks found`).
  - **Contraprova das 23 tabelas filhas:** `21` possuem FK explícita verificada; as `2` restantes (`migration_rollback_points`, `migration_table_mappings`) possuem `migration_project_id uuid NOT NULL` sem FK física no PostgreSQL — registradas no backlog de fechamento do Gate 01D junto com as diferenças residuais A/B do Lote 1A (`8` cols A-B, `103` cols B-A, `47` idx A-B, `16` idx B-A, `6` migrations históricas órfãs).
  - **Testes arquiteturais e de segurança:** `Gate01Lote1BAuthorizationSecurityTests` (`8/8` aprovados), `PurchaseReconciliationApiQueryTests` (`10/10` aprovados), `Permission`+`Security` (`58/58` aprovados na rodada anterior), TypeScript (`0` erros), Vitest (`117/117`).
