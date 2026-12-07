# HBVisionX — Enterprise Release Gates (01 a 12)

> **Controle atual de homologação operacional:** **0 / 12 Gates concluídos**
> **Regra:** Um Gate só é marcado como concluído quando todos os critérios aplicáveis (DB, Backend, Frontend, RBAC/DataScope, Multi-tenant, Multi-branch, Integrações, Transações, Auditoria, Testes e Jornada Real) forem comprovados com evidência.

---

## Grafo de Dependências Entre os Gates

```mermaid
flowchart TD
    G00["Gate 00: Auditoria Matriz (Concluido)"] --> G01["Gate 01: Fundacao, Auth, RBAC e Schema DB"]
    G00 --> G11["Gate 11: Infraestrutura Cloud (Trilha Paralela)"]
    G01 --> G02["Gate 02: Cadastros e Master Data"]
    G02 --> G03["Gate 03: Compras e Estoque"]
    G02 --> G04["Gate 04: Comercial e PDV"]
    G03 --> G04
    G04 --> G05["Gate 05: Optica, OS e Laboratorios"]
    G03 --> G06["Gate 06: Financeiro Completo"]
    G04 --> G06
    G04 --> G07["Gate 07: Fiscal e Tributario"]
    G05 --> G07
    G04 --> G08["Gate 08: Gestao Comercial, CRM e IA"]
    G06 --> G08
    G06 --> G09["Gate 09: Relatorios e BI"]
    G08 --> G09
    G01 --> G10["Gate 10: Administracao SaaS e Migracao"]
    G06 --> G10
    G07 --> G12["Gate 12: Homologacao Operacional Definitiva"]
    G09 --> G12
    G10 --> G12
    G11 --> G12
```

---

## Detalhamento dos 12 Gates

| Gate | Nome | Depende de | Itens P0 | Itens P1/P2 | Jornadas Comprovadas | Critério de Saída (Done) | Status |
| :---: | :--- | :--- | :---: | :---: | :--- | :--- | :---: |
| **01** | **Fundação, autenticação e permissões** | Gate 00 | `0` P0 abertos no núcleo (`AUD-044`/`AUD-043` resolvidos; `AUD-005`/`006`/`007`/`008` reclassificados P1 para fechamento 1D) | `AUD-005`, `AUD-006`, `AUD-007`, `AUD-008`, `AUD-009`, `AUD-038` | `J01` | 1A (DB/EF), 1B (RBAC/Isolation) e 1C (BFF/Auth/Mocks) concluídos; pendente 1D (regressão consolidada TRX único, FKs filhas, diff A/B, Playwright real) | `[ ] (1A/1B/1C OK)` |
| **02** | **Cadastros e Master Data** | Gate 01 | — | `AUD-010`, `AUD-011`, `AUD-012`, `AUD-013`, `AUD-014` | `J02` | Zero `getMockClienteRecordById` e telas `[entity]` mock; LGPD/limites/anexos persistidos em DB real; rotas duplicadas consolidadas | `[ ]` |
| **03** | **Compras e estoque** | Gate 02 | `AUD-016`, `AUD-017` | `AUD-018`, `AUD-019`, `AUD-020` | `J03`, `J08` | RBAC em Compras/Recebimento/Conciliação; mocks removidos; entrada NF-e gera Kardex + CP atômico; Condicional real no PostgreSQL; transferência multi-filial validada | `[ ]` |
| **04** | **Comercial e PDV** | Gate 02, 03 | `AUD-015`, `AUD-021`, `AUD-023`, `AUD-024`, `AUD-041` | `AUD-022` | `J04`, `J07` (comercial) | Zero 404 na Sidebar (`/pdv/*` e `/ecommerce/*`); RBAC em Orçamentos; Precificação real no DB/BFF; Devoluções com estorno financeiro+fiscal+auditoria; auditoria em Vendas | `[ ]` |
| **05** | **Óptica e ordens de serviço** | Gate 04 | `AUD-025` | `AUD-026` | `J06`, `J07` (remake) | 5 BFFs `optical-service-orders` em `fetchBackendJson`; 26 endpoints com RBAC; fluxo único OS/Lab homologado (receita → lab → conferência → entrega/remake) | `[ ]` |
| **06** | **Financeiro completo** | Gate 03, 04 | `AUD-027`, `AUD-029`, `AUD-030`, `AUD-031` | `AUD-028` | `J05`, `J09` | RBAC nos 38 endpoints `FinancialController` e 10 de `CollectionController`; 13 BFFs Cobrança/Crédito sem mock; tabelas Budget/Forecast/Cobrança/Crédito operando; conciliação sem mock | `[ ]` |
| **07** | **Fiscal e tributário** | Gate 04, 05 | — | `AUD-032` | `J10` | Telas `/fiscal` completas; certificado A1 + séries + emissão NFC-e/NF-e + contingência via worker + cancelamento integrado à devolução homologados em ambiente SEFAZ homologação | `[ ]` |
| **08** | **Gestão comercial e CRM** | Gate 04, 06 | — | `AUD-033`, `AUD-034`, `AUD-035`, `AUD-040` | `J11` (comissões) | Disparos CRM reais sem mock; CLV/Fidelidade em DB/BFF real com RBAC; comissões auditadas com estorno; AI Service homologado | `[ ]` |
| **09** | **Relatórios e Business Intelligence** | Gate 06, 08 | — | `AUD-001`, `AUD-002`, `AUD-003`, `AUD-004`, `AUD-036` | `J11` (DRE/BI) | Agenda e Alertas reais sem mock; Dashboard Executivo (11 telas) e 7 Relatórios validados com dados reais multi-filial | `[ ]` |
| **10** | **Administração SaaS** | Gate 01, 06 | `AUD-037` | `AUD-039`, `AUD-042` | `J12` | `/api/finance/subscription` sem 404; RBAC em `BillingController` e `AdminDataMigrationsController`; 5 tabelas de migração no DB; `/admin-saas/transfer` sem mock; Portal Cliente padronizado | `[ ]` |
| **11** | **Infraestrutura Cloud (Paralelo)** | Gate 00 | — | `AUD-045` | Infra/CI/CD | `DemoData__AdminKey` removido do Git; GitHub Actions + Vercel + Backend + AI Service + Neon (homologação isolada) + Sentry + backup/restore automatizados | `[ ]` |
| **12** | **Homologação operacional definitiva** | Gates 01–11 | — | `AUD-046` | `J01`–`J12` | Todas as 12 jornadas reais evidenciadas, testes automatizados verdes, validação de segurança/performance/DR e aceite do proprietário | `[ ]` |

