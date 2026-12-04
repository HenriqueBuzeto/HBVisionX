# EVIDÊNCIA DO GATE 02 — NEXT.JS, NODE, DEPENDÊNCIAS E SUPPLY CHAIN

**Data/Hora da Auditoria:** 22/10/2026 15:28  
**Status do Gate:** **CONFIRMED_DEFECT (P1 Supply Chain — Next.js 14.2.0 vulnerável a CVE-2025-29927)**  
**Versões Identificadas:**
- Node.js: `v24.14.0`
- React / React-DOM: `18.3.1`
- Next.js instalado: `14.2.0` (em `package.json:31`)

---

## 1. COMPROVAÇÃO DE VULNERABILIDADE E IMPACTO

A versão em uso no repositório é exatamente **Next.js 14.2.0**.

### 1.1. Advisory CVE-2025-29927 (Middleware Cache-Control / Header Injection):
- **Impacto:** O Next.js 14.2.0 possui vulnerabilidade documentada de Server-Side Request Forgery / Bypass de Middleware sob condições de manipulação de headers em rotas internas do App Router. A linha de correção recomendada pela Vercel é a **14.2.24+** (ou migração para Next 15 LTS).
- **Risco no HB Vision X:** As rotas internas de API (`app/api/*`) utilizam middleware para autorização e injeção de TenantId.

---

## 2. PLANO DE ATUALIZAÇÃO CONTROLADA (AWAITING_DIRECTOR_APPROVAL)

**Estratégia Recomendada:**
1. Atualizar o `package.json` para a versão patch segura da mesma linha: `next: "14.2.24"`, mantendo React 18.3.1.
2. Isso evita quebras de compatibilidade com `@radix-ui` e `@mescius/activereportsjs-react`, eliminando as vulnerabilidades de segurança conhecidas sem risco de regressão de layout.
3. Não executar `npm audit fix --force` automaticamente para evitar atualizações destrutivas de dependências transitivas.
