# HBVisionX — Gate Global 04-A: Backend, Arquitetura e Persistência
## Módulo: Comercial / Trocas e Devoluções

---

### 1. Arquitetura de Software (.NET 8 Clean Architecture & MediatR)

O módulo de Trocas e Devoluções adota os padrões enterprise do HBVisionX, segregando operações de leitura e escrita através do padrão CQRS facilitado por MediatR:

```
[ HTTP Request ] 
       │
       ▼
[ ReturnsController ]  ──( [RequirePermission] & TenantUserResolver )
       │
       ├── Command: CreateReturnCommand / ProcessReturnCommand / CancelReturnCommand
       │        └── [ CommandHandlers ] ──> [ IOticaSaasDbContext ] (Write / Transactions)
       │                                ──> [ IStockMovementService ]
       │                                ──> [ ICommissionReversalService ]
       │
       └── Query: GetReturnsListQuery / GetReturnByIdQuery / LookupSaleForReturnQuery
                └── [ ReturnQueriesHandler ] ──> [ IOticaSaasDbContext ] (Read-only projections)
```

---

### 2. Rotas e Endpoints REST (`ReturnsController`)

O controlador está localizado em `backend/src/OticaSaas.Api/Controllers/ReturnsController.cs` sob a rota base `[Route("api/returns")]`:

| Método | Endpoint | Permissão Canônica | Descrição e Parâmetros |
| :--- | :--- | :--- | :--- |
| **`GET`** | `/api/returns` | `returns.view` | Lista devoluções do tenant com paginação (`page`, `pageSize`), filtro de status (`status`) e busca por texto (`search`). Respeita filtro por `X-Branch-Id` quando informado. |
| **`GET`** | `/api/returns/{id}` | `returns.view` | Retorna o detalhe completo da devolução com itens, destinação de estoque e trilha cronológica de eventos (`eventLogs`). |
| **`GET`** | `/api/returns/sales/lookup` | `returns.view` | Busca vendas existentes por número ou nome do cliente (`query`), calculando o saldo remanescente disponível de devolução por item. |
| **`POST`** | `/api/returns` | `returns.create` | Criação transacional de devolução (`CreateReturnCommand`), recebendo `Idempotency-Key` no cabeçalho. |
| **`POST`** | `/api/returns/{id}/process` | `returns.process` | Efetivação da devolução (`ProcessReturnCommand`) com movimentação física de estoque e ajuste de comissões/metas. |
| **`POST`** | `/api/returns/{id}/cancel` | `returns.cancel` | Cancelamento da solicitação (`CancelReturnCommand`) com justificativa formal registrada em auditoria. |

---

### 3. Modelo de Dados e Persistência (PostgreSQL via EF Core)

As tabelas e entidades operam no schema padrão de produção, mapeadas no `OticaSaasDbContext`:

#### 3.1. Tabela `returns` (Entidade `Return`)
- `id` (UUID, Primary Key)
- `tenant_id` (UUID, Chave de Particionamento Lógico Multitenant)
- `branch_id` (UUID, Filial de Origem)
- `return_number` (VARCHAR(32), Ex: `DEV-202611-0001`, único por tenant)
- `sale_id` (UUID, FK da venda originária)
- `customer_id` (UUID, FK do cliente)
- `status` (VARCHAR(32): `PENDING_REVIEW`, `COMPLETED`, `CANCELLED`, `REJECTED`)
- `origin` (VARCHAR(32): `IN_STORE`, `OMNICHANNEL`, `CUSTOMER_SERVICE`)
- `reason` (VARCHAR(64): `DEFECT`, `DISSATISFACTION`, `PRESCRIPTION_CHANGE`, `OTHER`)
- `refund_method` (VARCHAR(32): `STORE_CREDIT`, `ORIGINAL_PAYMENT`, `EXCHANGE`)
- `notes` (TEXT)
- `created_at_utc`, `updated_at_utc`, `processed_at_utc`, `cancelled_at_utc`
- `created_by`, `updated_by`

#### 3.2. Tabela `return_items` (Entidade `ReturnItem`)
- `id` (UUID, Primary Key)
- `return_id` (UUID, FK para `returns`)
- `sale_item_id` (UUID, FK para o item da venda)
- `product_id` (UUID, FK para o catálogo de produtos)
- `product_name_snapshot` (VARCHAR(256), nome congelado no momento da devolução)
- `quantity` (INT, quantidade devolvida)
- `unit_price_snapshot` (DECIMAL(18,2), valor unitário original)
- `condition` (VARCHAR(32): `INTACT`, `DEFECTIVE`, `DAMAGED`)
- `inventory_disposition` (VARCHAR(32): `RESTOCK`, `QUARANTINE`, `BLOCKED`, `NO_RETURN_TO_STOCK`)
- `restocked_at_utc` (TIMESTAMP WITH TIME ZONE, nulo se não retornou ao estoque)

#### 3.3. Tabela `return_event_logs` (Entidade `ReturnEventLog`)
- `id` (UUID, Primary Key)
- `return_id` (UUID, FK para `returns`)
- `event_type` (VARCHAR(64): `Created`, `Processed`, `Cancelled`, `StatusChanged`)
- `actor_id` (UUID, usuário que executou a ação)
- `actor_name` (VARCHAR(256))
- `created_at_utc` (TIMESTAMP WITH TIME ZONE)
- `metadata_json` (JSONB / TEXT, payload de contexto contendo justificativas e deltas)

---

### 4. Transações, Idempotência e Tratamento de Falhas

- **Isolamento de Tenant:** Todas as consultas e gravações no `ReturnQueriesHandler` e nos command handlers filtram explicitamente por `TenantId`, obtido com segurança através do `ITenantUserResolver` no contexto HTTP autenticado.
- **Transação Atômica:** O processamento em `ProcessReturnCommandHandler` executa dentro de uma transação do EF Core (`BeginTransactionAsync`). Caso a movimentação de estoque ou qualquer serviço a jusante falhe, a transação é abortada integralmente (*rollback*), impedindo estados inconsistentes.
- **Idempotência Real:** Os endpoints de mutação utilizam a infraestrutura `IIdempotencyService`, garantindo que reenvios de pacotes de rede sob a mesma chave não executem duplicações contábeis.

