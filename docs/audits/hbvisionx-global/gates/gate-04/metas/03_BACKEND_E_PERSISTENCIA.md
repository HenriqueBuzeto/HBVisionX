# HBVisionX — Gate Global 04-C: Backend, Arquitetura e Persistência
## Módulo: Comercial / Metas de Vendedores

---

### 1. Arquitetura de Software (.NET 10 / CQRS com MediatR)

A arquitetura do módulo de Metas de Vendas preserva a separação de responsabilidades corporativa:

```
[ HTTP Request ]
       │
       ▼
[ SalesGoalsApi Controller ] ──( [RequirePermission] & BranchScopeResolver )
       │
       ├── Commands:
       │        ├── CreateSalesGoalCommand ──> [ CreateSalesGoalCommandHandler ]
       │        └── UpdateSalesGoalProgressCommand ──> [ UpdateSalesGoalProgressCommandHandler ]
       │
       └── Queries:
                ├── GetSalesGoalsListQuery ──> [ SalesGoalQueriesHandler ]
                └── GetSalesGoalByIdQuery  ──> [ SalesGoalQueriesHandler ]
                         │
                         ▼
                [ AppDbContext (PostgreSQL / EF Core) ]
```

---

### 2. Endpoints REST da API (`SalesGoalsApi.cs`)

O controlador reside em `backend/src/OticaSaas.Api/Controllers/SalesGoalsApi.cs` sob a rota `[Route("api/sales-goals")]`:

| Método | Endpoint | Permissão Canônica | Descrição Técnica |
| :--- | :--- | :--- | :--- |
| **`GET`** | `/api/sales-goals` | `sales.goals.view` | Consulta a lista de metas com paginação, filtros de competência (`YYYY-MM`), filial e vendedor. Calcula os 4 KPIs agregados consolidados de forma despaginada. |
| **`GET`** | `/api/sales-goals/{id}` | `sales.goals.view` | Retorna o detalhamento individual de uma meta com sua linha de tempo completa de eventos de auditoria (`events`). |
| **`POST`** | `/api/sales-goals` | `sales.goals.manage` | Cria uma nova meta de vendas para a competência e escopo especificados, impedindo duplicidade para o mesmo período e filial/vendedor. |
| **`POST`** | `/api/sales-goals/progress`| `sales.goals.manage` | Ajuste de progresso transacional e idempotente (disparado internamente por vendas e devoluções). |

---

### 3. Modelo de Persistência (PostgreSQL via EF Core)

O módulo utiliza as tabelas relacionais já integradas ao `AppDbContext`:

#### 3.1. Tabela `sales_goals` (Entidade `SalesGoal`)
- `id` (UUID, Primary Key)
- `tenant_id` (UUID, Chave Multitenant Obrigatória)
- `branch_id` (UUID, Filial da Meta — Nulo para meta da rede)
- `seller_id` (UUID, Vendedor da Meta — Nulo para meta da filial)
- `competency_period` (VARCHAR(7), Formato `YYYY-MM`)
- `target_amount` (NUMERIC(18,2), Valor Alvo em Reais)
- `realized_amount` (NUMERIC(18,2), Valor Realizado Faturado)
- `status` (VARCHAR(32): `ACTIVE`, `CLOSED`, `CANCELED`)
- `valid_from`, `valid_until` (TIMESTAMP WITH TIME ZONE)
- `version` (BIGINT, Controle de Concorrência Otimista)
- `created_at`, `updated_at`, `created_by`, `updated_by`

#### 3.2. Tabela `sales_goal_event_logs` (Entidade `SalesGoalEventLog`)
- `id` (UUID, Primary Key)
- `sales_goal_id` (UUID, FK para `sales_goals`)
- `tenant_id` (UUID)
- `event_type` (VARCHAR(64): `CREATED`, `REALIZED_INCREASED`, `REALIZED_DECREASED`)
- `previous_realized` (NUMERIC(18,2), Saldo antes do evento)
- `new_realized` (NUMERIC(18,2), Saldo após o evento)
- `reason` (TEXT, Justificativa contendo a tag `[IDEM:{chave}]`)
- `source_sale_id` (UUID, FK da venda originária)
- `source_return_id` (UUID, FK da devolução originária)
- `created_at` (TIMESTAMP WITH TIME ZONE)