---

## Ordem Recomendada para Liberar Operação Comercial no Menor Tempo

1. **Imediato (Semana 1 — Trilha Crítica + Cloud Paralela):**
   - **Gate 01 (Lote 1A — Primeira Demanda Concreta):** Reconciliar o drift do PostgreSQL/EF Core (`AUD-044`, `AUD-005`) + corrigir os 6 BFFs `/api/admin/*` e remover fallbacks `_access/storage` (`AUD-006`) + remover credencial exposta em `launchSettings.json` (`AUD-045`).
   - **Gate 01 (Lote 1B):** Aplicar `[RequirePermission]` nos 61 controllers desprotegidos prioritários (`Financial`, `OpticalServiceOrders`, `PurchaseOrders`, `SupplierInvoices`, `Quotes`, `Collection`, `Billing`, `AdminDataMigrations`) e remover os 5 role hardcodes (`AUD-007`, `AUD-043`).
   - **Em paralelo (Gate 11):** Disponibilizar ambiente Cloud de Homologação (Vercel + Backend + Neon Homologação) para validação contínua.
2. **Núcleo Comercial-Óptico (Semanas 2–3):**
   - **Gate 02** (limpar mocks de clientes/cadastros) → **Gate 03** (Compras/Estoque/Condicional) → **Gate 04** (PDV sem 404, ocultar E-commerce 404, Devoluções integradas, Precificação real) → **Gate 05** (OS Ópticas BFFs corrigidos + fluxo único Lab).
3. **Fechamento Financeiro e Fiscal (Semanas 4–5):**
   - **Gate 06** (Financeiro, Cobrança, Crédito, Budget/Forecast sem mocks) → **Gate 07** (Fiscal NFC-e/NF-e em homologação SEFAZ).
4. **Gestão, SaaS e Go-Live (Semana 6):**
   - **Gate 08** (CRM/Comissões/IA) → **Gate 09** (BI/Agenda/Alertas reais) → **Gate 10** (Admin SaaS/Migração) → **Gate 12** (Homologação Operacional Definitiva).
