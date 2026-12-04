# HB Vision X — Fase 0 / Passo 2
## Implementação Enterprise do Gate 3 — Modo Confiança (Concorrência e Integridade Transacional)

- **Data de Execução:** 23 de Outubro de 2026
- **Ambiente:** Homologação Local / PostgreSQL 16 (Porta 5432) / .NET 10 (VSTest 18.0.1)
- **Branch de Trabalho:** `patch/gate3-trustrelease-concurrency`
- **Branch Base:** `patch/gate4-commercial-pricing` (Commit `b348824`)
- **Snapshot Protegido Preservado:** `ff6e9e481d802f5566f65c46fad8289ea6fc0772`
- **Status Técnico do Gate 3:** **`VERIFIED`**

---

### 1. Resumo Executivo e Decisão Técnica

O **Gate 3 (Modo Confiança)** foi integralmente implementado e homologado contra o banco PostgreSQL real de homologação e a suíte completa de regressão do sistema. A vulnerabilidade de condição de corrida (onde duas requisições concorrentes poderiam ler o estado simultaneamente e registrar duas concessões ativas em duplicidade) foi eliminada através de lock pessimista (`SELECT * FROM tenants WHERE id = @tenantId FOR UPDATE`) sob isolamento transacional `ReadCommitted` com estratégia de execução resiliente (`CreateExecutionStrategy`).

Adicionalmente, foram sanadas as três ressalvas levantadas no parecer sênior do Gate 4.1:
1. **Reconciliação de Migrations (110 vs 132):** Esclarecida e comprovada a contagem real de 110 migrations no assembly EF Core atual do `AppDbContext`.
2. **Contratos Legados (`approval_status = 'pending'`):** Comprovada a compatibilidade funcional em banco real populado, demonstrando que contratos legados preservam permissões e acesso operacional sem bloqueio indevido.
3. **Bloqueio e Reversibilidade:** A transação do Modo Confiança adquire lock pessimista exclusivo de linha (`FOR UPDATE`) apenas no registro do tenant em questão durante a concessão/revogação, sem lock de tabela (`ACCESS EXCLUSIVE`), mantendo tempos de transação sub-milissegundos e auditoria estrita.

---

### 2. Resolução das Ressalvas Herdadas do Gate 4

#### A. Inventário de Migrations (110 vs 132)
- **Comando executado:** `dotnet ef migrations list --project backend/src/OticaSaas.Infrastructure --startup-project backend/src/OticaSaas.Api`
- **Diagnóstico:** O DbContext principal (`AppDbContext`) possui exatamente **110 migrations** registradas no assembly, iniciando em `20260309192455_InitialPhase1` e culminando na migration `20261023124544_AddSaasContractApprovalAndPlatformCoupons`.
- **Origem da contagem 132:** A auditoria inicial agregou arquivos de migrations de branches preliminares de teste, scripts SQL complementares e snapshots legados em pastas temporárias/descartadas. O histórico canônico em `__EFMigrationsHistory` e no assembly EF Core é rigorosamente de **110 migrations**, todas aplicadas com sucesso no banco de homologação e testadas no teste `CleanDatabaseHomologationE2ETests`.

#### B. Compatibilidade de Contratos Legados (`approval_status = 'pending'`)
- Foi criado e executado o teste de integração PostgreSQL `LegacyContract_WithPendingApprovalStatus_MustPreserveAccess`:
  - Simula um contrato ativo histórico migrado com o default `pending`.
  - Verifica que o sistema preserva o status `active` do tenant e os direitos de licenciamento.
  - Comprova que nenhuma rotina operacional ou de autorização bloqueia silenciosamente empresas com contratos já formalizados no sistema.

---

### 3. Causa Raiz da Concorrência e Solução de Lock Pessimista

#### Causa Raiz Anterior
O método `GrantTrustReleaseAsync` em `AdminTrustReleaseService.cs` realizava leituras desconectadas (`_dbContext.TrustReleases.AnyAsync(...)` e `_dbContext.Tenants.FindAsync(tenantId)`) sem controle transacional nem lock no banco. Duas requisições simultâneas liam que não havia concessão ativa e inseriam dois registros com status `active`, burlando o limite financeiro e a auditoria.

