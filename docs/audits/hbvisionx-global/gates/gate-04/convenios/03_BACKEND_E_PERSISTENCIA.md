# Backend e Persistência — Convênios Comerciais (Gate Global 04-D)

## 1. Mapeamento de Tabelas e Entidades no PostgreSQL

### 1.1 Entidade `CustomerAgreement` (`customer_agreements`)
- Mapeamento: `CustomerAgreementConfiguration.cs`.
- Colunas Chave:
  - `id`: `uuid` (PK)
  - `tenant_id`: `uuid` (Indexado)
  - `name`: `text` (Não nulo)
  - `code`: `text` (Unique por tenant com filtro `deleted_at IS NULL`)
  - `discount_type`: `text` (Check constraint: `percentage`, `fixed_value`, `price_table`, `custom`)
  - `discount_value`: `numeric(18,2)`
  - `max_discount_percentage`: `numeric(9,4)`
  - `requires_authorization`: `boolean`
  - `requires_card_number`: `boolean`
  - `validity_start`: `date`
  - `validity_end`: `date`
  - `active`: `boolean`
  - `created_at` / `updated_at` / `deleted_at`: `timestamptz`

### 1.2 Entidade `CustomerAgreementLink` (`customer_agreement_links`)
- Mapeamento: `CustomerAgreementLinkConfiguration.cs`.
- Colunas Chave:
  - `id`: `uuid` (PK)
  - `tenant_id`: `uuid`
  - `customer_id`: `uuid` (FK para `customers`)
  - `agreement_id`: `uuid` (FK para `customer_agreements`)
  - `card_number`: `text`
  - `valid_until`: `date`
  - `is_primary`: `boolean`
  - `active`: `boolean`
  - Restrições Únicas:
    - `(tenant_id, customer_id, agreement_id)` com `deleted_at IS NULL`
    - `(tenant_id, customer_id)` com `deleted_at IS NULL AND active AND is_primary` (garante apenas 1 primário ativo)

### 1.3 Entidade `ConventionUsage` (`convention_usages`)
- Mapeamento de histórico operacional:
  - `id`: `uuid` (PK)
  - `tenant_id`: `uuid`
  - `branch_id`: `uuid`
  - `convention_id`: `uuid`
  - `sale_id`: `uuid`
  - `discount_applied`: `numeric(18,2)`
  - `eligible_amount`: `numeric(18,2)`
  - `snapshot_rule_percentage`: `numeric(18,2)`
  - `snapshot_rule_fixed_amount`: `numeric(18,2)`
  - `idempotency_key`: `text`

---

## 2. Implementação dos Controladores

### 2.1 `CustomerAgreementsController.cs`
- Endpoints implementados com proteção `RequirePermission`:
  - `List`: Paginação e busca por nome/código isolada por `TenantId`.
  - `GetById`: Obtenção do convênio com validação multi-tenant.
  - `Create` e `Update`: Upsert seguro com atualização de carimbo auditável `UpdatedAt`.
  - `Delete`: Soft delete auditável marcando `DeletedAt` e `Active = false`.
  - `GetCommercialSummary`: Agregação de alto desempenho com junção em memória de vínculos de beneficiários e somatório de utilizações em vendas via `ConventionUsages`.
  - `CheckEligibility`: Validação de regras e vigência para uso no balcão de vendas.

### 2.2 `CustomerAgreementLinksController.cs`
- Endpoints implementados:
  - `ListByCustomer`: Listagem de convênios do cliente ordenados pelo primário.
  - `ListByAgreement`: Listagem de clientes beneficiários com documento, carteirinha e status.
  - `LinkCustomer`: Vinculação de cliente a convênio garantindo desmarcação automática de outros primários.
  - `Unlink`: Desvinculação com soft delete auditável.

