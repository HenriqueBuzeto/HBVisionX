# PROJECT_MODULE_MATRIX.md

**Created:** 2026-06-02  
**Type:** Module Inventory Matrix  
**Status:** IN PROGRESS  

---

## Frontend Routes

| Rota | Página | Módulo | Status | Usa API? | Observações |
|------|-------|--------|--------|----------|-------------|
| / | Dashboard | Dashboard | ✅ | ✅ | Página inicial |
| /(app)/dashboard | Dashboard | Dashboard | ✅ | ✅ | Dashboard principal |
| /(app)/administracao | Administração | Admin | ✅ | ✅ | Menu admin |
| /(app)/cadastros | Cadastros | Cadastros | ✅ | ✅ | Menu cadastros |
| /(app)/cadastros/clientes | Clientes | Clientes | ✅ | ✅ | CRUD clientes |
| /(app)/cadastros/convenios | Convênios | Convênios | ✅ | ✅ | CRUD convênios |
| /(app)/cadastros/fornecedores | Fornecedores | Fornecedores | ✅ | ✅ | CRUD fornecedores (legado) |
| /(app)/fornecedores | Fornecedores | Fornecedores | ✅ | ✅ | Gestão de Fornecedores (Live) |
| /(app)/cadastros/laboratorios | Laboratórios | Laboratórios | ✅ | ✅ | CRUD laboratórios |
| /(app)/cadastros/medicos | Médicos | Médicos | ✅ | ✅ | CRUD médicos |
| /(app)/cadastros/produtos | Produtos | Produtos | ✅ | ✅ | CRUD produtos |
| /(app)/cadastros/usuarios | Usuários | Usuários | ✅ | ✅ | CRUD usuários |
| /(app)/crm | CRM | CRM | ✅ | ✅ | Menu CRM |
| /(app)/estoque | Estoque | Estoque | ✅ | ✅ | Menu estoque |
| /(app)/financeiro | Financeiro | Financeiro | ✅ | ✅ | Menu financeiro (Live) |
| /(app)/financeiro/receber | Contas a Receber | Financeiro | ✅ 100% Homologado (Gate 8 Approved) | ✅ | Listagem, baixas e conciliação de recebíveis |
| /(app)/financeiro/pagar | Contas a Pagar | Financeiro | ✅ 100% Homologado (Gate 8 Approved) | ✅ | Listagem, concorrência OCC, baixas imutáveis em 2 etapas com saída de caixa (CashMovement), estorno auditável e suíte global zerada |
| /(app)/financeiro/fluxo-caixa | Fluxo de Caixa Consolidado | Financeiro | ✅ 100% Homologado (Gate 8 Approved) | ✅ | Consolidação Realizado/Projetado, Saldo Inicial Acumulado, CorrelationId de Transferências, Drill-down de Origens, Extrato Paginado e Suíte de 17 Cenários Automatizados |
| /(app)/fiscal | Fiscal | Fiscal | ✅ | ✅ | Menu fiscal |
| /(app)/pdv | PDV | PDV | ✅ | ✅ | PDV |
| /(app)/settings | Configurações | Settings | ✅ | ✅ | Menu configurações |

---

## Backend Endpoints

