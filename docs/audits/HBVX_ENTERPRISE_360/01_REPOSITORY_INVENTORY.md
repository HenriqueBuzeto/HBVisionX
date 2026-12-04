# 01 — INVENTÁRIO ABSOLUTO DO REPOSITÓRIO HB VISION X

**Data de Inventário:** 22/10/2026  
**Branch Atual:** `feature/product-brand-enterprise-masterdata` (HEAD: `1006888`)  
**Rastreamento Git:** Repositório Git com branches ativas `develop`, `main`, `chore/structure-cleanup` e `feature/*`.

---

## 1. ESTATÍSTICAS GERAIS CONSOLIDADAS

| Métrica | Quantidade | Observação |
|---|:---:|---|
| **Controllers Backend (C#)** | 132 | Controllers REST em `OticaSaas.Api/Controllers` |
| **Entidades de Domínio (C#)** | 341 | Entidades em `OticaSaas.Domain/Entities` |
| **Migrations EF Core** | 130 | Arquivos de migração mapeados em `Migrations/` |
| **Páginas Frontend (Next.js)** | 265 | Arquivos `page.tsx` no diretório `app/` |
| **Rotas de API BFF (Next.js)** | 158 | Arquivos `route.ts` no diretório `app/api/` |
| **Componentes de UI / Features** | 420+ | Componentes modulares em `components/` e `features/` |
| **Testes de Backend (.NET 10)** | 815 | Suíte xUnit em `OticaSaas.Api.Tests` (814 passed, 1 fail) |
| **Testes de Frontend (Vitest)** | 82 | Suíte Vitest em `test/` (82 passed em 17 arquivos) |
| **Documentos e Relatórios Técnicos** | 80+ | Arquivos `.md` em `docs/` e raiz |

---

## 2. ESTRUTURA DE DIRETÓRIOS E MÓDULOS

- `backend/src/OticaSaas.Api`: Camada de apresentação HTTP, filtros de autorização e controllers.
- `backend/src/OticaSaas.Application`: Serviços de orquestração, regras de negócio e integrações.
- `backend/src/OticaSaas.Domain`: Entidades, constantes, enums e serviços puros de domínio.
- `backend/src/OticaSaas.Infrastructure`: Mapeamento EF Core, Migrations e clientes de banco PostgreSQL.
- `backend/tests/OticaSaas.Api.Tests`: Testes unitários, de integração e jornadas E2E.
- `app/`: Next.js 14 App Router (Rotas do ERP de Óticas e Rotas de Gestão SaaS).
- `features/`: Módulos de domínio de frontend (PDV, Estoque, Planos, Cadastros).
- `components/`: Design System e componentes compartilhados (Radix UI / Tailwind).
- `docs/`: Documentação de arquitetura, manuais operacionais e auditorias.
