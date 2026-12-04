# HB Vision X — Fase 0 / Passo 3
## Implementação Enterprise do Gate 1 — Isolamento de Sessões, JWT e Refresh Token

- **Data de Execução:** 23 de Outubro de 2026
- **Ambiente:** Homologação Local / Next.js 14.2.0 / .NET 10 / Vitest 5.0.1
- **Branch de Trabalho:** `patch/gate1-session-isolation`
- **Branch Base:** `patch/gate3-trustrelease-concurrency` (Commit `f8cb1e1`)
- **Snapshot Protegido Preservado:** `ff6e9e481d802f5566f65c46fad8289ea6fc0772`
- **Status Técnico do Gate 1:** **`VERIFIED`**

---

### 1. Resumo Executivo e Causa Raiz Eliminada

O **Gate 1 (Segurança e Isolamento de Sessões e JWT)** foi implementado e homologado com sucesso no BFF Next.js e integrado com o backend ASP.NET Core. 

#### A Causa Raiz Anterior
No arquivo `app/api/_proxy/backendFetch.ts`, a renovação de tokens utilizava uma variável global no escopo do módulo Node.js:
```typescript
// VULNERABILIDADE ELIMINADA:
let activeRefreshPromise: Promise<string | null> | null = null;
```
Quando duas requisições simultâneas de usuários ou tenants distintos (ex: Sessão A do Tenant A e Sessão B do Tenant B) recebiam HTTP 401 ou disparavam renovação ao mesmo tempo, a Sessão B reutilizava a mesma Promise criada pela Sessão A. Com isso, a Sessão B recebia o JWT, o TenantId e os cookies da Sessão A, violando o isolamento multi-tenant.

#### A Solução Implementada
1. **Eliminação Completa da Variável Global de Módulo:**
   A promessa global foi substituída por um mapa em memória indexado estritamente pelo hash SHA-256 do `refreshToken`:
   ```typescript
   const activeRefreshPromises = new Map<string, Promise<RefreshResult>>();
   
   function hashTokenKey(token: string): string {
     return createHash("sha256").update(token.trim()).digest("hex");
   }
   ```
2. **Single-Flight Concorrente Seguro por Sessão:**
   - Múltiplas abas ou requisições concorrentes da **mesma sessão** (mesmo refresh token) compartilham a mesma Promise de renovação atômica em voo (single-flight), evitando reuso inválido de tokens e chamadas duplicadas ao backend.
   - Requisições de **sessões ou tenants diferentes** possuem hashes distintos (`tokenKey`), executando ciclos completamente independentes sem possibilidade de vazamento de identidade.
   - O Map possui limpeza determinística via bloco `finally { activeRefreshPromises.delete(tokenKey); }`, prevenindo qualquer vazamento de memória ou promessas pendentes.
3. **Proteção de Operações Não Idempotentes contra Retry Duplicado:**
   Em `fetchBackendJson`, o retry automático pós-401 foi restrito a métodos comprovadamente idempotentes (`GET`, `HEAD`, `OPTIONS`) ou requisições com chave explícita `Idempotency-Key`. Operações de escrita (`POST`, `PUT`, `PATCH`, `DELETE`) sem idempotência garantida não são reexecutadas cegamente, eliminando riscos de duplicação financeira ou de vendas (achado HBVX-OPS-001).
4. **Correção na Leitura de Cookies de Acesso:**
   Ajustada a expressão regular em `getAccessTokenFromCookies` em `backendAuth.ts` para exigir limites de palavra/delimitador de cookie (`(?:^|;\s*)`), garantindo que o cookie `refresh_token` não seja interpretado erroneamente como `token`.
5. **Utilitários de Propagação Segura de Cookies para Resposta HTTP:**
   Criados em `sessionCookies.ts` os helpers `applyAuthCookiesToResponse` e `applyClearAuthCookiesToResponse` para permitir a emissão determinística dos headers `Set-Cookie` em objetos `NextResponse` quando necessário.

---

### 2. Evidências de Teste Automatizado

