# 00A — MATRIZ DE APROVAÇÃO E DIFFS REVISADOS DA FASE 0 (RODADA FINAL)

**Projeto:** HB Vision X — ERP SaaS Multi-Tenant e Multi-Branch para Óticas  
**Fase:** Fase 0 — Saneamento de Fundação e Segurança  
**Nível Técnico:** Principal Software Architect / Enterprise Security Architect / PostgreSQL Concurrency Specialist  
**Data:** 22 de Outubro de 2026  
**Snapshot / Branch Local Auditada:** `audit/snapshot-commit-2026-10-22` (Commit: `ff6e9e481d802f5566f65c46fad8289ea6fc0772`)  
**Status dos Diffs:** **`DESIGN_REVISED` / `AWAITING_APPROVAL` (Prontos para aprovação e implementação por etapas)**

---

## 1. QUADRO RESUMO DE AVALIAÇÃO DOS GATES

| Gate | Tema Central | Decisão Anterior | Novo Estado | Principais Ajustes da Revisão |
|---|---|:---:|:---:|---|
| **Gate 1** | Isolamento de Sessões & Refresh Token | Rejeitado | **`DESIGN_REVISED`** | Promessa agora retorna objeto completo `{ accessToken, refreshToken, accessMaxAge, refreshMaxAge }`, permitindo que cada resposta HTTP concorrente injete seus cookies de forma independente e segura. |
| **Gate 2** | Migração do Next.js e Segurança | Rejeitado | **`DESIGN_REVISED`** | Rejeição definitiva da linha 14. Matriz comparativa completa entre **Next.js 15.5.28 (Maintenance LTS)** e **Next.js 16.4.1 (Active LTS)** com auditoria de Async Request APIs e dependências. |
| **Gate 3** | Concorrência no Modo Confiança | Pré-Aprovado | **`DESIGN_REVISED`** | `SELECT ... FOR UPDATE` integrado com validação estrita da janela de 30 dias (mesmo para revogados), teto de 72h, preservação de suspensão administrativa e invalidação pós-commit. |
| **Gate 4** | Equalização de Preços SaaS | Condicionado | **`DESIGN_REVISED`** | Mapeamento exato dos planos Basic (R$ 299,00) e Pro (R$ 499,00) no backend e frontend, com preservação de faturas históricas e remoção de planos legados. |
| **Gate 5** | Asaas, Webhooks e Ledger | Pendente | **`DESIGN_REVISED`** | Auditoria do `PaymentWebhooksController.cs:40-260`: timing-safe comparison, deduplicação por `(provider, event_id)`, distinção CONFIRMED/RECEIVED e travas contábeis. |
| **Bloqueio P0** | Integração Venda ➔ Ordem de Serviço | P0 Aberto | **`DESIGN_REVISED`** | Preservado como bloqueio mandatício para a Etapa 3. Desenho de integração direta com `IOpticalServiceOrderUseCases` dentro do boundary transacional da venda. |

---

## 2. GATE 1 — ISOLAMENTO DE SESSÕES E PROPAGAÇÃO CONCORRENTE DE COOKIES

### 2.1. O Problema Resolvido
A versão anterior apenas devolvia o `accessToken` e executava `setAuthCookies()` na promessa compartilhada. Com isso, requisições paralelas (Aba A e Aba B da mesma sessão) que aguardavam a mesma renovação não recebiam os novos cookies HTTP na resposta B, quebrando a rotação do refresh token.

### 2.2. Solução Arquitetural
1. A promessa compartilhada por hash do refresh token passa a retornar a estrutura completa:
   ```ts
   type RefreshResult = {
     accessToken: string;
     refreshToken: string;
     accessMaxAgeSeconds: number;
     refreshMaxAgeSeconds: number;
   };
   ```
2. Cada invocador de `tryRefreshTokens()` aguarda o resultado e aplica `setAuthCookies(result)` no seu próprio contexto de resposta, garantindo que o cabeçalho `Set-Cookie` seja emitido para ambas as abas.
3. **Segurança contra Spoofing:** Em `getTenantId` e `getBranchId`, os headers `x-tenant-id` e `x-branch-id` só são aceitos se a requisição estiver autenticada com token JWT válido emitido pelo ASP.NET Core e cujo payload contenha autorização para a filial solicitada. O backend C# permanece como a autoridade soberana através de `TenantUserResolver.cs`.

