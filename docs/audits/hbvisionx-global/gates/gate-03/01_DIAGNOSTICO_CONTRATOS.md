# GATE GLOBAL 03 — DIAGNÓSTICO TÉCNICO DE CONTRATOS DE API, BFF E PERSISTÊNCIA

**Data de Emissão:** 11/11/2026  
**Sistema:** HBVisionX Enterprise Cloud Edition  
**Escopo:** Auditoria de rastreabilidade de ponta a ponta dos 196 itens de navegação ativos (excluindo E-commerce) entre Frontend Next.js, Rotas BFF / API Clients, Controllers .NET 10, Application Handlers e Persistência no PostgreSQL.

---

## 1. Visão Geral da Rastreabilidade e o Fenômeno dos "67 Endpoints"

Na auditoria diagnóstica preliminar, foram apontadas **67 entradas com endpoints genéricos ou auxiliares** (como `/api/branches` ou `/api/cadastros/clientes`). Uma análise arquitetural superficial poderia supor que haveria 67 rotas quebradas ou inexistentes no backend.

### Diagnóstico Aprofundado da FASE 1:
Ao inspecionar o código-fonte real e as árvores de dependência transitiva dos componentes e hooks, constatou-se que:
1. **O fenômeno era documental, não defeito de código:** Diversas telas de alto valor (como Contas a Receber, Contas a Pagar, Importação XML e Painéis de Relatórios) realizam múltiplas chamadas na inicialização:
   - Uma chamada preliminar para carregar a lista de filiais ativas do lojista (`/api/settings/branches` ou `/api/branches`);
   - Em seguida, as chamadas principais de negócio para os endpoints transacionais específicos (`/api/financial/receivables`, `/api/financial/payables`, `/api/supplier-invoices`, `/api/reports/sales`, etc.).
   - A auditoria diagnóstica anterior registrou apenas a primeira chamada da lista como endpoint do módulo, criando a falsa impressão de que a página se resumia a carregar filiais.
2. **Reaproveitamento de Telas Mestras Consolidadas:** O módulo de Relatórios possui 34 itens no inventário, mas é operado por 7 páginas mestras analíticas (`/relatorios/bi`, `/relatorios/comercial`, `/relatorios/clientes`, `/relatorios/estoque`, `/relatorios/laboratorio`, `/relatorios/financeiro`, `/relatorios/governanca`). Os endpoints de BI agregam dados multidimensionais por parâmetros (`?tab=...`), sendo legítimo que múltiplos itens de menu convirjam para o mesmo endpoint analítico.
3. **Módulos com Hooks Abstratos (RBAC / Master Data):** Telas como Cadastros de Usuários e Perfis de Acesso não realizam `fetch()` inline em seus arquivos `page.tsx`; elas utilizam hooks dedicados (`useUsers()`, `useGroups()`, `usePermissions()`) em `features/admin/rbac/hooks.ts`, que por sua vez invocam a camada de serviço `features/admin/rbac/api.ts` apontando para os controladores oficiais do .NET (`AdminUsersController.cs`, `AdminGroupsController.cs`, `AdminPermissionsController.cs`).

---

## 2. Rastreabilidade Detalhada dos Principais Módulos de Gestão

### 2.1. Financeiro: Contas a Receber (`/financeiro/contas-receber`)
- **Página Next.js:** `app/(app)/financeiro/contas-receber/page.tsx`
- **Rotas BFF:**
  - Auxiliares: `/api/settings/branches`, `/api/cadastros/clientes`, `/api/financial/cash-sessions`
  - Principais: `/api/financial/receivables`, `/api/financial/receivables/pay-batch`, `/api/financial/receivables/[id]/pay`
- **Backend .NET:** `FinancialController.cs` (rotas `/financial/receivables/*`)
- **Autenticação & Escopo:** JWT com TenantId extraído via `TenantUserResolver`, validação de `branchId` ativo.
- **Persistência:** Entidades `Receivable` e `ReceivablePayment` via `AppDbContext` no PostgreSQL.
- **Status:** **Classe A — CORRETO E COMPROVADO DE PONTA A PONTA**.

