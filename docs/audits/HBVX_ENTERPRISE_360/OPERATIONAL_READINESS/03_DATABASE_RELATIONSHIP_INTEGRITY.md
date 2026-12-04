# 03 — AUDITORIA DE RELACIONAMENTOS, INTEGRIDADE E RESTRIÇÕES DO POSTGRESQL

**Projeto:** HB Vision X — ERP SaaS Multi-Tenant & Multi-Branch para Óticas  
**Snapshot / Branch:** `audit/snapshot-commit-2026-10-22` (Commit: `ff6e9e481d802f5566f65c46fad8289ea6fc0772`)  
**Data:** 22/10/2026  
**Status:** AUDITADO VIA SCHEMA REAL DO EF CORE (`AppDbContext.cs` + 191 Configurations)

---

## 1. VISÃO GERAL DA ARQUITETURA DO POSTGRESQL

O banco de dados do HB Vision X opera em **PostgreSQL 16** com isolamento lógico multi-empresa e multi-filial através de colunas `tenant_id` e `branch_id` com Global Query Filters aplicados no EF Core 10.

- **Total de Entidades no Domínio:** 346 classes mapeadas.
- **Total de `DbSet<T>` no `AppDbContext.cs`:** 198 DbSets principais.
- **Classes de Configuração Fluente (`IEntityTypeConfiguration<T>`):** 191 arquivos em `OticaSaas.Infrastructure/Persistence/Configurations/`.
- **Estratégia de PK:** Identificadores universais UUIDv4 gerados no banco (`gen_random_uuid()`).
- **Precisão Financeira:** Moeda estritamente modelada como `numeric(12,2)` ou `numeric(18,2)`. Não há uso de float/double para valores monetários.
- **Controle de Concorrência Otimista (OCC):** Utilização de `builder.Property(x => x.Version).IsConcurrencyToken()` em agregações críticas (`quotes`, `optical_service_orders`, `financial_budgets`).

---

## 2. MAPEAMENTO DOS AGREGADOS CRÍTICOS DA OPERAÇÃO DA ÓTICA

### 2.1. Agregado: Cliente e Crédito (`Customer` / `CustomerCreditLimit` / `CustomerCreditProfile`)
- **Tabela Física:** `customers`, `customer_credit_limits`, `customer_credit_profiles`.
- **Primary Key:** `id` (UUID).
- **Tenant Scope:** `ix_customers_tenant_id`, `ix_customer_credit_limits_tenant_id`.
- **Unique Constraints:**
  - `(tenant_id, document_number)` com filtro `deleted_at IS NULL` (impede duplicidade de CPF/CNPJ no mesmo tenant).
  - `(tenant_id, customer_id)` em `customer_credit_limits` com filtro `deleted_at IS NULL`.
- **Foreign Keys:**
  - `customer_credit_limits.customer_id` ➔ `customers.id` (`ON DELETE RESTRICT`).
- **Políticas de Exclusão:** Soft-delete em `customers`. `RESTRICT` em limites para impedir órfãos.
- **Lacuna / Achado de Negócio:**
  - A baixa de títulos no financeiro não recalcula automaticamente o saldo utilizado (`available_limit`) em tempo real na tabela `customer_credit_limits`. O cálculo hoje é feito on-demand via query somando `financial_receivables` abertos.

### 2.2. Agregado: Catálogo Óptico (`Product` / `ProductModel` / `Frame` / `Lens`)
- **Tabelas Físicas:** `products`, `product_models`, `frames`, `lenses`, `frame_materials`, `lens_treatments`, `sale_item_attribute_snapshots`.
- **Primary Key:** `id` (UUID).
- **Relacionamentos e Cascades:**
  - `frames.product_id` ➔ `products.id` (`ON DELETE CASCADE`).
  - `lenses.product_id` ➔ `products.id` (`ON DELETE CASCADE`).
  - `frame_material_assignments.frame_id` ➔ `frames.id` (`ON DELETE CASCADE`).
  - `lens_treatment_assignments.lens_id` ➔ `lenses.id` (`ON DELETE CASCADE`).
- **Snapshots Imutáveis de Venda:**
  - Tabela `sale_item_attribute_snapshots`: armazena `FRAME_MATERIAL` e `LENS_TREATMENT` no momento da venda com `CapturedAt`. Garante que alterações cadastrais futuras no produto não corrompam notas fiscais ou auditorias passadas.