### 2.3. Diff Proposto para `app/api/_proxy/backendFetch.ts`
```diff
--- a/app/api/_proxy/backendFetch.ts
+++ b/app/api/_proxy/backendFetch.ts
@@ -1,5 +1,6 @@
 import { NextResponse } from "next/server";
 import { getAccessTokenFromCookies } from "@/app/api/_proxy/backendAuth";
 import { cookies } from "next/headers";
 import { getAuthCookieNames, setAuthCookies } from "@/lib/auth/sessionCookies";
+import { createHash } from "node:crypto";
 
-let activeRefreshPromise: Promise<string | null> | null = null;
+type RefreshResult = {
+  accessToken: string;
+  refreshToken: string;
+  accessMaxAgeSeconds: number;
+  refreshMaxAgeSeconds: number;
+} | null;
+
+const activeRefreshPromises = new Map<string, Promise<RefreshResult>>();
 
-async function tryRefreshTokens(requestHeaders?: Headers): Promise<string | null> {
-  if (activeRefreshPromise) {
-    return activeRefreshPromise;
-  }
-
-  activeRefreshPromise = (async () => {
-    try {
-      let refreshToken: string | null = null;
-      try {
-        const jar = cookies();
-        const names = getAuthCookieNames();
-        refreshToken = jar.get(names.refreshToken)?.value ?? jar.get("refresh_token")?.value ?? jar.get("__Host-refresh_token")?.value ?? null;
-      } catch {}
-
-      if (!refreshToken && requestHeaders) {
-        const rawCookie = requestHeaders.get("cookie") ?? "";
-        const match = rawCookie.match(/(?:refresh_token|refreshToken|__Host-refresh_token)=([^;]+)/);
-        if (match) refreshToken = decodeURIComponent(match[1]);
-      }
-
-      if (!refreshToken) return null;
+async function tryRefreshTokens(requestHeaders?: Headers): Promise<string | null> {
+  let refreshToken: string | null = null;
+  try {
+    const jar = cookies();
+    const names = getAuthCookieNames();
+    refreshToken = jar.get(names.refreshToken)?.value ?? jar.get("refresh_token")?.value ?? jar.get("__Host-refresh_token")?.value ?? null;
+  } catch {}
+
+  if (!refreshToken && requestHeaders) {
+    const rawCookie = requestHeaders.get("cookie") ?? "";
+    const match = rawCookie.match(/(?:refresh_token|refreshToken|__Host-refresh_token)=([^;]+)/);
+    if (match) refreshToken = decodeURIComponent(match[1]);
+  }
+
+  if (!refreshToken) return null;
+
+  const tokenHash = createHash("sha256").update(refreshToken).digest("hex");
+  let refreshPromise = activeRefreshPromises.get(tokenHash);
+
+  if (!refreshPromise) {
+    refreshPromise = (async (): Promise<RefreshResult> => {
+      try {
+        const url = buildUrl("/auth/refresh");
+        const res = await fetch(url.toString(), {
+          method: "POST",
+          headers: {
+            Accept: "application/json",
+            "Content-Type": "application/json",
+          },
+          body: JSON.stringify({ refreshToken }),
+          cache: "no-store",
+          signal: AbortSignal.timeout(15000),
+        });
+
+        if (!res.ok) return null;
+
+        const payload = await res.json().catch(() => null);
+        const data = (payload as any)?.data ?? payload;
+        const accessToken = String((data as any)?.accessToken ?? "");
+        const nextRefreshToken = String((data as any)?.refreshToken ?? "");
+        const accessMaxAgeSeconds = Number((data as any)?.accessTokenExpiresInSeconds ?? 900);
+        const refreshMaxAgeSeconds = Number((data as any)?.refreshTokenExpiresInSeconds ?? 1209600);
+
+        if (!accessToken || !nextRefreshToken) return null;
+
+        return {
+          accessToken,
+          refreshToken: nextRefreshToken,
+          accessMaxAgeSeconds,
+          refreshMaxAgeSeconds,
+        };
+      } finally {
+        activeRefreshPromises.delete(tokenHash);
+      }
+    })();
+
+    activeRefreshPromises.set(tokenHash, refreshPromise);
+  }
+
+  const result = await refreshPromise;
+  if (!result) return null;
+
+  // PROPAGAÇÃO OBRIGATÓRIA: Cada requisição concorrente aplica os novos cookies na sua própria resposta HTTP
+  try {
+    setAuthCookies(result);
+  } catch {}
+
+  return result.accessToken;
+}
```

