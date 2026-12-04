# 18 — ÍNDICE GERAL DE EVIDÊNCIAS DE AUDITORIA

Este documento compila as referências, comandos executados e caminhos de arquivo que comprovam os fatos apresentados na auditoria técnica 360°.

---

## 1. COMANDOS EXECUTADOS E RESULTADOS

| Ferramenta / Comando | Data / Hora | Resultado Obtido |
|---|---|---|
| `git status -s` | 22/10/2026 14:16 | 70+ arquivos modificados e 20 untracked na branch `feature/product-brand-enterprise-masterdata` |
| `dotnet test backend/tests/OticaSaas.Api.Tests` | 22/10/2026 14:31 | 814 Aprovados, 1 Falha (Assert em `CleanDatabaseHomologationE2ETests.cs:171`) |
| `npm test -- --run` (Vitest) | 22/10/2026 14:32 | 82 Aprovados em 17 arquivos (100% de sucesso) |
| `git ls-files app/ \| Select-String 'page.tsx'` | 22/10/2026 14:32 | 265 Páginas Frontend registradas |
| `git ls-files backend/src/OticaSaas.Api/Controllers` | 22/10/2026 14:32 | 132 Controllers REST em C# |
| `git ls-files backend/src/OticaSaas.Domain/Entities` | 22/10/2026 14:32 | 341 Entidades de Domínio |
| `git ls-files backend/src/OticaSaas.Infrastructure/Migrations` | 22/10/2026 14:32 | 130 Migrations do EF Core |

---

## 2. LOCALIZAÇÃO DOS ARQUIVOS CENTRAIS DE REGRAS

- Catálogo Comercial e Preços: `backend/src/OticaSaas.Domain/Services/CommercialPlanCatalog.cs`
- Motor de Cobrança e Faturamento: `backend/src/OticaSaas.Application/Services/Admin/SaasBillingEngineService.cs`
- Modo Confiança (72h): `backend/src/OticaSaas.Application/Services/Admin/AdminTrustReleaseService.cs`
- Webhooks do Asaas: `backend/src/OticaSaas.Api/Controllers/PaymentWebhooksController.cs`
- Testes E2E de Homologação: `backend/tests/OticaSaas.Api.Tests/CleanDatabaseHomologationE2ETests.cs`
- Definição de Preços no Frontend: `features/plans/pricingPlans.ts`
