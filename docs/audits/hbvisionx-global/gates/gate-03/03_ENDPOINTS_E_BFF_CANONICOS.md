# GATE GLOBAL 03 — ENDPOINTS E BFF CANÔNICOS DO HBVISIONX

**Data:** 11/11/2026  
**Sistema:** HBVisionX Enterprise Cloud Edition  

---

## 1. Padrão Arquitetural de BFF (Backend for Frontend)

O HBVisionX adota uma arquitetura em camadas em que as rotas do Next.js App Router (`app/api/*`) atuam como BFF seguro, utilizando o utilitário centralizado `fetchBackendJson` (`app/api/_proxy/backendFetch.ts`) para se comunicar com a API Core em .NET 10:

```
[ Frontend Client (React) ]
          │
          ▼ (HTTPS + Cookie de Sessão / JWT)
[ Next.js BFF Route (/app/api/*) ]
          │  - Validação de entrada / Query sanitization
          │  - Injeção de Headers Corporativos (X-Tenant-Id, X-Branch-Id, Authorization)
          │  - fetchBackendJson com timeout resiliente e renovação de token
          ▼
[ Backend Core .NET 10 Controllers ]
          │  - RequirePermissionAttribute (Fail-closed)
          │  - TenantUserResolver (Extração da identidade e escopo)
          │  - PolicyEngine & DataScopes (Isolamento por filial)
          ▼
[ Application Layer & EF Core / PostgreSQL ]
```

---

## 2. Catálogo dos Principais Endpoints Canônicos Mapeados

### 2.1. Módulo Financeiro
- `GET /api/v1/branches/{branchId}/financial/dre/accrual-statement`:
  - DRE Gerencial por competência com opção de consolidação multi-filial (`includeAllBranches=true`) mediante permissão `financeiro.dre.visualizar_todas_filiais`.
- `GET /api/v1/branches/{branchId}/financial/cash-flow/consolidated`:
  - Visão agregada do fluxo de caixa previsto x realizado.
- `GET /api/v1/branches/{branchId}/financial/cash-flow/movements`:
  - Extrato detalhado de movimentações com paginação e busca por termo.
- `GET /api/financial/receivables` e `POST /api/financial/receivables/pay-batch`:
  - Central de contas a receber e liquidação em lote de parcelas de clientes.
- `GET /api/financial/payables` e `POST /api/financial/payables/{id}/pay`:
  - Contas a pagar, conciliação de fornecedores e controle de vencimentos.

### 2.2. Módulo de Compras & Suprimentos
- `POST /api/supplier-invoices/import?branchId={branchId}`:
  - Recepção de arquivo XML de NF-e e disparo de job assíncrono em background.
- `GET /api/supplier-invoices/jobs/{id}`:
  - Polling reativo do status de processamento da nota fiscal.
- `POST /api/supplier-invoices/{id}/items/{itemId}/map`:
  - De-para entre o produto do fornecedor e o catálogo interno de armações e lentes.

### 2.3. Módulo de Relatórios & Business Intelligence
- `GET /api/reports/sales`:
  - Vendas consolidadas, ticket médio, análise por fabricante, linha e margem de contribuição. Suporta `tab=executiva`, `tab=filiais`, `tab=metas`, `tab=rentabilidade`.
- `GET /api/reports/financial`:
  - Indicadores econômicos, aging list de recebíveis e despesas por centro de custo.

### 2.4. Módulo de Administração & Segurança (RBAC)
- `GET /api/admin/users` e `PATCH /api/admin/users/{id}`:
  - Gestão de operadores, credenciais, bloqueio administrativo e filiais vinculadas.
- `GET /api/admin/groups` e `PUT /api/admin/groups/{id}`:
  - Papéis de acesso corporativos e matriz de `PermissionKeys` ativas.

