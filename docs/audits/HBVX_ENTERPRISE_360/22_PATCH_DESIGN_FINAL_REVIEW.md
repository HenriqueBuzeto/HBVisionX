# 22 — REVISÃO FINAL DE DESIGN DOS PATCHES E CRITÉRIOS DE SANEAMENTO

**Documento:** `22_PATCH_DESIGN_FINAL_REVIEW.md`  
**Data:** 22 de Outubro de 2026  
**Classificação:** Análise Técnica Pré-Implementação de Saneamento  
**Decisão da Diretoria:** **NO-GO PARA PILOTO COM DADOS REAIS / GO PARA PREPARAÇÃO CONTROLADA DOS PATCHES**

---

## 1. INVESTIGAÇÃO DO SNAPSHOT GIT (COMMIT `ff6e9e4`)

### 1.1. Explicação da Contagem de Arquivos (102 vs 140 arquivos)
- A estimativa inicial indicava 74 arquivos modificados e 28 untracked (total de 102).
- Ao executar a adição explícita dos diretórios de código e auditoria (`app/`, `backend/`, `components/`, `docs/`, `features/`, etc.), **38 arquivos adicionais** foram incluídos:
  - 20 novos relatórios e evidências estruturados em `docs/audits/HBVX_ENTERPRISE_360/`.
  - 10 configurações e testes complementares de domínio SaaS (`BranchSubscriptionConfiguration.cs`, `PlatformLegalEntityConfiguration.cs`, etc.).
  - 8 arquivos de rotas do App Router (`app/admin-saas/contracts/page.tsx`, `coupons/page.tsx`, `users/page.tsx`).

### 1.2. Investigação das 107.506 Linhas Adicionadas
A inspeção detalhada do `git show --stat ff6e9e4` comprovou a origem exata das linhas:
- `enterprise_migration_dryrun.sql`: **21.146 linhas** (script SQL de validação de schema).
- `20261016182844_AddEnterpriseSaaSPlatformDomain.Designer.cs`: **35.536 linhas** (código gerado pelo EF Core para metadados de snapshot).
- `20261019175311_AddCommercialDiscountGovernanceAndComplimentaryAccounting.Designer.cs`: **35.630 linhas** (Designer gerado pelo EF Core).
- **Conclusão:** 92.312 linhas (85,8% do volume) são exclusivamente código gerado pelo Entity Framework Core (Designers de Migration) e scripts SQL de homologação. **Não há inclusão de dumps de banco de dados, builds compilados (`bin/obj/.next`) ou dados sensíveis.**

---

## 2. GATE 1 — DESIGN DE ISOLAMENTO DE SESSÕES NO BFF

### 2.1. Problema de Race Condition na Mesma Sessão (Alerta da Diretoria)
Se removermos simplesmente a variável global, duas requisições concorrentes da **mesma sessão** (ex: carregamento simultâneo de dashboard e notificações) tentarão usar o mesmo `refreshToken`. Caso haja rotação de tokens, a primeira requisição consome o refresh token e a segunda falha com HTTP 401, deslogando o usuário indevidamente.

### 2.2. Solução Arquitetural Desenvolvida
Para garantir:
1. **Isolamento estrito entre Tenants/Usuários diferentes** (eliminar o vazamento de memória global).
2. **Deduplicação de refresh para a MESMA sessão**:
- Criar um `Map<string, Promise<string | null>>` com chave baseada em um hash criptográfico seguro (SHA-256) do `refreshToken` da requisição atual.
- Se duas requisições da mesma sessão chegarem simultaneamente, ambas compartilham a mesma promessa vinculada àquele token.
- Sessões de outros usuários geram hashes diferentes e executam ciclos totalmente isolados.
- Ao concluir a promessa, a chave é imediatamente removida do `Map` no bloco `finally`, evitando vazamentos de memória no Node.js.

