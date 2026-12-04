# 02 — ARQUITETURA GERAL DO HB VISION X

**Nível:** Enterprise SaaS Architecture  
**Padrões Implementados:** Clean Architecture, Domain-Driven Design (DDD), Concorrência Otimista (OCC), Fail-Closed Authorization, Multi-Tenant Database Isolation.

---

## 1. BACKEND (.NET 10 / C#)

A estrutura do backend está estritamente dividida em 4 camadas canônicas:

```
┌─────────────────────────────────────────────────────────────┐
│                      OticaSaas.Api                          │
│  - 132 Controllers REST (AdminSaas, PDV, Estoque, Vendas)  │
│  - Middleware de Tenant, Contexto de Filial e Autenticação │
│  - Filtros [RequirePermission] e Fail-Closed Governance     │
└──────────────────────────────┬──────────────────────────────┘
                               │
┌──────────────────────────────▼──────────────────────────────┐
│                   OticaSaas.Application                     │
│  - Orquestração de Casos de Uso (Commands / Queries)       │
│  - SaasBillingEngineService & AdminTrustReleaseService      │
│  - AsaasBillingGateway (Webhooks, Pix, Boletos)            │
│  - InventoryQueryService & Kardex Ledger                   │
└──────────────────────────────┬──────────────────────────────┘
                               │
┌──────────────────────────────▼──────────────────────────────┐
│                      OticaSaas.Domain                       │
│  - 341 Entidades Puras (Branch, Tenant, SaasContract, etc.) │
│  - CommercialPlanCatalog (Planos Basic R$299,90 e Pro)     │
│  - BrazilianDocumentValidator (CNPJ/CPF com dígito)        │
│  - Concorrência Otimista: IsConcurrencyToken em Faturas    │
└──────────────────────────────┬──────────────────────────────┘
                               │
┌──────────────────────────────▼──────────────────────────────┐
│                  OticaSaas.Infrastructure                   │
│  - AppDbContext com 130 Migrations EF Core                 │
│  - Global Query Filters compulsórios por TenantId          │
│  - PostgreSQL 16 (Índices únicos, tipos monetários exatos) │
└─────────────────────────────────────────────────────────────┘
```

---

## 2. FRONTEND (NEXT.JS 14 APP ROUTER)

- **App Router:** `app/(app)` para o ERP das Óticas e `app/admin-saas/` para o Control Plane do CEO.
- **Camada de Comunicação:** `lib/apiFetch.ts` repassa tokens JWT e injeta `X-Tenant-Id` e `X-Branch-Id` nas requisições.
- **Estado e Cache:** `@tanstack/react-query` v5 garante sincronização em tempo real e revalidação de listagens.
- **Design System:** TailwindCSS + Radix UI sem componentes desnecessários.