| Método | Endpoint | Controller | Módulo | RBAC | Tenant | Branch | Status |
|--------|----------|------------|--------|------|--------|--------|--------|
| POST | /auth/login | AuthController | Auth | ❌ | ✅ | ❌ | ✅ |
| POST | /auth/refresh | AuthController | Auth | ❌ | ✅ | ❌ | ✅ |
| POST | /auth/logout | AuthController | Auth | ❌ | ✅ | ❌ | ✅ |
| GET | /auth/me | AuthController | Auth | ❌ | ✅ | ❌ | ✅ |
| GET | /auth/permissions/my | AuthController | Auth | ❌ | ✅ | ❌ | ✅ |
| GET | /dashboard | DashboardController | Dashboard | ✅ | ✅ | ❌ | ✅ |
| GET | /branches | BranchesController | Branches | ✅ | ✅ | ❌ | ✅ |
| GET | /branches/{id} | BranchesController | Branches | ✅ | ✅ | ❌ | ✅ |
| POST | /branches | BranchesController | Branches | ✅ | ✅ | ❌ | ✅ |
| PUT | /branches/{id} | BranchesController | Branches | ✅ | ✅ | ❌ | ✅ |
| DELETE | /branches/{id} | BranchesController | Branches | ✅ | ✅ | ❌ | ✅ |
| GET | /customers | CustomersController | Clientes | ✅ | ✅ | ❌ | ✅ |
| GET | /customers/{id} | CustomersController | Clientes | ✅ | ✅ | ❌ | ✅ |
| POST | /customers | CustomersController | Clientes | ✅ | ✅ | ❌ | ✅ |
| PUT | /customers/{id} | CustomersController | Clientes | ✅ | ✅ | ❌ | ✅ |
| DELETE | /customers/{id} | CustomersController | Clientes | ✅ | ✅ | ❌ | ✅ |
| GET | /customer-groups | CustomerGroupsController | Grupos | ✅ | ✅ | ❌ | ✅ |
| GET | /customer-tags | CustomerTagsController | Tags | ✅ | ✅ | ❌ | ✅ |
| GET | /origins | OriginsController | Origens | ✅ | ✅ | ❌ | ✅ |
| GET | /professions | ProfessionsController | Profissões | ✅ | ✅ | ❌ | ✅ |
| GET | /conventions | ConventionsController | Convênios | ✅ | ✅ | ❌ | ✅ |
| GET | /doctors | DoctorsController | Médicos | ✅ | ✅ | ❌ | ✅ |
| GET | /admin/users | AdminUsersController | Users | ✅ | ✅ | ❌ | ✅ |
| GET | /admin/users/{id} | AdminUsersController | Users | ✅ | ✅ | ❌ | ✅ |
| GET | /admin/sessions | AdminSessionsController | Sessions | ✅ | ✅ | ❌ | ✅ |
| DELETE | /admin/sessions/{id} | AdminSessionsController | Sessions | ✅ | ✅ | ❌ | ✅ |
| GET | /admin/security-policies | AdminSecurityPoliciesController | Security | ✅ | ✅ | ❌ | ✅ |
| GET | /admin/seller-profiles | AdminSellerProfilesController | SellerProfiles | ✅ | ✅ | ❌ | ✅ |
| GET | /admin/seller-profiles/{id} | AdminSellerProfilesController | SellerProfiles | ✅ | ✅ | ❌ | ✅ |
| POST | /admin/seller-profiles | AdminSellerProfilesController | SellerProfiles | ✅ | ✅ | ❌ | ✅ |
| PUT | /admin/seller-profiles/{id} | AdminSellerProfilesController | SellerProfiles | ✅ | ✅ | ❌ | ✅ |
| DELETE | /admin/seller-profiles/{id} | AdminSellerProfilesController | SellerProfiles | ✅ | ✅ | ❌ | ✅ |
| GET | /sales | SalesController | Vendas | ✅ | ✅ | ✅ | ✅ |
| POST | /sales | SalesController | Vendas | ✅ | ✅ | ✅ | ✅ |
| GET | /financial/receivables | FinancialController | Receber | ✅ | ✅ | ❌ | ✅ |
| POST | /financial/receivables | FinancialController | Receber | ✅ | ✅ | ❌ | ✅ |
| PUT | /financial/receivables/{id} | FinancialController | Receber | ✅ | ✅ | ❌ | ✅ |
| POST | /financial/receivables/{id}/pay | FinancialController | Receber | ✅ | ✅ | ❌ | ✅ |
| DELETE | /financial/receivables/{id} | FinancialController | Receber | ✅ | ✅ | ❌ | ✅ |
| GET | /financial/payables | FinancialController | Pagar | ✅ | ✅ | ❌ | ✅ |
| POST | /financial/payables | FinancialController | Pagar | ✅ | ✅ | ❌ | ✅ |
| PUT | /financial/payables/{id} | FinancialController | Pagar | ✅ | ✅ | ❌ | ✅ |
| POST | /financial/payables/{id}/pay | FinancialController | Pagar | ✅ | ✅ | ❌ | ✅ |
| DELETE | /financial/payables/{id} | FinancialController | Pagar | ✅ | ✅ | ❌ | ✅ |
| GET | /financial/suppliers | FinancialController | Fornecedores | ✅ | ✅ | ❌ | ✅ |
| POST | /financial/suppliers | FinancialController | Fornecedores | ✅ | ✅ | ❌ | ✅ |
| DELETE | /financial/suppliers/{id} | FinancialController | Fornecedores | ✅ | ✅ | ❌ | ✅ |
| GET | /financial/cash-flow | FinancialController | Financeiro | ✅ | ✅ | ❌ | ✅ |
| GET | /financial/dashboard/kpis | FinancialController | Financeiro | ✅ | ✅ | ❌ | ✅ |
| GET | /stock | StockController | Estoque | ✅ | ✅ | ✅ | ✅ |
| GET | /finance/cash-sessions | FinanceCashSessionsController | Caixa | ✅ | ✅ | ✅ | ✅ |
| GET | /fiscal/documents | FiscalDocumentsController | Fiscal | ✅ | ✅ | ❌ | ✅ |
| GET | /fiscal/series | FiscalSeriesController | Séries | ✅ | ✅ | ❌ | ✅ |
| GET | /fiscal/certificates | FiscalCertificatesController | Certificados | ✅ | ✅ | ❌ | ✅ |
| GET | /crm | CrmController | CRM | ✅ | ✅ | ❌ | ✅ |
| GET | /settings/company | SettingsCompanyController | Settings | ✅ | ✅ | ❌ | ✅ |
| GET | /settings/branches | SettingsBranchesController | Settings | ✅ | ✅ | ❌ | ✅ |