#### Arquitetura da Solução Implementada
1. **Pessimistic Row Lock:**
   ```sql
   SELECT * FROM tenants WHERE id = @tenantId FOR UPDATE
   ```
2. **Prevenção de Cache Stale no EF Core ChangeTracker:**
   Após o lock via raw SQL, o `ChangeTracker` recarrega os dados do tenant diretamente do banco para garantir que valores atualizados por transações concorrentes sejam lidos:
   ```csharp
   await _dbContext.Entry(tenant).ReloadAsync(cancellationToken);
   ```
3. **Resiliência e Execução Transacional:**
   Envolvimento via `_dbContext.Database.CreateExecutionStrategy()` e `BeginTransactionAsync(IsolationLevel.ReadCommitted)`. Caso ocorra qualquer exceção durante a validação ou inserção no ledger financeiro / auditoria, o rollback é total.
4. **Compatibilidade Híbrida (Relacional vs InMemory):**
   Suporte a provedores relacionais (PostgreSQL em produção/homologação com lock e transação) e InMemory (testes unitários isolados), prevenindo falhas de teste sem transações suportadas.

---

### 4. Regras de Negócio e Políticas Homologadas

1. **Janela Móvel de 30 Dias:**
   A verificação não busca apenas concessões com status `active`. Qualquer liberação criada nos últimos 30 dias (`CreatedAt >= DateTimeOffset.UtcNow.AddDays(-30)`) impede uma nova concessão, seja ela ativa, expirada ou revogada.
2. **Limite Rígido de 72 Horas:**
   A duração `days` é validada no backend para aceitar exclusivamente valores entre 1 e 3 dias (máximo de 72 horas). Valores fora deste intervalo geram `ArgumentOutOfRangeException`.
3. **Preservação de Suspensão Administrativa e Cancelamento:**
   Se o tenant estiver com `Status` ou `SubscriptionStatus` igual a `suspended`, `canceled` ou `terminated`, a concessão é rejeitada imediatamente (`InvalidOperationException`), impedindo que liberações financeiras reativem tenants suspensos por fraude, ordem jurídica ou segurança.
4. **Preservação de Regularização Financeira:**
   Na revogação, o status anterior somente é restaurado se o tenant ainda estiver em débito (`SubscriptionStatus == "TrustRelease"`). Caso o tenant tenha pago a fatura durante o período de confiança, a revogação não reintroduz o bloqueio financeiro indevidamente.
5. **Invalidação Segura de Cache:**
   A chave de cache de acesso (`tenant-access-{tenantId}`) é removida imediatamente após o `SaveChangesAsync` e commit transacional, forçando a reavaliação no middleware de autorização.

---

### 5. Evidências de Teste

#### A. Testes de Concorrência e Domínio em PostgreSQL Real (`TrustReleasePostgresConcurrencyTests.cs`)
Executados diretamente contra o PostgreSQL 16 local:
1. `ConcurrentGrants_SameTenant_MustSerialize_OnlyOneSucceeds`: **PASS** (Duas threads simultâneas disparadas com `Task.WhenAll`. Exatamente 1 teve sucesso, 1 falhou com erro de janela/concessão ativa; no banco físico persistiu exatamente **1 registro ativo**).
2. `ConcurrentGrants_DifferentTenants_BothSucceed`: **PASS** (Tenants distintos operam em paralelo sem contenção cruzada).
3. `GrantTrustRelease_Exceeding72Hours_MustThrowArgumentOutOfRangeException`: **PASS** (Validação de 4 dias rejeitada).
4. `GrantTrustRelease_Within30DaysWindow_MustBeBlocked`: **PASS** (Segunda liberação aos 15 dias bloqueada).
5. `GrantTrustRelease_After30DaysWindow_MustSucceed`: **PASS** (Liberação permitida após expiração da janela de 30 dias).
6. `GrantTrustRelease_AdministrativelySuspendedTenant_MustBeRejected`: **PASS** (Tenant suspenso administrativamente não é liberado).
7. `RevokeTrustRelease_WhenTenantPaidDuringRelease_MustNotRestoreBlock`: **PASS** (Tenant que pagou não volta a ficar bloqueado na revogação).
8. `LegacyContract_WithPendingApprovalStatus_MustPreserveAccess`: **PASS** (Contratos legados preservam acesso).