### 2.2. Financeiro: Contas a Pagar (`/financeiro/contas-pagar`)
- **Página Next.js:** `app/(app)/financeiro/contas-pagar/page.tsx`
- **Rotas BFF:**
  - Auxiliares: `/api/settings/branches`, `/api/financial/suppliers`
  - Principais: `/api/financial/payables`, `/api/financial/payables/[id]/pay`, `/api/financial/payables/[id]`
- **Backend .NET:** `FinancialController.cs` (rotas `/financial/payables/*`)
- **Persistência:** Entidade `FinancialPayable` via `FinancialPayableConfiguration.cs` no EF Core.
- **Status:** **Classe A — CORRETO E COMPROVADO DE PONTA A PONTA**.

### 2.3. Financeiro: Fluxo de Caixa (`/financeiro/fluxo-caixa`)
- **Página Next.js:** `app/(app)/financeiro/fluxo-caixa/page.tsx`
- **Rotas BFF:**
  - `/api/v1/branches/[branchId]/financial/cash-flow/consolidated`
  - `/api/v1/branches/[branchId]/financial/cash-flow/movements`
- **Backend .NET:** `FinanceCashSessionsController.cs` e `FinancialReportsHubController.cs`
- **Status:** **Classe A — CORRETO E COMPROVADO DE PONTA A PONTA**.

### 2.4. Compras: Importação de XML (`/compras/importacao-xml`)
- **Página Next.js:** `app/(app)/compras/importacao-xml/page.tsx`
- **Rotas BFF:**
  - `/api/supplier-invoices`, `/api/supplier-invoices/import`, `/api/supplier-invoices/jobs/[id]`, `/api/supplier-invoices/candidates/[id]/approve`
- **Backend .NET:** `SupplierInvoicesController.cs`
- **Persistência:** Entidades de NFe importada, itens de fatura, conciliação de fornecedor e jobs assíncronos.
- **Status:** **Classe A — CORRETO E COMPROVADO DE PONTA A PONTA**.

### 2.5. Relatórios e Business Intelligence
- **Páginas:** `/relatorios/bi`, `/relatorios/comercial`, `/relatorios/laboratorio`, etc.
- **Rotas BFF:** `/api/reports/sales`, `/api/reports/financial`, `/api/branches`
- **Backend .NET:** `ReportsController.cs` e `CommercialReportsController.cs`
- **Status:** **Classe A — CORRETO E COMPROVADO DE PONTA A PONTA**.

---

## 3. Identificação de Inconsistências Reais Encontradas

1. **Dependência Residual de Cargo de Diretor em `dre/page.tsx`:**
   - *Problema:* No arquivo `app/(app)/financeiro/dre/page.tsx`, o hook `useSecurity()` ainda desestruturava `isTenantDirector`, embora a regra de consolidação de filiais tenha sido migrada para a `PermissionKey` `financeiro.dre.visualizar_todas_filiais`.
   - *Correção Realizada no Gate 03:* Removida a desestruturação de `isTenantDirector` do frontend, mantendo estritamente a asserção da permissão canônica via `can()`.
2. **Divergência de Documentos Recebidos vs Emitidos no Fiscal:**
   - *Problema:* A rota `fiscal-xml-recebidos` apontava para `/fiscal/documentos?tipo=recebidos`, mas o backend `FiscalDocumentsController.cs` gerencia exclusivamente documentos emitidos pela ótica (modelos 55 e 65).
   - *Correção Realizada no Gate 03:* Item reclassificado para `comingSoon: true`, informando com transparência que a manifestação do destinatário/DF-e SEFAZ está em roadmap.
3. **Mocks Operacionais Isolados no Comercial (5 telas):**
   - *Problema:* As telas de Trocas/Devoluções, Comissões, Metas, Convênios e Vale-Presente operam com estado em memória local.
   - *Diretriz:* Classificadas como **Classe E (Desconectado/Mock)** na matriz de contratos e mantidas intactas para integração definitiva no **Gate Global 04**.

