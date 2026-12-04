# 21 — PARECER DA DIRETORIA, REVISÃO DE PATCHES E GATES EM ABERTO

**Data de Emissão:** 22 de Outubro de 2026  
**Nível:** Parecer da Diretoria Executiva & Engenharia Sênior  
**Decisão Consolidada:** **NO-GO PARA PILOTO COM DADOS REAIS / GO PARA SANEAMENTO CONTROLADO E HOMOLOGAÇÃO EM STAGING**  
**SHA do Commit de Preservação:** `ff6e9e481d802f5566f65c46fad8289ea6fc0772` (Branch `audit/snapshot-commit-2026-10-22`)

---

## 1. RECLASSIFICAÇÃO OFICIAL DOS 9 GATES

| Gate | Situação Anterior | Situação Reclassificada | Causa e Justificativa da Reclassificação |
|---|:---:|:---:|---|
| **Gate 0 — Snapshot** | PASS (Provisório) | **PASS (Comprovado)** | Commit `ff6e9e4` criado preservando 140 arquivos (107.506 inserções) sem push remoto. |
| **Gate 1 — Sessões & JWT** | CONFIRMED_DEFECT | **AWAITING_PATCH_APPROVAL** | Causa raiz identificada (`activeRefreshPromise`). Patch com isolamento estrito desenhado. |
| **Gate 2 — Dependências** | CONFIRMED_DEFECT | **REJECTED_AND_REPLANNED** | **Patch 14.2.24 rejeitado:** A CVE-2025-29927 só é corrigida a partir de 14.2.25. Planejada migração Next LTS. |
| **Gate 3 — Modo Confiança** | CONFIRMED_DEFECT | **AWAITING_TRANSACTION_DESIGN** | **Índice parcial rejeitado:** `now()` não é imutável em índices PostgreSQL. Aprovado desenho transacional com lock `FOR UPDATE`. |
| **Gate 4 — Control Plane CEO** | DIAGNOSTIC_COMPLETED | **PARTIAL_VERIFIED** | Ações críticas mapeadas; tela `/transfer` classificada formalmente como protótipo isolado sem efeito no banco. |
| **Gate 5 — Preços Comerciais** | AWAITING_APPROVAL | **BLOCKED_PENDING_RATIFICATION** | Referência canônica ratificada pela diretoria: **Basic R$ 299,00** e **Pro R$ 499,00**. Proposta de equalização detalhada. |
| **Gate 6 — Asaas & Webhooks** | PASS / P2 | **PARTIAL_VERIFIED** | Idempotência física comprovada por Unique Index. Timing attack a sanar com `FixedTimeEquals`. Teste de entrega externa pendente. |
| **Gate 7 — Regressão E2E** | PASS (Incorreto) | **NOT_PASSED (814/815)** | Reclassificado: a jornada limpa falhou na asserção de preço. Regressão integral exige 815/815 aprovados em base limpa. |
| **Gate 8 — Disaster Recovery** | CONDITIONAL PASS | **INSUFFICIENT_EVIDENCE** | Observabilidade confirmada, mas restauração real (`pg_restore` cronometrado) ainda não foi executada fisicamente. |

---

## 2. DETALHAMENTO DAS CORREÇÕES E DESENHOS TÉCNICOS

### 2.1. GATE 2 — CORREÇÃO DO ERRO DO NEXT.JS (CVE-2025-29927)
- **Correção da Auditoria:** O parecer da diretoria está absolutamente correto. A versão `14.2.24` **NÃO** corrige a vulnerabilidade CVE-2025-29927 (GHSA-f82v-jwr5-mffw); o patch específico na linha 14 só ingressou na versão **14.2.25**.
- **Estratégia de Transição:**
  1. *Fase Imediata (Staging):* Elevação pontual para `next: "14.2.25"` preservando React 18 e compatibilidade com ActiveReportsJS.
  2. *Fase Estrutural (Pós-Piloto):* Planejar a migração para a linha Next.js 15 LTS com testes de compatibilidade de bibliotecas.

### 2.2. GATE 3 — DESENHO TRANSACIONAL DO MODO CONFIANÇA (SEM ÍNDICE PARCIAL INVÁLIDO)
- Conforme alertado, um índice parcial PostgreSQL não aceita predicados dinâmicos como `CreatedAt >= now() - INTERVAL '30 days'` porque o PostgreSQL exige imutabilidade em expressões de índices.
- **Desenho Transacional Aprovado para Preparação:**
  ```csharp
  await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
  
  // 1. Lock pessimista na linha do Tenant (proprietário estável da concessão)
  var tenant = await _dbContext.Tenants
      .FromSqlInterpolated($"SELECT * FROM tenants WHERE id = {tenantId} FOR UPDATE")
      .FirstOrDefaultAsync(cancellationToken);
      
  // 2. Consulta de concessões anteriores garantida sob o lock
  var thirtyDaysAgo = DateTimeOffset.UtcNow.AddDays(-30);
  var recentGrant = await _dbContext.TrustReleases
      .AnyAsync(r => r.TenantId == tenantId && r.CreatedAt >= thirtyDaysAgo, cancellationToken);
      
  if (recentGrant) throw new InvalidOperationException("Limite de janela móvel de 30 dias atingido.");
  
  // 3. Gravação da liberação e commit atômico
  _dbContext.TrustReleases.Add(trustRelease);
  await _dbContext.SaveChangesAsync(cancellationToken);
  await transaction.CommitAsync(cancellationToken);
  ```

### 2.3. GATE 1 — PROPOSTA DE ISOLAMENTO DE SESSÕES NO BFF
- Eliminar completamente a variável de módulo `let activeRefreshPromise`.
- Na função `fetchBackendJson`: se receber HTTP 401, a tentativa de renovação ocorre estritamente dentro do contexto do `requestHeaders` daquela requisição.
- Cada requisição que falha com 401 tenta renovar seu próprio refresh token e atualiza seus próprios cookies, sem expor ou compartilhar a promessa com outras requisições concorrentes na memória do processo Node.js.

### 2.4. GATE 5 — PLANO DE EQUALIZAÇÃO DE PREÇOS (R$ 299,00 / R$ 499,00)
A diretoria definiu os valores canônicos:
- **Plano Basic:** R$ 299,00 por loja/mês.
- **Plano Pro:** R$ 499,00 por loja/mês.
- **Ações necessárias para equalização:**
  1. `CommercialPlanCatalog.cs`: Alterar `BasicMonthlyPrice = 299.00m` e `ProMonthlyPrice = 499.00m`.
  2. `features/plans/pricingPlans.ts`: Alterar `priceCents: 29900` e labels para `R$ 299,00`.
  3. Com isso, o teste `CleanDatabaseHomologationE2ETests.cs:171` passará legitimamente sem necessidade de alterar o assert, atingindo 815/815 testes verdes.
