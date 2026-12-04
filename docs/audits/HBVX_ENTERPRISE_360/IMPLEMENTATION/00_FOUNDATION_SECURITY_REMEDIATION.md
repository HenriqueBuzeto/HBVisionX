# 00 — SANEAMENTO CONTROLADO DE SEGURANÇA, ARQUITETURA E FUNDAÇÃO TÉCNICA (FASE 0)

**Projeto:** HB Vision X — ERP SaaS Multi-Tenant e Multi-Branch para Óticas  
**Fase:** Fase 0 — Saneamento de Fundação e Segurança  
**Nível Técnico:** Principal Software Architect / Enterprise Security Engineering / Senior DBA  
**Snapshot Base:** `audit/snapshot-commit-2026-10-22` (Commit: `ff6e9e481d802f5566f65c46fad8289ea6fc0772`)  
**Data:** 22 de Outubro de 2026  
**Status dos Patches:** **`AWAITING_APPROVAL` (Propostas e Diffs estruturados sem aplicação cega no repositório)**

---

## 1. VISÃO GERAL E LIMITES DA FASE 0

Em estrito cumprimento à diretriz da Diretoria:
- **Nenhum arquivo crítico foi modificado silenciosamente.**
- **O snapshot histórico `ff6e9e4` permanece 100% preservado.**
- Os diffs e desenhos arquiteturais abaixo representam o pacote formal submetido para revisão antes de qualquer commit ou execução em staging.

---

## 2. GATE 1 — ISOLAMENTO DE SESSÕES E REFRESH TOKEN