---

## RBAC Permissions

| Permissão | Módulo | Ação | Usada no Backend | Usada no Frontend | Status |
|-----------|--------|-------|-----------------|------------------|--------|
| dashboard.view | Dashboard | view | ✅ | ✅ | ✅ |
| admin.access | Admin | access | ✅ | ✅ | ✅ |
| admin.users.manage | Users | manage | ✅ | ✅ | ✅ |
| admin.sessions.manage | Sessions | manage | ✅ | ✅ | ✅ |
| admin.security.manage | Security | manage | ✅ | ✅ | ✅ |
| customers.view | Clientes | view | ✅ | ✅ | ✅ |
| customers.manage | Clientes | manage | ✅ | ✅ | ✅ |
| customer-groups.view | Grupos | view | ✅ | ✅ | ✅ |
| customer-groups.manage | Grupos | manage | ✅ | ✅ | ✅ |
| customer-tags.view | Tags | view | ✅ | ✅ | ✅ |
| customer-tags.manage | Tags | manage | ✅ | ✅ | ✅ |
| products.view | Produtos | view | ✅ | ✅ | ✅ |
| products.manage | Produtos | manage | ✅ | ✅ | ✅ |
| stock.view | Estoque | view | ✅ | ✅ | ✅ |
| stock.manage | Estoque | manage | ✅ | ✅ | ✅ |
| sales.view | Vendas | view | ✅ | ✅ | ✅ |
| sales.manage | Vendas | manage | ✅ | ✅ | ✅ |
| fiscal.view | Fiscal | view | ✅ | ✅ | ✅ |
| fiscal.manage | Fiscal | manage | ✅ | ✅ | ✅ |
| finance.view | Financeiro | view | ✅ | ✅ | ✅ |
| finance.manage | Financeiro | manage | ✅ | ✅ | ✅ |
| crm.view | CRM | view | ✅ | ✅ | ✅ |
| crm.manage | CRM | manage | ✅ | ✅ | ✅ |
| settings.view | Settings | view | ✅ | ✅ | ✅ |
| settings.manage | Settings | manage | ✅ | ✅ | ✅ |

---

## Banco