### 2.3. Agregado: Orçamento (`Quote` / `QuoteItem`)
- **Tabela Física:** `quotes`, `quote_items`, `quote_event_logs`.
- **Primary Key:** `id` (UUID).
- **Unique Constraints:**
  - `(tenant_id, branch_id, quote_number)` UNIQUE (`ux_quotes_tenant_branch_number`).
- **Foreign Keys:**
  - `quotes.customer_id` ➔ `customers.id` (`ON DELETE SET NULL`).
  - `quotes.branch_id` ➔ `branches.id` (`ON DELETE RESTRICT`).
  - `quote_items.quote_id` ➔ `quotes.id` (`ON DELETE CASCADE`).
- **Concorrência:** Coluna `version` configurada como `IsConcurrencyToken()`.

### 2.4. Agregado: Venda & Finalização PDV (`Sale` / `SaleItem` / `SalePayment` / `SaleIdempotency`)
- **Tabelas Físicas:** `sales`, `sale_items`, `sale_payments`, `sale_idempotency`, `sale_status_histories`.
- **Primary Key:** `id` (UUID).
- **Constraints de Check:**
  - `ck_sales_type_valid`: `type IN ('sale','quote','consignment','conditional')`.
  - `ck_sales_status_valid`: `status IN ('draft','completed','cancelled')`.
  - `ck_sales_amounts_nonnegative`: `subtotal_amount >= 0 AND discount_amount >= 0 AND total_amount >= 0`.
  - `ck_sale_payments_amount_positive`: `amount > 0`.
- **Idempotência Física:**
  - Tabela `sale_idempotency`: `(tenant_id, idempotency_key)` com UNIQUE INDEX `ux_sale_idempotency_tenant_key`.
  - Impede duplicidade mesmo se duas requisições idênticas atingirem o banco em milissegundos.
- **Relacionamentos e Cascades:**
  - `sales.branch_id` ➔ `branches.id` (`ON DELETE RESTRICT`).
  - `sales.cash_session_id` ➔ `cash_sessions.id` (`ON DELETE SET NULL`).
  - `sale_items.sale_id` ➔ `sales.id` (`ON DELETE CASCADE`).
  - `sale_payments.sale_id` ➔ `sales.id` (`ON DELETE CASCADE`).
  - `sale_idempotency.sale_id` ➔ `sales.id` (`ON DELETE CASCADE`).

### 2.5. Agregado: Caixa Balcão (`CashSession` / `CashMovement`)
- **Tabelas Físicas:** `cash_sessions`, `cash_movements`, `cash_registers`.
- **Primary Key:** `id` (UUID).
- **Relacionamentos:**
  - `cash_movements.cash_session_id` ➔ `cash_sessions.id` (`ON DELETE RESTRICT`).
  - `cash_sessions.branch_id` ➔ `branches.id` (`ON DELETE RESTRICT`).
- **Integridade de Fechamento:** Coluna `blind_closing` e snapshots de conferência física vs calculada.

### 2.6. Agregado: Estoque Enterprise V3 (`StockBalance` / `StockMovement` / `StockTransfer`)
- **Tabelas Físicas:** `stock_balances`, `stock_movements`, `stock_transfers`, `stock_transfer_items`.
- **Primary Key:** `id` (UUID).
- **Unique Constraints:**
  - `(tenant_id, branch_id, product_id)` UNIQUE em `stock_balances`.
- **Pessimistic Concurrency (Kardex):**
  - Todas as baixas e entradas utilizam `SELECT ... FOR UPDATE` diretamente em `stock_balances` para serialização de concorrência.
- **Relacionamentos:**
  - `stock_movements.stock_balance_id` ➔ `stock_balances.id` (`ON DELETE RESTRICT`).
  - `stock_transfer_items.stock_transfer_id` ➔ `stock_transfers.id` (`ON DELETE CASCADE`).

### 2.7. Agregado: Ordem de Serviço Óptica & Laboratório (`OpticalServiceOrder` / `ServiceOrderItem`)
- **Tabelas Físicas:** `optical_service_orders`, `service_order_items`, `service_order_lenses`, `service_order_lab_trackings`.
- **Primary Key:** `id` (UUID).
- **Unique Constraints:**
  - `(tenant_id, branch_id, order_number)` UNIQUE.
