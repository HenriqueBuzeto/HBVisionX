# HBVisionX — Gate Global 04-B: Backend, Arquitetura e Persistência
## Módulo: Comercial / Comissões de Vendedores

---

### 1. Arquitetura de Software (.NET 10 Clean Architecture & MediatR)

O módulo de Comissões de Vendedores opera integrado ao ecossistema do HBVisionX, segregando leitura e mutação:

```
[ HTTP Request ] 
       │
       ▼
[ CommissionsController ]  ──( [RequirePermission] & BranchScopeResolver )
       │
       ├── Commands: 
       │        ├── GenerateCommissionsCommand ──> [ GenerateCommissionsCommandHandler ]
       │        ├── ReverseCommissionCommand   ──> [ ReverseCommissionCommandHandler ]
       │        ├── ApproveCommissionsCommand  ──> [ CommissionBatchActionHandlers ]
       │        └── SettleCommissionBatchCommand ──> [ CommissionBatchActionHandlers ]
       │
       └── Queries: 
                ├── GetCommissionsListQuery    ──> [ CommissionQueriesHandler ]
                └── GetCommissionByIdQuery      ──> [ CommissionQueriesHandler ]
                         │
                         ▼
                [ AppDbContext (PostgreSQL / EF Core) ]
```

---

### 2. Endpoints REST Integrados (`CommissionsController`)

O controlador reside em `backend/src/OticaSaas.Api/Controllers/CommissionsController.cs` sob a rota `[Route("api/commissions")]`:

| Método | Endpoint | Permissão Canônica | Descrição Técnica |
| :--- | :--- | :--- | :--- |
| **`GET`** | `/api/commissions` | `commissions.view` | Lista comissões com paginação, filtros (`branchId`, `sellerId`, `competencyPeriod`, `status`, `search`) e cálculo de KPIs globais despaginados. Valida o escopo da filial via `BranchScopeResolver`. |
| **`GET`** | `/api/commissions/{id}` | `commissions.view` | Retorna o detalhe da comissão por item, incluindo dados da venda original e histórico de ajustes/estornos de devolução. |
| **`POST`** | `/api/commissions/generate/{saleId}` | `commissions.settle` | Aciona o cálculo determinístico das comissões de uma venda concluída (`SaleStatus == "COMPLETED"`). |
| **`POST`** | `/api/commissions/reverse` | `commissions.settle` | Processa estorno proporcional de comissão decorrente de cancelamento ou devolução (com chave de idempotência obrigatória). |
| **`POST`** | `/api/commissions/approve` | `commissions.settle` | Aprova em lote as comissões da competência informada para os vendedores da filial. |
| **`POST`** | `/api/commissions/settle` | `commissions.settle` | Liquida formalmente o lote de comissões, gerando registro em `CommissionSettlement` e marcando as entradas como `PAID`. |

---

### 3. Modelo de Dados e Persistência (PostgreSQL via EF Core)

O módulo reaproveita as tabelas existentes mapeadas no `AppDbContext`:

#### 3.1. Tabela `commission_entries` (Entidade `CommissionEntry`)
- `id` (UUID, Primary Key)
- `tenant_id` (UUID, Chave de Particionamento Lógico Multitenant)
- `branch_id` (UUID, Filial da Venda)
- `seller_id` (UUID, Usuário Vendedor)
- `sale_id` (UUID, Venda Originária)
- `sale_item_id` (UUID, Item da Venda)
- `applied_rule_id` (UUID, Regra de Comissão Utilizada)
- `idempotency_key` (VARCHAR, Chave unívoca de geração por item)
- `eligible_net_value` (NUMERIC(18,2), Valor líquido elegível da venda)
- `applied_percentage` (NUMERIC(5,2), Alíquota congelada na apuração)
- `original_commission_amount` (NUMERIC(18,2), Valor bruto original)
- `adjusted_amount` (NUMERIC(18,2), Soma de todos os estornos/devoluções)
- `net_commission_amount` (NUMERIC(18,2), Valor líquido a receber)
- `paid_amount` (NUMERIC(18,2), Valor efetivamente pago)
- `status` (VARCHAR(32): `PENDING`, `APPROVED`, `PAID`, `REVERSED`)
- `competency_period` (VARCHAR(7), Formato `YYYY-MM`)
- `version` (BIGINT, Concorrência Otimista)

#### 3.2. Tabela `commission_adjustments` (Entidade `CommissionAdjustment`)
- `id` (UUID, Primary Key)
- `tenant_id`, `branch_id`
- `commission_entry_id` (UUID, FK para `commission_entries`)
- `adjustment_type` (VARCHAR(32): `RETURN`, `SALE_CANCELLATION`, `MANUAL`)
- `amount` (NUMERIC(18,2), Valor deduzido)
- `source_return_id` (UUID, FK da devolução originária do Gate 04-A)
- `idempotency_key` (VARCHAR, Previne estorno duplicado na mesma devolução)
- `reason` (TEXT, Justificativa do estorno)

#### 3.3. Tabela `commission_settlements` (Entidade `CommissionSettlement`)
- `id` (UUID, Primary Key)
- `tenant_id`, `branch_id`, `seller_id`
- `competency_period` (VARCHAR(7))
- `total_amount` (NUMERIC(18,2))
- `status` (VARCHAR(32): `PAID`)
- `payment_reference` (VARCHAR(128), Comprovante ou identificador de liquidação)
- `paid_at` (TIMESTAMP WITH TIME ZONE)

