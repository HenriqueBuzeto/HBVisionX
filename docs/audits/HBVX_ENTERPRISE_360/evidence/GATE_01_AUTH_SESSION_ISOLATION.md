# EVIDÊNCIA DO GATE 01 — ISOLAMENTO DE SESSÕES, REFRESH TOKEN E BFF

**Data/Hora da Auditoria:** 22/10/2026 15:27  
**Status do Gate:** **CONFIRMED_DEFECT (P0 Crítico — Aguardando Aprovação da Diretoria para Aplicação de Correção)**  
**Arquivo Afetado:** `app/api/_proxy/backendFetch.ts:143-211`

---

## 1. COMPROVAÇÃO TÉCNICA DO DEFEITO (CONFIRMED_DEFECT)

A inspeção detalhada do arquivo `app/api/_proxy/backendFetch.ts` confirmou a presença exata do padrão alertado por GPT Pro e Claude Pro:

```typescript
// Linha 143:
let activeRefreshPromise: Promise<string | null> | null = null;

// Linha 145-148:
async function tryRefreshTokens(requestHeaders?: Headers): Promise<string | null> {
  if (activeRefreshPromise) {
    return activeRefreshPromise;
  }
...
```

### Mecanismo de Exploração e Risco de Vazamento Multi-Tenant:
1. `activeRefreshPromise` é uma variável **global ao escopo do módulo Node.js**.
2. Quando a **Sessão A (Usuário A do Tenant A)** tem seu token expirado (401), ela dispara `tryRefreshTokens`. A promessa global é iniciada usando o cookie da Sessão A.
3. Se concorrentemente a **Sessão B (Usuário B do Tenant B)** também recebe um 401 ou entra sem access token na mesma instância do Node.js, `if (activeRefreshPromise)` avalia como `true`.
4. A Sessão B **aguarda e recebe o `accessToken` gerado para a Sessão A**.
5. Na linha 270:
   ```typescript
   retryHeaders.set("Authorization", `Bearer ${nextAccessToken}`);
   ```
   A requisição da Sessão B é repetida contra o backend C# portando o JWT da Sessão A. Embora o backend valide o JWT, a identidade adotada na requisição passa a ser a do Usuário A, permitindo acesso indevido cruzado entre empresas.

---

## 2. ESTRATÉGIA DE CORREÇÃO PROPOSTA (AWAITING_DIRECTOR_APPROVAL)

**Estratégia:** Isolar o ciclo de renovação por requisição/sessão estrita, eliminando a variável global `activeRefreshPromise` compartilhada no nível de módulo. Cada requisição no App Router do Next.js deve renovar utilizando exclusivamente os cookies do seu próprio `requestHeaders` contextual, sem qualquer reaproveitamento em memória de promessas entre requisições concorrentes.

**Status:** `AWAITING_DIRECTOR_APPROVAL` (Em conformidade com a Regra 1.2, nenhuma alteração em código de autenticação é aplicada sem autorização formal).