#### Diff Proposto (`app/api/_proxy/backendFetch.ts`):
```typescript
import { createHash } from "crypto";

// Map isolado com chave derivada do próprio token da sessão
const sessionRefreshMap = new Map<string, Promise<string | null>>();

async function tryRefreshTokens(requestHeaders?: Headers): Promise<string | null> {
  let refreshToken: string | null = null;
  try {
    const jar = cookies();
    const names = getAuthCookieNames();
    refreshToken = jar.get(names.refreshToken)?.value ?? jar.get("refresh_token")?.value ?? null;
  } catch {}

  if (!refreshToken && requestHeaders) {
    const rawCookie = requestHeaders.get("cookie") ?? "";
    const match = rawCookie.match(/(?:refresh_token|refreshToken)=([^;]+)/);
    if (match) refreshToken = decodeURIComponent(match[1]);
  }

  if (!refreshToken) return null;

  // Derivação segura sem expor o token bruto
  const sessionKey = createHash("sha256").update(refreshToken).digest("hex");

  const existingPromise = sessionRefreshMap.get(sessionKey);
  if (existingPromise) {
    return existingPromise;
  }

  const refreshPromise = (async () => {
    try {
      const url = buildUrl("/auth/refresh");
      const res = await fetch(url.toString(), {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ refreshToken }),
        cache: "no-store",
      });

      if (!res.ok) return null;
      const data = await res.json();
      const accessToken = String(data?.accessToken ?? "");
      const nextRefreshToken = String(data?.refreshToken ?? "");

      if (accessToken && nextRefreshToken) {
        setAuthCookies({
          accessToken,
          refreshToken: nextRefreshToken,
          accessMaxAgeSeconds: data?.accessTokenExpiresInSeconds ?? 900,
          refreshMaxAgeSeconds: data?.refreshTokenExpiresInSeconds ?? 1209600,
        });
        return accessToken;
      }
      return null;
    } finally {
      sessionRefreshMap.delete(sessionKey);
    }
  })();

  sessionRefreshMap.set(sessionKey, refreshPromise);
  return refreshPromise;
}
```

---

## 3. GATE 2 — NEXT.JS: ADEQUAÇÃO ÀS CVES E PLANO LTS

### 3.1. Reconhecimento da CVE-2025-30218
- Como apontado pela Diretoria, a versão **14.2.25** possui a vulnerabilidade **CVE-2025-30218** (GHSA-223j-4rm8-mrmf - vazamento de header interno do middleware).
- A versão mínima da linha 14 que mitiga ambas é a **14.2.26**.

### 3.2. Estratégia de Atualização Recomendada
1. **Passo Imediato de Blindagem:** Elevação para `next: "14.2.26"` (compatível com React 18.3.1 e dependências atuais de UI sem quebra).
2. **Requisito Obrigatório Pré-Piloto:** Validação da migração para **Next.js 15 LTS** (com React 19) em branch isolada de homologação, garantindo conformidade com a política oficial de suporte.

---

## 4. GATE 3 — DESIGN TRANSACIONAL DO MODO CONFIANÇA (LOCK PESSIMISTA)

### 4.1. Escopo e Protocolo Unificado
Para assegurar que nenhuma concessão fure o bloqueio, todas as rotas que concedem ou renovam confiança devem passar pelo mesmo método transacional em `AdminTrustReleaseService.cs`.

#### Implementação C# Proposta:
```csharp
public async Task GrantTrustReleaseAsync(
    Guid tenantId,
    int days,
    string reason,
    Guid adminUserId,
    CancellationToken cancellationToken)
{
    if (days < 1 || days > 3)
        throw new ArgumentOutOfRangeException(nameof(days), "Máximo de 72 horas permitido.");

    await using var tx = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
    try
    {
        // 1. Lock pessimista FOR UPDATE na tabela tenants (nome físico mapeado pelo EF Core)
        var tenant = await _dbContext.Tenants
            .FromSqlInterpolated($"SELECT * FROM tenants WHERE id = {tenantId} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

        if (tenant == null) throw new KeyNotFoundException("Tenant não encontrado.");

        // 2. Verificação de liberação ativa sob o lock
        var hasActive = await _dbContext.TrustReleases
            .AnyAsync(r => r.TenantId == tenantId && r.Status == "active", cancellationToken);
        if (hasActive) throw new InvalidOperationException("Tenant já possui liberação ativa.");

        // 3. Janela móvel de 30 dias contínuos
        var now = DateTimeOffset.UtcNow;
        var thirtyDaysAgo = now.AddDays(-30);
        var recentGrant = await _dbContext.TrustReleases
            .AnyAsync(r => r.TenantId == tenantId && r.CreatedAt >= thirtyDaysAgo, cancellationToken);
        if (recentGrant) throw new InvalidOperationException("Limite de 30 dias móveis atingido.");

        // 4. Inserção da liberação e atualização do estado
        var trustRelease = new TrustRelease
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Reason = reason,
            StartDate = now,
            EndDate = now.AddDays(days),
            RequestedByUserId = adminUserId,
            ApprovedByUserId = adminUserId,
            PreviousBillingStatus = tenant.SubscriptionStatus,
            PreviousAccessStatus = tenant.Status,
            MaximumDaysAllowed = days,
            Status = "active",
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.TrustReleases.Add(trustRelease);
        tenant.SubscriptionStatus = "TrustRelease";
        tenant.Status = "active";
        tenant.AccessRestrictionMode = "FullAccess";
        tenant.UpdatedAt = now;

        await _dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        _cache.Remove($"tenant-access-{tenantId}");
    }
    catch
    {
        await tx.RollbackAsync(cancellationToken);
        throw;
    }
}
```

