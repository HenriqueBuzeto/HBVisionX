# 01 — INVENTÁRIO COMPLETO DO SISTEMA (CENSO EXATO)

**Snapshot Auditado:** `audit/snapshot-commit-2026-10-22` (Commit: `ff6e9e481d802f5566f65c46fad8289ea6fc0772`)  
**Data da Contagem:** 22/10/2026 16:29

---

## 1. MÉTRICAS FÍSICAS REAIS DO REPOSITÓRIO

| Camada / Artefato | Quantidade Real | Descrição Técnica |
|---|:---:|---|
| **Controllers REST (C#)** | **133** | Controllers mapeados em `backend/src/OticaSaas.Api/Controllers` |
| **Entidades de Domínio (C#)** | **346** | Classes de entidade em `backend/src/OticaSaas.Domain/Entities` |
| **Migrations Efetivas EF Core** | **132** | Migrations em C# (desconsiderando Designers e ModelSnapshots) |
| **Páginas Frontend (`page.tsx`)** | **270** | Telas navegáveis no App Router (`app/**/page.tsx`) |
| **Rotas de API BFF (`route.ts`)** | **283** | Handlers de API no Next.js (`app/api/**/route.ts`) |
| **Testes de Backend (.NET xUnit)** | **815** | Testes mapeados no projeto `OticaSaas.Api.Tests` |
| **Testes de Frontend (Vitest)** | **82** | Testes de componentes e integração de UI em `test/` |

---

## 2. ESTRUTURA DOS MÓDULOS DE NEGÓCIO

1. **Plataforma SaaS & Control Plane:**
   - 14 Controllers administrativos (Tenants, Faturamento, Cupons, TrustRelease, Métricas CEO).
   - 28 Entidades SaaS (`SaasContract`, `BranchSubscription`, `PlatformCoupon`, `PaymentWebhookEvent`, etc.).
2. **Núcleo de Varejo Óptico (ERP):**
   - **Cadastros:** 18 Controllers (Clientes, Armações, Lentes, Fornecedores, Laboratórios, Médicos).
   - **PDV & Caixa:** 12 Controllers (Vendas, Caixa, Itens, Formas de Pagamento).
   - **Estoque & Movimentações:** 26 Controllers (Kardex, Saldos, Transferências, Inventário, Alertas, Giro).
   - **Ordens de Serviço:** 8 Controllers (OS Óptica, Montagem, Prescrições, Laboratório Terceirizado).
   - **Financeiro da Loja:** 24 Controllers (Contas a Pagar, Contas a Receber, DRE, Fluxo de Caixa).
   - **CRM & Comunicação:** 10 Controllers (Histórico de Atendimento, Segmentação, Pós-Venda).
