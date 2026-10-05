# FRONTEND BUILD FIX

**Data:** 26/05/2026  
**Objetivo:** Corrigir erros de build do frontend relacionados a `useSearchParams` sem Suspense boundary e remover tela de acesso intermediária, deixando apenas login direto.

---

## Problema

**Problema 1:** O Next.js 15 exige que hooks como `useSearchParams()` sejam envolvidos em um `Suspense` boundary quando usados em componentes que são renderizados estaticamente. O build estava falhando com erro:

```
useSearchParams() should be wrapped in a suspense boundary at page "/cadastros/clientes/bloqueios"
useSearchParams() should be wrapped in a suspense boundary at page "/cadastros/clientes/limites-credito"
```

**Problema 2:** A página de login redirecionava para `/access?mode=login`, que era uma tela intermediária que combinava login e signup. O usuário solicitou remover essa tela intermediária e deixar apenas o login direto, sem o botão "Criar conta".

---

## Solução Aplicada

**Para o problema 1 (useSearchParams):**
Para cada página que usa `useSearchParams()`, foi aplicada a seguinte correção:

1. Adicionado `Suspense` aos imports do React
2. Renomeada a função principal do componente (ex: `CustomerBlocksPage` → `CustomerBlocksPageContent`)
3. Criado um novo `export default function` que envolve o componente original com `<Suspense fallback={<div>Carregando...</div>}>`

**Para o problema 2 (tela de login):**
1. Modificado `app/(auth)/login/page.tsx` para renderizar diretamente o componente `AuthSplitCard` com modo login fixo
2. Adicionada prop `hideSignupLink` ao `AuthSplitCard` para controlar a exibição do botão "Criar conta"
3. `LoginForm` agora esconde o botão "Criar conta" quando `hideSignupLink` é true

---

## Arquivos Alterados

### 1. `app/(app)/cadastros/clientes/bloqueios/page.tsx`

**Alterações:**
- Adicionado `Suspense` aos imports
- Renomeado `CustomerBlocksPage` → `CustomerBlocksPageContent`
- Adicionado novo export default com Suspense wrapper

**Linhas alteradas:**
- Linha 3: Import adicionado `Suspense`
- Linha 147: Função renomeada para `CustomerBlocksPageContent`
- Linhas 662-668: Novo export default com Suspense

---

### 2. `app/(app)/cadastros/clientes/limites-credito/page.tsx`

**Alterações:**
- Adicionado `Suspense` aos imports
- Renomeado `CustomerCreditLimitsPage` → `CustomerCreditLimitsPageContent`
- Adicionado novo export default com Suspense wrapper

**Linhas alteradas:**
- Linha 3: Import adicionado `Suspense`
- Linha 147: Função renomeada para `CustomerCreditLimitsPageContent`
- Linhas 694-700: Novo export default com Suspense

---

### 3. `app/(auth)/login/page.tsx`

**Alterações:**
- Removido redirecionamento para `/access?mode=login`
- Renderizado diretamente o componente `AuthSplitCard` com modo login fixo
- Adicionada prop `hideSignupLink` para remover botão "Criar conta"

**Linhas alteradas:**
- Linhas 1-7: Substituído useEffect por renderização direta de AuthSplitCard

---

### 4. `components/auth/AuthSplitCard.tsx`

**Alterações:**
- Adicionada prop `hideSignupLink?: boolean` ao tipo `AuthSplitCardProps`
- Passada prop `hideSignupLink` para componente `LoginForm`
- `LoginForm` agora esconde botão "Criar conta" quando `hideSignupLink` é true

**Linhas alteradas:**
- Linha 40: Adicionada prop `hideSignupLink?: boolean`
- Linhas 323-329: Adicionada prop `hideSignupLink` ao `LoginForm`
- Linhas 470-481: Condicional para esconder botão "Criar conta"
- Linha 1173: Adicionada prop `hideSignupLink` ao `AuthSplitCard`
- Linhas 1218, 1248: Passada prop `hideSignupLink` para `LoginForm`

---

### 5. `app/(auth)/access/page.tsx`

**Alterações:**
- Arquivo removido completamente (página de acesso intermediária eliminada)

**Motivo:**
- A rota `/access` não é mais necessária, pois o login agora é direto via `/login`

---

### 6. `app/page.tsx`

**Alterações:**
- Modificado para redirecionar diretamente para `/login` usando `useEffect` e `router.replace()`
- Removida tela "Bem-vindo" com link para login

**Linhas alteradas:**
- Linhas 1-14: Substituído componente estático por redirecionamento automático

---

## Resultado

**Build:** ✅ Sucesso  
**Status:** Frontend build concluído sem erros

---

## Notas

- Não foram feitas alterações em Auth/RBAC
- Não foram reativadas permissões
- Sidebar permanece sem filtro de permissão
- Backend não foi alterado
- Apenas correção de conformidade com Next.js 15 para hooks de search params
- Página de login agora renderiza diretamente o formulário sem redirecionamento para `/access`
- Botão "Criar conta" foi removido da tela de login
- Rota `/access` foi completamente removida (arquivo deletado)