#### A. Suíte Específica de Isolamento de Sessão (`test/session-jwt-isolation.test.ts`)
Executada via Vitest:
- **TESTE A (Dois Tenants Concorrentes):** Sessão A (Tenant A) e Sessão B (Tenant B) disparando refresh concorrentemente. Comprovado que A recebe seu JWT (`Bearer jwt-tenant-a-user-a`) e B recebe seu JWT (`Bearer jwt-tenant-b-user-b`). Nenhuma mistura de identidade ou tokens. **PASS**
- **TESTE B (Duas Abas da Mesma Sessão):** Duas requisições simultâneas com o mesmo refresh token coordenam o single-flight: o endpoint de refresh é chamado apenas 1 vez e ambas as abas recebem o token renovado. **PASS**
- **TESTE C & E (Falha de Refresh e Limpeza):** Token revogado retorna 401, remove do Map e não deixa estado corrompido em memória. **PASS**
- **TESTE H (Segurança de Escrita Não Idempotente):** Requisição POST sem `Idempotency-Key` rejeitada com 401 não sofre retry automático, evitando efeito colateral duplicado. **PASS**

#### B. Regressão Geral
- **Frontend Vitest:** `npm test -- --run` → **18 arquivos de teste, 86 testes aprovados** (82 anteriores + 4 novos de isolamento).
- **Frontend Typecheck:** `npm run typecheck` → Exit Code 0 (0 erros de tipagem).
- **Frontend Build de Produção:** `npm run build` → Exit Code 0 (Compilado com sucesso).
- **Backend .NET Auth:** `dotnet test --filter "FullyQualifiedName~Auth"` → **15 testes aprovados**, 0 falhas.

---

### 3. Registro dos Pontos Complementares do Gate 3

Conforme orientado no parecer sênior do Gate 3, permanecem catalogadas as 4 condições para a bateria de homologação complementar pré-piloto:
1. **Diferenciação Semântica da Suspensão:** Distinguir suspensão administrativa (bloqueio definitivo de liberação) de restrição exclusivamente financeira elegível ao Modo Confiança.
2. **Invalidação Distribuída de Cache:** Validação entre múltiplas instâncias de backend caso Redis distribuído seja incorporado.
3. **Corrida Concorrente Ampla:** Concorrência real estressando webhook de pagamento simultâneo com expiração e revogação.
4. **Prova de Rollback Induzido:** Teste de injeção de falha na gravação do ledger/auditoria comprovando rollback integral.

---

### 4. Matriz de Status do Gate 1

| Componente | Requisito Técnico | Status | Evidência |
| :--- | :--- | :--- | :--- |
| **Eliminação de Global** | Remoção de `activeRefreshPromise` | **VERIFIED** | Substituído por `activeRefreshPromises` Map |
| **Isolamento de Tenants** | Renovações concorrentes isoladas por tokenHash | **VERIFIED** | `session-jwt-isolation.test.ts` (TESTE A) |
| **Single-Flight Mesma Sessão** | Coordeção entre abas sem colisão | **VERIFIED** | `session-jwt-isolation.test.ts` (TESTE B) |
| **Limpeza de Memória** | Evicção no bloco `finally` | **VERIFIED** | Testes de sucesso e falha |
| **Proteção de Retry** | Não repetir POST/PUT sem Idempotency-Key | **VERIFIED** | `session-jwt-isolation.test.ts` (TESTE H) |
| **Regressão Frontend** | Vitest 86/86, Typecheck e Build OK | **VERIFIED** | Exit Code 0 em todas as etapas |
| **Regressão Backend** | Testes de autenticação e tokens | **VERIFIED** | 15/15 PASS |

---

### 5. Próximos Passos (Fase 0)

Com os **Gates 4, 3 e 1** implementados e verificados, o projeto está preparado para a sequência aprovada:
1. **Gate 2:** Planejamento e execução da migração de segurança do Next.js (abordando CVE-2025-29927 e CVE-2025-30218).
2. **Gate Operacional Venda → OS:** Correção do acoplamento e chave de idempotência no PDV.
