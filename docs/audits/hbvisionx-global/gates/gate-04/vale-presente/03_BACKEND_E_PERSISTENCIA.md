# Backend e Persistência — Vales-Presente (Gate Global 04-E)

## 1. Mapeamento de Entidades no PostgreSQL

### 1.1 Tabela `gift_cards`
- Mapeada via convenções do EF Core no `AppDbContext`.
- Estrutura de colunas:
  - `id`: `uuid` (PK)
  - `tenant_id`: `uuid` (Indexado)
  - `issued_branch_id`: `uuid` (Filial de emissão)
  - `redeem_scope`: `text` ("TENANT" ou "BRANCH")
  - `code`: `text` (Código de resgate seguro de 12 caracteres gerado via `RandomNumberGenerator`)
  - `original_balance`: `numeric` (Valor inicial emitido)
  - `available_balance`: `numeric` (Saldo residual disponível para consumo)
  - `status`: `text` ("ACTIVE", "DEPLETED", "EXPIRED", "CANCELLED")
  - `valid_until`: `timestamptz` (Prazo de vigência opcional)
  - `buyer_customer_id`: `uuid` (Cliente comprador)
  - `beneficiary_customer_id`: `uuid` (Beneficiário portador)
  - `message`: `text` (Mensagem ou observação)
  - `version`: `bigint` (Token de concorrência OCC)
  - `created_at`, `created_by`, `updated_at`, `updated_by`, `deleted_at`: Auditoria padrão

### 1.2 Tabela `gift_card_transactions`
- Relacionamento: 1 GiftCard -> N GiftCardTransactions.
- Estrutura de colunas:
  - `id`: `uuid` (PK)
  - `gift_card_id`: `uuid` (FK para `gift_cards` com índice e exclusão cascata)
  - `tenant_id`: `uuid`
  - `branch_id`: `uuid` (Filial onde a operação ocorreu)
  - `transaction_type`: `text` ("ISSUE", "REDEEM", "REVERSAL", "CANCEL")
  - `amount`: `numeric` (Positivo em créditos, negativo em amortizações)
  - `balance_after`: `numeric` (Snapshot do saldo imediatamente após o evento)
  - `sale_id`: `uuid` (Venda correlacionada quando resgate/estorno)
  - `reason`: `text` (Histórico descritivo do lançamento)
  - `idempotency_key`: `text` (Chave de desduplicação)
  - `created_at`, `created_by`, `updated_at`, `updated_by`, `deleted_at`: Auditoria padrão

---

## 2. Handlers e Controladores Implementados

### 2.1 `GiftCardsApi.cs`
Endpoints implementados e protegidos:
1. `GET /api/gift-cards/summary`: Fornece os 4 KPIs consolidados e listagem com códigos mascarados (`RequirePermission(Permissions.Sales.View)`).
2. `GET /api/gift-cards/{id}`: Detalhamento com extrato completo de transações (`RequirePermission(Permissions.Sales.View)`).
3. `GET /api/gift-cards/balance`: Consulta de saldo por código para fechamento no PDV (`RequirePermission(Permissions.Sales.View)`).
4. `POST /api/gift-cards/issue`: Emissão respaldada por operação e idempotência (`RequirePermission(Permissions.Sales.Create)`).
5. `POST /api/gift-cards/redeem`: Resgate de saldo vinculado à venda (`RequirePermission(Permissions.Sales.Create)`).
6. `POST /api/gift-cards/reverse`: Reversão de resgate para cancelamento/devolução (`RequirePermission(Permissions.Sales.Create)`).
7. `POST /api/gift-cards/{id}/cancel`: Cancelamento administrativo com compensação (`RequirePermission(Permissions.Sales.Cancel)`).

### 2.2 `GiftCardQueriesHandler.cs`
Agrega os indicadores de vales ativos, saldo total disponível no passivo, volume emitido e resgates concluídos em lote, sem gargalos de N+1 queries.