- **Foreign Keys:**
  - `optical_service_orders.customer_id` ➔ `customers.id` (`ON DELETE RESTRICT`).
  - `optical_service_orders.quote_id` ➔ `quotes.id` (`ON DELETE SET NULL`).
  - `optical_service_orders.sale_id` ➔ `sales.id` (`ON DELETE NO ACTION` no PostgreSQL; `ClientSetNull` no ChangeTracker do EF Core).
  - `optical_service_orders.lab_supplier_id` ➔ `suppliers.id` (`ON DELETE SET NULL`).
- **Concorrência:** Coluna `version` configurada como `IsConcurrencyToken()`.

### 2.8. Agregado: Contas a Receber & Baixa de Parcelas (`FinancialReceivable` / `FinancialReceivablePayment`)
- **Tabelas Físicas:** `financial_receivables`, `financial_receivable_payments`, `financial_receivable_payment_reversals`.
- **Primary Key:** `id` (UUID).
- **Unique Constraints:**
  - `(tenant_id, idempotency_key)` UNIQUE em `financial_receivable_payments` (`ux_financial_receivable_payments_tenant_idempotency`).
- **Foreign Keys:**
  - `financial_receivable_payments.financial_receivable_id` ➔ `financial_receivables.id` (`ON DELETE RESTRICT`).
- **Integridade Financeira:** Não é permitido excluir um recebível com pagamentos registrados (`RESTRICT`).

---

## 3. AUDITORIA DE INTEGRIDADE: FÍSICO VS NEGÓCIO VS PRESUMIDO

| Agregado | Vínculo Físico (DB FK) | Vínculo de Negócio (C#) | Vínculo Presumido / Lacuna |
|---|---|---|---|
| **Orçamento ➔ Venda** | Opcional (`quotes.id` não é FK obrigatória em `sales`) | `QuotesController.ConvertToSale` vincula no payload | Risco de conversão duplicada se o status do Quote não for travado via OCC |
| **Venda ➔ OS Laboratório** | `optical_service_orders.sale_id` (FK física) | `TriggerOSWorkflowAsync` no `SaleCompletionService` | Falta validação de não gerar 2 OS se a venda for recompletada |
| **Baixa Recebível ➔ Caixa** | Presumido (não há FK direta entre `financial_receivable_payments` e `cash_movements`) | O serviço precisa gerar o `CashMovement` explicitamente | Se a transação falhar parcialmente, o caixa pode descolar do recebimento |
| **Estoque ➔ OS Laboratório** | Presumido no fluxo laboratorial | `DeductStockAsync` ocorre na Venda, não na OS | Se a lente for encomendada via OS externa, a baixa pode ocorrer antes da chegada da lente |

---

## 4. VERIFICAÇÃO DE INTEGRIDADE E PERFORMANCE

1. **Integridade Estrutural vs Dados Reais:** A modelagem física e as migrations definem integridade referencial com índices de suporte em todas as chaves estrangeiras. A ausência de registros órfãos foi atestada estritamente a nível de estrutura do schema (DDL); a comprovação de integridade sobre dados legados requer a execução de scripts de validação com queries reais de contagem sobre as tabelas populadas na Etapa 4 de homologação.
2. **Índices Tenant-Aware e Performance:** A grande maioria dos índices compostos inicia pelo `tenant_id`. No entanto, a execução de index scan pelo otimizador do PostgreSQL depende das estatísticas coletadas (`ANALYZE`), seletividade e cardinalidade dos dados. A comprovação de performance exigirá planos `EXPLAIN (ANALYZE, BUFFERS)` durante os testes de carga com as óticas piloto.
3. **Colunas Redundantes Identificadas:**
   - Em `sales`: colunas legadas `type` e status duplicado com `sale_status_histories`.
   - Em `optical_service_orders`: atributos de armação duplicados entre `frame_measure_a` e `frame_product_id`. Mantidos intencionalmente para histórico imutável (caso o produto seja editado posteriormente).

---

## 5. PARECER TÉCNICO DE ENGENHARIA DE DADOS

O banco de dados do HB Vision X possui uma modelagem física **robusta e de nível corporativo**. As restrições de unicidade para prevenção de duplicação (`ux_sale_idempotency_tenant_key`, `ux_quotes_tenant_branch_number`, `ux_financial_receivable_payments_tenant_idempotency`) e o uso de bloqueios pessimistas `FOR UPDATE` em tabelas financeiras e de saldo atestam cuidado com integridade transacional. As lacunas existentes concentram-se na orquestração dos side-effects entre módulos na camada de aplicação C#, e não na falta de recursos do PostgreSQL. Classificação: **VERIFIED_CODE comprovado / VERIFIED_DATABASE em dados reais pendente da Etapa 4.**