---

## 5. GATE 5 — PLANOS COMERCIAIS E CATALOGOS LEGADOS

### 5.1. Identificação de Planos Legados (Start, Pro, Plus)
A inspeção do arquivo `features/plans/pricingPlans.ts` revelou que o frontend ainda possui resquícios da arquitetura comercial antiga com 3 planos:
- `start` (R$ 239,90)
- `pro` (R$ 339,90)
- `plus` (R$ 499,00)
Enquanto o backend `CommercialPlanCatalog.cs` e a governança de contratos utilizam o modelo oficial de 2 planos:
- **BASIC:** R$ 299,00
- **PRO:** R$ 499,00

### 5.2. Plano de Saneamento do Catálogo
A equalização definitiva exige:
1. Alinhar o frontend `pricingPlans.ts` para exibir exclusivamente **Basic** e **Pro**.
2. Garantir que cadastros novos aceitem apenas os códigos `BASIC` e `PRO`.
3. Manter compatibilidade de leitura com contratos históricos existentes que eventualmente portem planos legados.

---

## 6. GATE 6 — IDEMPOTÊNCIA FINANCEIRA E COMPARAÇÃO DE TOKEN

### 6.1. Proteção contra PAYMENT_CONFIRMED e PAYMENT_RECEIVED Simultâneos
Para evitar duplicação no Ledger caso o Asaas envie `PAYMENT_CONFIRMED` e `PAYMENT_RECEIVED` com EventIds distintos:
- A verificação de lançamento contábil deve travar a linha da fatura `SubscriptionInvoices` com `FOR UPDATE`.
- O razão contábil `TenantFinancialLedgers` deve manter uma chave de idempotência de negócio: `reference_id` (InvoiceId) + `transaction_category` (ReceitaPrincipal).
- O primeiro evento liquida a fatura e gera o crédito no Ledger; o segundo evento apenas atualiza o `provider_status` para `CONFIRMED` sem gerar novo lançamento contábil.

### 6.2. Comparação em Tempo Constante (FixedTimeEquals)
```csharp
byte[] a = Encoding.UTF8.GetBytes(receivedToken);
byte[] b = Encoding.UTF8.GetBytes(configuredToken);
if (a.Length != b.Length || !CryptographicOperations.FixedTimeEquals(a, b))
{
    return StatusCode(StatusCodes.Status401Unauthorized, new { message = "Token inválido." });
}
```

---

## 7. MATRIZ EXECUTIVA E PRÓXIMAS AÇÕES

| Gate | Requisito da Diretoria | Status do Design | Condição para Aplicação |
|---|---|:---:|---|
| **Gate 1 — Sessões** | Deduplicação por hash de token na mesma sessão + isolamento entre sessões | **DESENHADO** | Aguarda autorização formal do diff. |
| **Gate 2 — Next.js** | Alvo revisado para 14.2.26 + plano de migração para Next 15 LTS | **DESENHADO** | Aguarda autorização formal do diff. |
| **Gate 3 — Confiança** | Lock pessimista `FOR UPDATE` no Tenant dentro de transação | **DESENHADO** | Aguarda autorização formal do diff. |
| **Gate 5 — Preços** | Unificação de Basic (R$ 299,00) e Pro (R$ 499,00), limpando Start/Plus | **DESENHADO** | Aguarda autorização formal do diff. |
| **Gate 6 — Asaas** | `FixedTimeEquals` + Ledger com chave de negócio única por fatura | **DESENHADO** | Aguarda autorização formal do diff. |

**Nenhum código foi modificado nesta etapa.** Todos os patches e testes estão prontos para execução controlada assim que a Diretoria manifestar aprovação expressa.