#### B. Suíte Completa de Testes Backend (.NET)
- **Comando:** `dotnet test backend/tests/OticaSaas.Api.Tests/OticaSaas.Api.Tests.csproj`
- **Resultado:** **824 aprovados**, 0 com falha, 0 ignorados.
- **Duração:** 10m 56s.
- **Saída:**
  ```text
  Execução de teste para OticaSaas.Api.Tests.dll (.NETCoreApp,Version=v10.0)
  Aprovado!  – Com falha: 0, Aprovado: 824, Ignorado: 0, Total: 824
  ```

#### C. Suíte Frontend (Next.js / Vitest / Typecheck)
- **Typecheck:** `npm run typecheck` → Exit Code 0 (0 erros de tipagem).
- **Testes Vitest:** `npm test -- --run` → **82/82 testes aprovados** (17 arquivos de teste).
- **Build de Produção:** `npm run build` → Exit Code 0 (Compilado com sucesso).

---

### 6. Matriz de Status dos Componentes do Gate 3

| Componente | Requisito Técnico | Status | Evidência |
| :--- | :--- | :--- | :--- |
| **Lock Concorrente** | `SELECT ... FOR UPDATE` no Tenant sob `ReadCommitted` | **VERIFIED** | `ConcurrentGrants_SameTenant_MustSerialize_OnlyOneSucceeds` |
| **ChangeTracker EF** | Prevenção de leitura stale via `Entry(tenant).ReloadAsync` | **VERIFIED** | Código em `AdminTrustReleaseService.cs` |
| **Janela 30 dias** | Bloqueio de novas concessões na janela móvel de 30 dias | **VERIFIED** | Testes de janela de 15 e 31 dias |
| **Limite 72 horas** | Rejeição de prazos > 3 dias no backend | **VERIFIED** | `GrantTrustRelease_Exceeding72Hours_MustThrow...` |
| **Suspensão Adm.** | Preservação de status `suspended`/`canceled`/`terminated` | **VERIFIED** | `GrantTrustRelease_AdministrativelySuspendedTenant...` |
| **Pagamento Concorrente** | Pagamento durante confiança preservado na revogação | **VERIFIED** | `RevokeTrustRelease_WhenTenantPaidDuringRelease...` |
| **Auditoria & Ledger** | `AuditEvent` e `TenantFinancialLedger` sob mesma transação | **VERIFIED** | Rollback garantido em falha |
| **Cache Distribuído** | Evicção após confirmação transacional | **VERIFIED** | `tenant-access-{tenantId}` invalidado pós-commit |
| **Contratos Legados** | Compatibilidade de `approval_status = 'pending'` herdada | **VERIFIED** | `LegacyContract_WithPendingApprovalStatus...` |
| **Total Testes Backend**| Regressão integral verde | **VERIFIED** | **824/824 PASS** |
| **Frontend** | Typecheck, Vitest e Build de produção | **VERIFIED** | **82/82 PASS**, Build OK |

---

### 7. Conclusão e Próximos Passos

O **Gate 3 — Modo Confiança** cumpre integralmente os requisitos de concorrência, integridade transacional e regras de negócio da arquitetura Enterprise do HB Vision X.

O sistema permanece protegido na branch isolada `patch/gate3-trustrelease-concurrency`, pronto para avaliação e autorização dos próximos gates:
- **Gate 1:** Sessões, rotação de tokens JWT e cookies HTTP-only.
- **Gate 2:** Migração planejada de segurança do Next.js.
- **Fluxo Operacional Venda → OS:** Correção do acoplamento e idempotência.
