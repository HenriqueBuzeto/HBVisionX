# REDIRECT_DIAGNOSTICO.md

## FASE 1 — Diagnóstico de Redirects

### Buscas realizadas:
- redirect( - 0 resultados em .ts
- permanentRedirect( - 0 resultados em .ts
- router.push( - 40+ resultados em .tsx
- router.replace( - 20+ resultados em .tsx
- window.location - 30+ resultados em .tsx
- /access - 8 resultados em .tsx
- mode=login - 5 resultados em .tsx
- notFound( - 0 resultados em .ts

---

## REDIRECIONAMENTOS SUSPEITOS (CAUSA RAIZ PROVÁVEL)

### 1. app/(auth)/login/page.tsx (SERVER)
- **Linha:** 4
- **Código:** `redirect("/access?mode=login")`
- **Tipo:** Server component redirect do Next.js
- **Condição:** Sempre executa ao acessar /login
- **Dependência:** Nenhuma
- **Classificação:** **REDIRECIONAMENTO INCORRETO** - Usa `redirect()` do Next.js que dispara RedirectErrorBoundary

### 2. app/(auth)/signup/page.tsx (SERVER)
- **Linha:** 4
- **Código:** `redirect("/access?mode=signup")`
- **Tipo:** Server component redirect do Next.js
- **Condição:** Sempre executa ao acessar /signup
- **Dependência:** Nenhuma
- **Classificação:** **REDIRECIONAMENTO INCORRETO** - Usa `redirect()` do Next.js que dispara RedirectErrorBoundary

---

## REDIRECIONAMENTOS LEGÍTIMOS (NÃO CAUSAM ERRO)

### 3. components/auth/AuthSplitCard.tsx (CLIENT)
- **Linha:** 375
- **Código:** `router.push("/dashboard")`
- **Tipo:** Client navigation
- **Condição:** Após login bem-sucedido
- **Dependência:** Auth
- **Classificação:** **LEGÍTIMO** - Redirecionamento após login

### 4. components/layout/Topbar.tsx (CLIENT)
- **Linha:** 82
- **Código:** `router.replace("/login")`
- **Tipo:** Client navigation
- **Condição:** Após logout
- **Dependência:** Auth
- **Classificação:** **LEGÍTIMO** - Redirecionamento após logout

### 5. app/(auth)/access/page.tsx (CLIENT)
- **Linha:** 27
- **Código:** `router.replace(`/access?mode=${next}`)`
- **Tipo:** Client navigation
- **Condição:** Mudança entre login/signup
- **Dependência:** Nenhuma
- **Classificação:** **LEGÍTIMO** - Navegação dentro da mesma página

---

## REDIRECIONAMENTOS COMENTADOS (REMOVIDOS TEMPORARIAMENTE)

### 6. components/providers/AuthProvider.tsx (CLIENT)
- **Linha:** 54-56 (COMENTADO)
- **Código:** `router.replace("/access?mode=login")`
- **Tipo:** Client navigation
- **Condição:** 401 em /api/auth/me
- **Dependência:** Auth
- **Classificação:** **SUSPEITO** - Comentado para evitar erro

### 7. components/providers/AppShellProviders.tsx (CLIENT)
- **Linha:** 47 (COMENTADO)
- **Código:** `router.replace("/dashboard")`
- **Tipo:** Client navigation
- **Condição:** Usuário sem permissão admin acessando rota admin
- **Dependência:** Auth, Permissões
- **Classificação:** **SUSPEITO** - Comentado para evitar erro

### 8. components/billing/BillingSuspensionGuard.tsx (CLIENT)
- **Linhas:** 50, 57, 80, 92 (COMENTADOS)
- **Código:** `router.replace(BILLING_PATH)`
- **Tipo:** Client navigation
- **Condição:** Assinatura suspensa
- **Dependência:** Billing
- **Classificação:** **SUSPEITO** - Comentado para evitar erro

### 9. components/onboarding/CompanyOnboardingGuard.tsx (CLIENT)
- **Linha:** 41 (COMENTADO)
- **Código:** `router.replace(ONBOARDING_PATH)`
- **Tipo:** Client navigation
- **Condição:** Onboarding pendente
- **Dependência:** Onboarding
- **Classificação:** **SUSPEITO** - Comentado para evitar erro

### 10. middleware.ts (SERVER)
- **Linha:** 18 (COMENTADO)
- **Código:** `NextResponse.redirect(url)`
- **Tipo:** Server middleware redirect
- **Condição:** Usuário sem accessToken/refreshToken acessando rota privada
- **Dependência:** Auth
- **Classificação:** **SUSPEITO** - Comentado para evitar erro

---

## CONCLUSÃO FASE 1

**Causa raiz provável do erro de RedirectErrorBoundary:**
Os arquivos `app/(auth)/login/page.tsx` e `app/(auth)/signup/page.tsx` usam `redirect()` do Next.js em server components, que dispara o RedirectErrorBoundary quando há algum erro na aplicação.

**Próximo passo (FASE 2):**
Substituir `redirect()` por navegação client-side ou usar `<Link>` para evitar o RedirectErrorBoundary.