| Tabela | Módulo | Tenant | Branch | Soft Delete | Índices | Status |
|-------|--------|--------|--------|-------------|---------|--------|
| tenants | Tenants | ✅ | ❌ | ✅ | ✅ | ✅ |
| branches | Filiais | ✅ | ❌ | ✅ | ✅ | ✅ |
| users | Usuários | ✅ | ❌ | ✅ | ✅ | ✅ |
| profiles | Perfil | ✅ | ❌ | ✅ | ✅ | ✅ |
| user_profiles | UserProfile | ✅ | ❌ | ✅ | ✅ | ✅ |
| permissions | Permissões | ❌ | ❌ | ❌ | ✅ | ✅ |
| profile_permissions | ProfilePermission | ✅ | ❌ | ❌ | ✅ | ✅ |
| user_permission_overrides | UserPermissionOverride | ✅ | ❌ | ❌ | ✅ | ✅ |
| customers | Clientes | ✅ | ❌ | ✅ | ✅ | ✅ |
| customer_groups | Grupos | ✅ | ❌ | ✅ | ✅ | ✅ |
| customer_tags | Tags | ✅ | ❌ | ✅ | ✅ | ✅ |
| customer_group_member_links | Grupo Links | ✅ | ❌ | ❌ | ✅ | ✅ |
| customer_tag_links | Tag Links | ✅ | ❌ | ❌ | ✅ | ✅ |
| customer_blocks | Bloqueios | ✅ | ❌ | ✅ | ✅ | ✅ |
| customer_credit_limits | Limites | ✅ | ❌ | ❌ | ✅ | ✅ |
| customer_consents | LGPD | ✅ | ❌ | ❌ | ✅ | ✅ |
| conventions | Convênios | ✅ | ❌ | ✅ | ✅ | ✅ |
| doctors | Médicos | ✅ | ❌ | ✅ | ✅ | ✅ |
| origins | Origens | ✅ | ❌ | ✅ | ✅ | ✅ |
| professions | Profissões | ✅ | ❌ | ✅ | ✅ | ✅ |
| products | Produtos | ✅ | ✅ | ✅ | ✅ | ✅ |
| product_categories | Categorias | ✅ | ❌ | ✅ | ✅ | ✅ |
| stock_balances | Estoque | ✅ | ✅ | ❌ | ✅ | ✅ |
| stock_movements | Movimentações | ✅ | ✅ | ✅ | ✅ | ✅ |
| stock_adjustments | Ajustes | ✅ | ✅ | ✅ | ✅ | ✅ |
| sales | Vendas | ✅ | ✅ | ✅ | ✅ | ✅ |
| sale_items | Itens | ✅ | ✅ | ✅ | ✅ | ✅ |
| sale_payments | Pagamentos | ✅ | ✅ | ✅ | ✅ | ✅ |
| sale_status_history | Histórico | ✅ | ✅ | ✅ | ✅ | ✅ |
| cash_sessions | Caixa | ✅ | ✅ | ✅ | ✅ | ✅ |
| cash_movements | Movimentações | ✅ | ✅ | ✅ | ✅ | ✅ |
| fiscal_documents | Fiscal | ✅ | ✅ | ✅ | ✅ | ✅ |
| fiscal_document_items | Itens | ✅ | ✅ | ✅ | ✅ | ✅ |
| fiscal_series | Séries | ✅ | ❌ | ✅ | ✅ | ✅ |
| digital_certificates | Certificados | ✅ | ❌ | ✅ | ✅ | ✅ |
| fiscal_provider_settings | Settings | ✅ | ❌ | ✅ | ✅ | ✅ |
| fiscal_jobs | Jobs | ✅ | ✅ | ❌ | ✅ | ✅ |
| financial_receivables | Receber | ✅ | ❌ | ✅ | ✅ | ✅ |
| financial_payables | Pagar | ✅ | ❌ | ✅ | ✅ | ✅ |
| subscriptions | Assinaturas | ✅ | ❌ | ✅ | ✅ | ✅ |
| subscription_invoices | Faturas | ✅ | ❌ | ✅ | ✅ | ✅ |
| crm_campaigns | Campanhas | ✅ | ❌ | ✅ | ✅ | ✅ |
| crm_playbooks | Playbooks | ✅ | ❌ | ✅ | ✅ | ✅ |
| crm_conversations | Conversas | ✅ | ❌ | ✅ | ✅ | ✅ |
| crm_automations | Automações | ✅ | ❌ | ✅ | ✅ | ✅ |
| migration_jobs | Migração | ✅ | ❌ | ✅ | ✅ | ✅ |
| migration_sources | Fontes | ✅ | ❌ | ✅ | ✅ | ✅ |
| migration_templates | Templates | ✅ | ❌ | ✅ | ✅ | ✅ |
| financial_forecast_scenarios | Forecast | ✅ | ✅ | ❌ | ✅ | ✅ |
| financial_forecast_revisions | Forecast | ✅ | ❌ | ❌ | ✅ | ✅ |
| forecast_driver_parameters | Forecast | ✅ | ❌ | ❌ | ✅ | ✅ |
| forecast_projected_lines | Forecast | ✅ | ❌ | ❌ | ✅ | ✅ |
| treasury_position_snapshots | Tesouraria | ✅ | ✅ | ❌ | ✅ | ✅ |
| treasury_liquidity_policies | Tesouraria | ✅ | ✅ | ❌ | ✅ | ✅ |
| treasury_liquidity_projections | Tesouraria | ✅ | ✅ | ❌ | ✅ | ✅ |
| treasury_transfer_recommendations | Tesouraria | ✅ | ❌ | ❌ | ✅ | ✅ |
| treasury_stress_scenarios | Tesouraria | ✅ | ✅ | ❌ | ✅ | ✅ |
| customer_credit_profiles | Crédito | ✅ | ❌ | ❌ | ✅ | ✅ |
| customer_credit_policies | Crédito | ✅ | ✅ | ❌ | ✅ | ✅ |
| customer_credit_limit_revisions | Crédito | ✅ | ❌ | ❌ | ✅ | ✅ |
| customer_credit_score_logs | Crédito | ✅ | ❌ | ❌ | ✅ | ✅ |
| customer_credit_reservations | Crédito | ✅ | ✅ | ❌ | ✅ | ✅ |
| collection_policies | Cobrança | ✅ | ✅ | ❌ | ✅ | ✅ |
| collection_rules | Cobrança | ✅ | ❌ | ❌ | ✅ | ✅ |
| collection_action_definitions | Cobrança | ✅ | ❌ | ❌ | ✅ | ✅ |
| collection_cases | Cobrança | ✅ | ✅ | ❌ | ✅ | ✅ |
| collection_case_receivables | Cobrança | ✅ | ❌ | ❌ | ✅ | ✅ |
| collection_actions | Cobrança | ✅ | ❌ | ❌ | ✅ | ✅ |
| collection_delivery_attempts | Cobrança | ✅ | ❌ | ❌ | ✅ | ✅ |
| payment_promises | Cobrança | ✅ | ❌ | ❌ | ✅ | ✅ |
| payment_promise_receivables | Cobrança | ✅ | ❌ | ❌ | ✅ | ✅ |
| debt_renegotiation_agreements | Cobrança | ✅ | ❌ | ❌ | ✅ | ✅ |
| debt_renegotiation_original_receivables | Cobrança | ✅ | ❌ | ❌ | ✅ | ✅ |
| debt_renegotiation_installments | Cobrança | ✅ | ❌ | ❌ | ✅ | ✅ |
| customer_clv_profiles | CLV / Fidelização | ✅ | ❌ | ❌ | ✅ | ✅ |
| customer_clv_snapshots | CLV / Fidelização | ✅ | ❌ | ❌ | ✅ | ✅ |
| customer_segmentation_policies | CLV / Fidelização | ✅ | ✅ | ❌ | ✅ | ✅ |
| rfm_segment_rules | CLV / Fidelização | ✅ | ❌ | ❌ | ✅ | ✅ |
| customer_lifecycle_opportunities | CLV / Fidelização | ✅ | ❌ | ❌ | ✅ | ✅ |
| loyalty_reward_policies | CLV / Fidelização | ✅ | ✅ | ❌ | ✅ | ✅ |
| commercial_pricing_policies | Pricing | ✅ | ✅ | ❌ | ✅ | ✅ |
| commercial_pricing_policy_revisions | Pricing | ✅ | ❌ | ❌ | ✅ | ✅ |
| product_pricing_rules | Pricing | ✅ | ❌ | ❌ | ✅ | ✅ |
| pricing_decision_snapshots | Pricing | ✅ | ❌ | ❌ | ✅ | ✅ |
| pricing_cost_basis_snapshots | Pricing | ✅ | ❌ | ❌ | ✅ | ✅ |
| sale_profitability_snapshots | Pricing | ✅ | ❌ | ❌ | ✅ | ✅ |
| audit_events | Auditoria | ✅ | ❌ | ❌ | ✅ | ✅ |

---

## Status da Validação de Testes

- **Backend Solution (`OticaSaas.sln`):** ✅ **100% Aprovado (557/557 testes)** em `OticaSaas.Api.Tests` e demais projetos de teste da solução .NET.
- **Frontend Typecheck (`tsc --noEmit`):** ✅ **Aprovado (0 erros de compilação/tipagem)**.
- **Próximos Passos de Validação:** Testes e2e das rotas `/financial/receivables` e `/reports/stock` e evolução dos novos módulos.

---

## Notas

Esta matriz é continuamente atualizada com os resultados dos testes automatizados e análises de integração do sistema.
