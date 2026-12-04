# EVIDÊNCIA DO GATE 04 — CONTROL PLANE CEO: INVENTÁRIO DE AÇÕES SIMULADAS

**Data/Hora da Auditoria:** 22/10/2026 15:29  
**Status do Gate:** **DIAGNOSTIC_COMPLETED (Aguardando Aprovação da Diretoria para Saneamento)**  
**Área Auditada:** `app/admin-saas/` e rotas proxy BFF `app/api/admin-saas/[...path]/route.ts`

---

## 1. INVENTÁRIO COMPLETO DAS AÇÕES DO CONTROL PLANE

| ID | Nome da Ação | Tela Frontend | Endpoint BFF | Endpoint C# | Status de Persistência |
|---|---|---|---|---|:---:|
| **ACT-01** | Visualizar Métricas do CEO | `dashboard/page.tsx` | `/api/admin-saas/ceo/dashboard-metrics` | `AdminCeoControlPlaneController.GetDashboardMetrics` | **REAL_PERSISTED** |
| **ACT-02** | Ficha 360° da Empresa | `tenants/[id]/page.tsx` | `/api/admin-saas/ceo/companies/{id}/360` | `AdminCeoControlPlaneController.GetCompany360` | **REAL_PERSISTED** |
| **ACT-03** | Aplicar Desconto Comercial | `tenants/[id]/page.tsx` | `/api/admin-saas/ceo/subscriptions/{id}/commercial-discount` | `AdminCeoControlPlaneController.ApplyCommercialDiscount` | **REAL_PERSISTED** |
| **ACT-04** | Conceder Modo Confiança | `finance/modo-confianca/page.tsx` | `/api/admin-saas/trust-releases` | `AdminBillingController.GrantTrustRelease` | **REAL_PERSISTED** |
| **ACT-05** | Revogar Modo Confiança | `finance/modo-confianca/page.tsx` | `/api/admin-saas/trust-releases/{id}/revoke` | `AdminBillingController.RevokeTrustRelease` | **REAL_PERSISTED** |
| **ACT-06** | Gestão de Cupons | `coupons/page.tsx` | `/api/admin-saas/coupons` | `AdminCouponsController` | **REAL_PERSISTED** |
| **ACT-07** | Upload de Schema de Migração Legada | `transfer/page.tsx:69` | `Local state upload simulation` | *Não implementado no backend C#* | **MOCK_ONLY** |
| **ACT-08** | Dry-Run de Migração Legada | `transfer/page.tsx:81` | `Local dryRunReport state` | *Não implementado no backend C#* | **MOCK_ONLY** |

---

## 2. ANÁLISE DOS "28% DE AÇÕES SIMULADAS"

A auditoria confirmou:
- As operações essenciais do CEO (Ficha 360°, concessão de descontos de até 100%, governança de supervisor e Modo Confiança) **consomem endpoints reais no backend C# via `proxyJson` e persistem no PostgreSQL**.
- A simulação de mocks encontrada reside estritamente na ferramenta de **Migração de Dados Legados de Sistemas Concorrentes (`app/admin-saas/transfer/page.tsx`)**, onde o upload e o dry-run de planilhas/schemas foram desenhados como protótipo visual.
- **Risco:** Se um operador acessar a tela de Transferência (`/admin-saas/transfer`), terá a impressão de que a migração foi processada no banco, quando na verdade ocorreu apenas em memória.

**Status:** `AWAITING_DIRECTOR_APPROVAL` para desativar a rota `/transfer` ou conectá-la a um worker real de importação.
