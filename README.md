# Ótica System Frontend

Frontend SaaS de gestão para óticas, construído com **Next.js (App Router)**, **TypeScript**, **Tailwind CSS**, **shadcn-like UI**, **React Hook Form**, **Zod**, **TanStack Query** e **Axios**.

## Estrutura principal

- `app/` – Rotas (App Router) com segmentos autenticados e públicos.
- `components/` – Componentes compartilhados de UI, layout, formulário, tabela, etc.
- `features/` – Módulos por domínio (clientes, produtos, ordens de serviço, financeiro, etc).
- `hooks/` – Hooks reutilizáveis e genéricos.
- `services/` – Integrações com APIs (ex: `apiClient` baseado em Axios).
- `types/` – Tipos globais e contratos compartilhados.
- `utils/` – Funções auxiliares (ex: `cn`).

## Scripts

- `npm run dev` – Ambiente de desenvolvimento.
- `npm run build` – Build de produção.
- `npm run start` – Servir build de produção.
- `npm run lint` – Lint com ESLint/Next.

