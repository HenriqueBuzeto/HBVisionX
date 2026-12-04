# 08 — AUDITORIA DE TESTES AUTOMATIZADOS E COBERTURA

---

## 1. RESULTADOS REAIS EXECUTADOS NA AUDITORIA

### 1.1. BACKEND (.NET 10 / XUNIT)
- **Comando executado:** `dotnet test backend/tests/OticaSaas.Api.Tests/OticaSaas.Api.Tests.csproj --no-build`
- **Total de Testes:** 815
- **Aprovados:** **814 (99,88%)**
- **Falhas:** **1 (0,12%)**
- **Duração da execução:** 14 minutos e 19 segundos.

**Detalhe da única falha (P1):**
- Arquivo: `backend/tests/OticaSaas.Api.Tests/CleanDatabaseHomologationE2ETests.cs:171`
- Motivo: `Assert.Equal(299.00m, basicPrice)` falhou porque o catálogo de planos comerciais (`CommercialPlanCatalog.cs`) define o preço do Basic como `299.90m`. Apenas a asserção no teste estava desatualizada em relação à precificação comercial de R$ 299,90.

### 1.2. FRONTEND (VITEST / JSDOM)
- **Comando executado:** `npm test -- --run`
- **Total de Arquivos:** 17
- **Total de Testes:** **82 (100% Aprovados)**
- **Duração:** 53.67 segundos.
- **Cobertura:** Páginas de estoque, movimentações, transferências, alertas, conciliação e permissões de UI.
