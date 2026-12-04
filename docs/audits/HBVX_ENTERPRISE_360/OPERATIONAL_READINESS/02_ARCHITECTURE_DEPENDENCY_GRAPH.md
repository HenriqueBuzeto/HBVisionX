# 02 — GRAFO DE DEPENDÊNCIA E ARQUITETURA DE INTEGRAÇÃO

**Arquitetura:** Clean Architecture 4 Camadas + Next.js App Router  
**Objetivo:** Mapear a circulação de dados entre a interface e o banco de dados PostgreSQL.

---

## 1. GRAFO DE FLUXO TRANSACIONAL (VERTICAL SLICE)

```
[Navegador do Operador / Balcão da Ótica]
                     │
                     ▼
[Next.js 14 Frontend - App Router (270 Telas)]
  ├── app/(app)/cadastros/clientes/page.tsx
  ├── app/(app)/pdv/page.tsx
  ├── app/comercial/os/page.tsx
  └── app/(app)/estoque/page.tsx
                     │
                     ▼ (HTTP Fetch com X-Tenant-Id e Bearer JWT)
[BFF Next.js API Routes (283 Endpoints)]
  └── app/api/_proxy/backendFetch.ts
                     │
                     ▼ (Reverse Proxy / Injeção de Contexto)
[OticaSaas.Api - ASP.NET Core (.NET 10) (133 Controllers)]
  ├── Authorization Filter [RequirePermission(PermissionKeys.*)]
  └── Tenant/Branch Context Resolution
                     │
                     ▼ (DTOs Tipados e Validação Fluent)
[OticaSaas.Application - Casos de Uso & Serviços de Domínio]
  ├── SalesService & PdvCheckoutWorkflow
  ├── InventoryQueryService & StockMovementEngine
  ├── OpticalServiceOrderWorkflow
  └── SaasBillingEngineService
                     │
                     ▼ (Regras Puras e Máquina de Estados)
[OticaSaas.Domain - 346 Entidades & Serviços Puros]
  ├── BaseTenantEntity (TenantId compulsório)
  ├── BrazilianDocumentValidator (CPF / CNPJ)
  └── Concorrência Otimista (IsConcurrencyToken)
                     │
                     ▼ (Mapeamento ORM & Transações Atômicas)
[OticaSaas.Infrastructure - EF Core 10 & PostgreSQL 16]
  ├── AppDbContext com Global Query Filters
  ├── 132 Migrations Aplicadas
  └── Tabelas com Índices Únicos e Tipos Decimal(18,2)
```

---

## 2. RELAÇÕES ENTRE MÓDULOS DE NEGÓCIO

```mermaid
graph TD
    Cadastros[Clientes & Prescrições] -->|Seleciona Cliente| Orcamentos[Orçamentos de Venda]
    Orcamentos -->|Converte em| PDV[PDV & Vendas]
    PDV -->|Baixa Saldo| Estoque[Estoque & Kardex]
    PDV -->|Gera Lançamento| Caixa[Caixa Balcão]
    PDV -->|Gera Recebíveis| Financeiro[Contas a Pagar/Receber]
    PDV -->|Cria| OS[Ordens de Serviço Ópticas]
    OS -->|Encaminha para| Laboratorio[Laboratório de Montagem]
    PDV -->|Alimenta| CRM[CRM & Pós-Venda]
    Estoque -->|Consolida| Relatorios[Relatórios & DRE]
    Financeiro -->|Consolida| Relatorios
```