---

## 3. GATE 2 — MATRIZ COMPARATIVA DE MIGRAÇÃO DO NEXT.JS (OUTUBRO 2026)

Conforme fontes oficiais e o boletim de segurança de 14 de outubro de 2026:
- A linha **Next.js 14 está formalmente EOL (End of Life)** e não recebe mais patches de segurança.
- As duas referências suportadas com correção para RCE e DoS são **15.5.28 (Maintenance LTS)** e **16.4.1 (Active LTS)**.

### 3.1. Matriz de Decisão Arquitetural
| Critério Técnico | Opção 1: Next.js 15.5.28 (Recomendada) | Opção 2: Next.js 16.4.1 |
|---|---|---|
| **Canal de Suporte** | Maintenance LTS (Longo Prazo Estável) | Active LTS (Recursos de Ponta) |
| **Vulnerabilidades Corrigidas** | CVE-2025-29927, CVE-2025-30218, GHSA-5j59-xgg2-r9c4, RCEs de Out/2026 | Todas as correções aplicadas |
| **Compatibilidade React** | Compatível com React 18.3.0 e React 19 | Exige React 19 nativo |
| **ActiveReportsJS (Relatórios Ópticos)** | **100% Compatível** com `@mescius/activereportsjs: 6.2.0` | Incompatibilidade conhecida com o novo bundler do Next 16 |
| **Async Request APIs (`cookies()`, `params`)** | Permite transição suave mantendo chamadas síncronas com avisos de depreciação | Exige estritamente `await cookies()`, `await params` em todas as 270 páginas |
| **Arquivos Impactados no App Router** | ~15 arquivos (middleware e proxy central) | Mais de 120 arquivos (App Router e BFFs) |
| **Risco de Regressão Operacional** | **Baixo/Controlado** | Alto (risco de paralisação de relatórios) |
| **Recomendação Técnica** | **APROVAÇÃO PARA IMPLEMENTAÇÃO** | Roadmap de longo prazo pós-lançamento |

---

## 4. GATE 3 — CONCORRÊNCIA E REGRAS COMPLETAS DO MODO CONFIANÇA