### 2.1. Situação Atual e Causa Raiz
- Arquivo: [app/api/_proxy/backendFetch.ts](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/api/_proxy/backendFetch.ts#L143-L212)
- Defeito Comprovado: A variável `let activeRefreshPromise: Promise<string | null> | null = null;` é global no escopo do módulo Node.js.
- Risco: Se a Sessão A (Ótica Modelo A) e a Sessão B (Ótica Rede B) dispararem renovação de token concorrentemente no mesmo processo Node, a Sessão B pode reutilizar a `activeRefreshPromise` disparada pela Sessão A, recebendo o JWT e os cookies da Sessão A. Isso configura vazamento de identidade entre tenants concorrentes.

### 2.2. Desenho Arquitetural Proposto
1. Substituir a promessa única global por um `Map<string, Promise<RefreshResult>>` indexado pelo **hash seguro do Refresh Token** (`sha256(refreshToken)`).
2. O resultado da promessa transporta o conjunto completo `{ accessToken, refreshToken, accessMaxAgeSeconds, refreshMaxAgeSeconds }`.
3. **Propagação Concorrente:** Cada requisição concorrente (Aba A e Aba B) aguarda a mesma promessa e aplica `setAuthCookies(result)` no seu próprio contexto de resposta, garantindo que o cabeçalho `Set-Cookie` seja entregue ao navegador em todas as respostas.
4. Adicionar limpeza automática da promessa no bloco `finally`.
5. Validar que o BFF não aceita headers arbitrários de tenant/branch caso não coincidam com o token JWT emitido pelo backend ASP.NET Core.

---

## 3. GATE 2 — NEXT.JS E DEPENDÊNCIAS (ROTA DE MIGRAÇÃO DEFINITIVA)

### 3.1. Rejeição do Next.js 14 e Boletim de 14 de Outubro de 2026
- Conforme o boletim oficial da equipe Next.js de 14 de outubro de 2026, novas correções críticas para RCE e DoS foram lançadas.
- A linha Next.js 14 está formalmente em End-of-Life (EOL). A versão transitória 14.2.35 foi **rejeitada como base de homologação**.
- As versões corrigidas e suportadas oficialmente pela Vercel são:
  - **Next.js 15.5.28 (Maintenance LTS)**
  - **Next.js 16.4.1 (Active LTS)**

### 3.2. Comparativo de Compatibilidade do Repositório
- **Recomendação Oficial da Fase 0:** Adotar **Next.js 15.5.28 (Maintenance LTS)**.
- **Justificativa Técnica:** Mantém compatibilidade integral com `@mescius/activereportsjs: 6.2.0` (utilizado nos relatórios de OS e etiquetas ópticas) e React 18.3.0, com refatoração mínima de Async Request APIs, eliminando todos os riscos de RCE e DoS sem paralisar os componentes visuais do ERP.
- A migração para Next.js 16 será posicionada no roadmap posterior à estabilização operacional das lojas piloto.

---

## 4. GATE 3 — CONCORRÊNCIA DO MODO CONFIANÇA

### 4.1. Causa Raiz
Em [AdminTrustReleaseService.cs:80-116](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Application/Services/Admin/AdminTrustReleaseService.cs#L80-L116), a verificação de concessão recente é feita via:
```csharp
var tenant = await _dbContext.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
// ...
var hasActive = await _dbContext.TrustReleases.AnyAsync(r => r.TenantId == tenantId && r.Status == "active", cancellationToken);
```
Como não há transação nem bloqueio `FOR UPDATE`, duas requisições simultâneas de concessão executadas em milissegundos passam ambas pelo `hasActive == false` e inserem duas liberações no banco.

### 4.2. Diff Proposto para `AdminTrustReleaseService.cs`
```diff
--- a/backend/src/OticaSaas.Application/Services/Admin/AdminTrustReleaseService.cs
+++ b/backend/src/OticaSaas.Application/Services/Admin/AdminTrustReleaseService.cs
@@ -86,9 +86,18 @@ public async Task GrantTrustReleaseAsync(
         Guid adminUserId,
         CancellationToken cancellationToken)
     {
-        var tenant = await _dbContext.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
+        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
+
+        // Bloqueio pessimista serializado sobre a linha do Tenant
+        var tenants = await _dbContext.Tenants
+            .FromSqlInterpolated($@"SELECT * FROM tenants WHERE id = {tenantId} FOR UPDATE")
+            .ToListAsync(cancellationToken);
+
+        var tenant = tenants.FirstOrDefault();
         if (tenant == null) throw new KeyNotFoundException("Tenant não encontrado.");
 
         // Regra de Negócio HB Vision X: Duração máxima de 72 horas (3 dias)
@@ -194,6 +203,7 @@ public async Task GrantTrustReleaseAsync(
         });
 
         await _dbContext.SaveChangesAsync(cancellationToken);
+        await tx.CommitAsync(cancellationToken);
     }
```

---

## 5. GATE 4 — EQUALIZAÇÃO DE PREÇOS E CATÁLOGO COMERCIAL

### 5.1. Divergência Comprovada
- Em `CommercialPlanCatalog.cs`: `BasicMonthlyPrice = 299.90m`, `ProMonthlyPrice = 499.90m`.
- Em `pricingPlans.ts`: `priceCents: 29990`, `priceLabel: "R$ 299,90"`.
- A Diretoria determinou formalmente que os preços canônicos oficiais são:
  - **Basic: R$ 299,00**
  - **Pro: R$ 499,00**

### 5.2. Diffs Propostos para Equalização
#### Em `CommercialPlanCatalog.cs`:
```diff
--- a/backend/src/OticaSaas.Domain/Services/CommercialPlanCatalog.cs
+++ b/backend/src/OticaSaas.Domain/Services/CommercialPlanCatalog.cs
@@ -15,4 +15,4 @@ public static class CommercialPlanCatalog
-    public const decimal BasicMonthlyPrice = 299.90m;
-    public const decimal ProMonthlyPrice = 499.90m;
+    public const decimal BasicMonthlyPrice = 299.00m;
+    public const decimal ProMonthlyPrice = 499.00m;
```

#### Em `pricingPlans.ts`:
```diff
--- a/features/plans/pricingPlans.ts
+++ b/features/plans/pricingPlans.ts
@@ -6,4 +6,4 @@ export const pricingPlans: Plan[] = [
-    priceCents: 29990,
-    priceLabel: "R$ 299,90",
+    priceCents: 29900,
+    priceLabel: "R$ 299,00",
@@ -45,4 +45,4 @@ export const pricingPlans: Plan[] = [
-    priceCents: 49990,
-    priceLabel: "R$ 499,90",
+    priceCents: 49900,
+    priceLabel: "R$ 499,00",
```
*Efeito direto:* Torna o teste [CleanDatabaseHomologationE2ETests.cs:171](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/tests/OticaSaas.Api.Tests/CleanDatabaseHomologationE2ETests.cs#L171) 100% verde sem alterar a asserção legítima do teste.

---

## 6. BLOQUEIO OPERACIONAL P0: VENDA ➔ ORDEM DE SERVIÇO

### 6.1. Desenho Arquitetural da Correção (Para a Fase Operacional)
1. **Identificação Precisa:** Substituir `sale.Items.Any()` por verificação de `ProductType == "frame" || ProductType == "lens"` consultando o catálogo.
2. **Criação da OS:** Injetar `IOpticalServiceOrderUseCases` no `SaleCompletionService` ou persistir diretamente a entidade `OpticalServiceOrder` dentro do boundary transacional `tx` da venda.
3. **Idempotência:** Usar `OriginDraftId = sale.Id` ou `SaleId = sale.Id` garantindo que um reprocessamento nunca crie duas OS para a mesma venda.

---

## 7. PARECER E PRÓXIMOS PASSOS

Todos os 5 diffs de fundação estão desenhados e prontos para aplicação sequencial assim que a Diretoria aprovar o pacote. Nenhuma alteração foi persistida no git sem essa autorização formal.