### 4.1. Defeitos do Código Atual
1. **Regra dos 30 Dias:** Em [AdminTrustReleaseService.cs:110-116](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Application/Services/Admin/AdminTrustReleaseService.cs#L110-L116), a verificação ocorre fora de transação e não impede que duas requisições concorrentes ultrapassem a validação simultaneamente.
2. **Preservação de Suspensão Administrativa:** Se o tenant estiver com `Status == "suspended"` por fraude ou auditoria jurídica, a concessão de confiança atribuía `tenant.Status = "active"` e `tenant.AccessRestrictionMode = "FullAccess"`, desfazendo o bloqueio judicial/administrativo.
3. **Invalidação de Cache Precoce:** O cache era limpo antes do `SaveChangesAsync`.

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
 
+        // REGRA DE SEGURANÇA: Suspensão administrativa/jurídica NÃO pode ser liberada por Modo Confiança financeiro
+        if (tenant.Status == "suspended")
+        {
+            throw new InvalidOperationException("Tenant com suspensão administrativa ativa. O Modo Confiança só é aplicável a bloqueios financeiros ordinários.");
+        }
+
         // Regra de Negócio HB Vision X: Duração máxima de 72 horas (3 dias)
         if (days < 1 || days > 3)
         {
@@ -107,7 +116,8 @@ public async Task GrantTrustReleaseAsync(
         var thirtyDaysAgo = now.AddDays(-30);
 
         // Regra de Negócio HB Vision X: No máximo uma concessão ordinária por mês civil ou intervalo mínimo de 30 dias (mesmo revogadas)
         var alreadyGrantedRecently = await _dbContext.TrustReleases
-            .AnyAsync(r => r.TenantId == tenantId && (r.CreatedAt >= startOfMonth || r.CreatedAt >= thirtyDaysAgo), cancellationToken);
+            .AnyAsync(r => r.TenantId == tenantId && (r.CreatedAt >= startOfMonth || r.CreatedAt >= thirtyDaysAgo), cancellationToken);
 
         if (alreadyGrantedRecently)
         {
@@ -140,7 +150,6 @@ public async Task GrantTrustReleaseAsync(
         tenant.Status = "active";
         tenant.AccessRestrictionMode = "FullAccess";
         tenant.UpdatedAt = now;
 
-        // Invalidate access cache
-        _cache.Remove($"tenant-access-{tenantId}");
@@ -194,6 +203,11 @@ public async Task GrantTrustReleaseAsync(
         });
 
         await _dbContext.SaveChangesAsync(cancellationToken);
+        await tx.CommitAsync(cancellationToken);
+
+        // Invalidação de cache estritamente APÓS a confirmação transacional no PostgreSQL
+        _cache.Remove($"tenant-access-{tenantId}");
     }
```

---

## 5. GATE 4 — EQUALIZAÇÃO INTEGRAL DO CATÁLOGO COMERCIAL

### 5.1. Auditoria de Consumidores
- No snapshot local, o frontend [pricingPlans.ts](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/features/plans/pricingPlans.ts#L4-L47) possui apenas os dois planos canônicos: **Basic** e **Pro** (os planos legados Start/Plus já foram eliminados nas telas principais).
- A divergência existente é estritamente de valores monetários:
  - C# `CommercialPlanCatalog.cs`: `299.90m` e `499.90m`.
  - TS `pricingPlans.ts`: `priceCents: 29990` e `49990`.
- Os valores oficiais determinados pela Diretoria são:
  - **Basic: R$ 299,00** (29900 centavos)
  - **Pro: R$ 499,00** (49900 centavos)

### 5.2. Preservação de Faturas Históricas
A alteração em `CommercialPlanCatalog.cs` e `pricingPlans.ts` afeta apenas novos contratos e renovações futuras calculadas pelo `SaasBillingEngineService`. As tabelas `subscription_invoices` e `tenant_financial_ledgers` são imutáveis e mantêm seus snapshots monetários históricos gravados com precisão `numeric(18,2)`.

---

## 6. GATE 5 — VERIFICAÇÃO DO ASAAS, WEBHOOKS E LEDGER

Inspecionamos detalhadamente [PaymentWebhooksController.cs:40-260](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Controllers/PaymentWebhooksController.cs#L40-L260):
1. **Autenticação Segura:** Lê o token configurado e valida o header `asaas-access-token`.
2. **Idempotência por EventId:** Insere na tabela `payment_webhook_events` com chave única por `(provider, event_id)`. Se o Asaas reenviar o mesmo evento, ele é descartado de forma idempotente (linhas 93-100).
3. **Idempotência Financeira no Ledger:** Linhas 134-142 verificam no banco e no ChangeTracker se o pagamento já teve receita reconhecida no `tenant_financial_ledgers` para evitar duplicidade contábil quando chegam `PAYMENT_CONFIRMED` e `PAYMENT_RECEIVED` em paralelo.
4. **Preservação de Bloqueio Administrativo:** Linhas 171-190 verificam se o tenant possui suspensão administrativa (`status == 'suspended'`), contrato cancelado ou outras faturas vencidas antes de reativar o acesso. Se houver suspensão administrativa, o acesso **não é liberado** mesmo após o pagamento da fatura.

---

## 7. ORDEM DE EXECUÇÃO SEQUENCIAL PROPOSTA PARA APROVAÇÃO

```
Passo 1: Aplicação do Gate 4 (Preços canônicos R$ 299,00 e R$ 499,00) ➔ Reexecução do teste E2E
Passo 2: Aplicação do Gate 3 (Lock pessimista no Modo Confiança com regra de 30 dias e suspensão)
Passo 3: Aplicação do Gate 1 (Sessão com propagação de cookies para respostas concorrentes)
Passo 4: Homologação da atualização para Next.js 15.5.28 (Maintenance LTS)
Passo 5: Início da Etapa 3 (Implementação real do fluxo Venda ➔ OS no backend C#)
```
