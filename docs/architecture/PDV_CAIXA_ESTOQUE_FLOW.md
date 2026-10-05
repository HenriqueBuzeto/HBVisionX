# PDV_CAIXA_ESTOQUE_FLOW.md

**Created:** 2026-06-02  
**Type:** Architecture Documentation  
**Status:** COMPLETED  

---

## 1. Overview

Este documento descreve o fluxo operacional completo do PDV (Ponto de Venda), incluindo gerenciamento de caixa, baixa de estoque e processamento de pagamentos, com o módulo fiscal desacoplado.

---

## 2. Modelo de Status da Venda

### 2.1 Status Definidos

| Status | Descrição | Transições Permitidas |
|--------|-----------|----------------------|
| `draft` | Venda aberta, ainda editável | → `pending_payment`, `cancelled` |
| `pending_payment` | Itens definidos, aguardando pagamento | → `paid`, `cancelled` |
| `paid` | Pagamento validado | → `completed`, `cancelled` |
| `completed` | Estoque baixado e caixa movimentado | → `refunded` |
| `cancelled` | Venda cancelada antes de concluir | - |
| `refunded` | Venda estornada após concluir | - |

### 2.2 Regras de Transição

- **Draft → PendingPayment**: Quando o primeiro pagamento é adicionado
- **PendingPayment → Paid**: Quando total dos pagamentos >= total da venda
- **Paid → Completed**: Apenas após validação de caixa aberto, estoque disponível e idempotency
- **Completed → Refunded**: Após processo de estorno (não implementado nesta sprint)
- **Any → Cancelled**: Apenas se status for `draft` ou `pending_payment`

---

## 3. Fluxo de Caixa

### 3.1 Abertura de Caixa

**Endpoint:** `POST /finance/cash-sessions`

**Validações:**
- Não permitir dois caixas abertos para a mesma filial
- Valida BranchId
- Valida OperatorUserId

**Campos mínimos:**
- `tenant_id`
- `branch_id`
- `user_id`
- `opened_at`
- `opening_amount`
- `status = "open"`

### 3.2 Movimentos de Caixa

**Endpoint:** `POST /finance/cash-sessions/{id}/movements`

**Tipos de movimento:**
- `in`: Entrada (venda, suprimento)
- `out`: Saída (sangria, estorno, despesa)

**Métodos de pagamento:**
- `dinheiro`
- `pix`
- `debito`
- `credito`
- `boleto`
- `transferencia`
- `outros`

### 3.3 Fechamento de Caixa

**Endpoint:** `PUT /finance/cash-sessions/{id}/close`

**Validações:**
- Caixa deve estar com status `open`
- Não permitir fechar caixa com vendas em andamento (`draft`, `pending_payment`, `paid`)
- Valida ClosedBy
- Valida ClosingAmount

**Cálculos:**
- Abertura
- Dinheiro esperado
- PIX total
- Débito total
- Crédito total
- Sangrias
- Suprimentos
- Estornos
- Total vendido
- Diferença informada x esperado

---

## 4. Fluxo de Venda

### 4.1 Criação de Venda (Draft)

**Endpoint:** `POST /sales/draft`

**Validações:**
- BranchId obrigatório
- CashSessionId obrigatório
- Valida caixa existe
- Valida caixa está aberto
- Valida caixa da mesma filial

**Status inicial:** `draft`

### 4.2 Adição de Item

**Endpoint:** `POST /sales/{id}/items`

**Validações:**
- Produto existe
- Produto pertence ao tenant
- Quantidade > 0
- Preço >= 0
- Venda em `draft` ou `pending_payment`

**Recálculo automático:**
- Subtotal
- Desconto
- Total

### 4.3 Remoção de Item

**Endpoint:** `DELETE /sales/{id}/items/{itemId}`

**Validações:**
- Item existe
- Item pertence à venda
- Venda em `draft` ou `pending_payment`

**Recálculo automático:**
- Subtotal
- Desconto
- Total

### 4.4 Alteração de Item

**Endpoint:** `PUT /sales/{id}/items/{itemId}`

**Validações:**
- Item existe
- Item pertence à venda
- Venda em `draft` ou `pending_payment`
- Quantidade > 0
- Preço >= 0
- Estoque disponível (opcional)

**Recálculo automático:**
- Subtotal
- Desconto
- Total

### 4.5 Adição de Pagamento

**Endpoint:** `POST /sales/{id}/payments`

**Validações:**
- Venda existe
- Venda em `draft` ou `pending_payment`
- Valor > 0
- Caixa vinculado

**Atualização de status:**
- `draft` → `pending_payment` (primeiro pagamento)
- `pending_payment` → `paid` (total pago >= total venda)

**Métodos suportados:**
- `pix`
- `cash`
- `card`
- `transfer`
- `boleto`
- `other`

### 4.6 Finalização de Venda

**Endpoint:** `POST /sales/{id}/complete`

**Validações:**
- IdempotencyKey obrigatório
- Lock na tabela de vendas (FOR UPDATE)
- Status em `draft`, `pending_payment` ou `paid`
- Caixa vinculado
- Caixa existe
- Caixa está aberto
- Caixa da mesma filial
- Itens existem
- Pagamento >= total da venda

**Processo transacional:**
1. Validar descontos
2. Baixar estoque (idempotente)
3. Criar movimentos de caixa
4. Atualizar status para `completed`
5. Atribuir número de venda
6. Criar documento fiscal interno (PendingFiscal)
7. Criar FiscalJob (se FiscalEnabled = true)
8. Criar histórico de status
9. Registrar idempotência
10. Audit log
11. Trigger comissão
12. Trigger CRM

---

## 5. Fluxo de Estoque

### 5.1 Baixa de Estoque

**Local:** `SaleCompletionService.DeductStockAsync`

**Validações:**
- Lock no StockBalance (FOR UPDATE)
- Estoque disponível >= quantidade solicitada
- Idempotência (verifica se já foi baixado)

**Processo:**
1. Agrupar itens por produto
2. Para cada produto:
   - Verificar se já existe baixa (idempotência)
   - Lock StockBalance
   - Validar estoque disponível
   - Atualizar PhysicalQty
   - Criar StockMovement
3. Commit transaction

**Constraint única:**
- `ux_stock_movements_sale_deduplication` em `(tenant_id, reference_id, reference_type, movement_type)`
- Previne baixa duplicada para a mesma venda

### 5.2 Idempotência

- Verifica se StockMovement já existe para a venda
- Se existir, skip baixa
- Garante que duplo clique não cause baixa dupla

---

## 6. Fluxo Fiscal (Desacoplado)

### 6.1 Criação de Documento Fiscal Interno

**Local:** `SaleCompletionService.CreateInternalFiscalDocumentAsync`

**Processo:**
1. Verificar se documento já existe (idempotência)
2. Verificar feature flags (FiscalEnabled, FiscalProvider, FiscalMode)
3. Criar FiscalDocument com status `pending_fiscal`
4. Criar FiscalDocumentItems
5. Criar FiscalDocumentEvent
6. Criar FiscalJob (se FiscalEnabled = true)

**Status do documento:**
- `pending_fiscal`: Documento criado, aguardando transmissão
- Não transmite para SEFAZ nesta sprint

### 6.2 Feature Flags

**Entidade:** `TenantFeatures`

**Campos:**
- `FiscalEnabled`: bool (default: false)
- `FiscalProvider`: string (ex: "municipal", "nfe", "nfce")
- `FiscalMode`: string (ex: "production", "homologation")

**Regras:**
- Se `FiscalEnabled = false`: Não cria FiscalJob
- Se `FiscalEnabled = true`: Cria FiscalJob com status `pending_transmission`

---

## 7. Endpoints Backend

### 7.1 Vendas

| Método | Endpoint | Descrição |
|--------|----------|-----------|
| GET | `/sales/{id}` | Buscar venda por ID |
| GET | `/sales` | Listar vendas com filtros |
| POST | `/sales/draft` | Criar rascunho de venda |
| GET | `/sales/{id}/items` | Listar itens da venda |
| POST | `/sales/{id}/items` | Adicionar item à venda |
| DELETE | `/sales/{id}/items/{itemId}` | Remover item da venda |
| PUT | `/sales/{id}/items/{itemId}` | Alterar item da venda |
| POST | `/sales/{id}/payments` | Adicionar pagamento à venda |
| POST | `/sales/{id}/complete` | Finalizar venda |

### 7.2 Caixa

| Método | Endpoint | Descrição |
|--------|----------|-----------|
| GET | `/finance/cash-sessions` | Listar sessões de caixa |
| GET | `/finance/cash-sessions/current` | Buscar sessão atual |
| GET | `/finance/cash-sessions/{id}` | Buscar sessão por ID |
| POST | `/finance/cash-sessions` | Abrir caixa |
| PUT | `/finance/cash-sessions/{id}/close` | Fechar caixa |
| POST | `/finance/cash-sessions/{id}/movements` | Criar movimento de caixa |

### 7.3 Estoque

| Método | Endpoint | Descrição |
|--------|----------|-----------|
| GET | `/api/stock/balances` | Listar saldos de estoque |
| GET | `/api/stock/movements` | Listar movimentos de estoque |
| POST | `/api/stock/adjustments` | Criar ajuste de estoque |

### 7.4 Fiscal

| Método | Endpoint | Descrição |
|--------|----------|-----------|
| GET | `/fiscal/documents` | Listar documentos fiscais |
| GET | `/fiscal/documents/{id}` | Buscar documento fiscal por ID |

---

## 8. Frontend

### 8.1 PDV

**Local:** `app/(app)/pdv/balcao/page.tsx`

**Status:** Placeholder temporário (redireciona para dashboard)

**Ação necessária:** Implementar componente PDVPage com fluxo completo de venda

### 8.2 Caixa PDV

**Local:** `app/(pdv)/pdv/caixa/page.tsx`

**Status:** Implementado

**Funcionalidades:**
- Buscar caixa atual
- Exibir informações do caixa
- Listar movimentos recentes
- Fechar caixa

### 8.3 Caixa Financeiro

**Local:** `app/(app)/financeiro/caixa/page.tsx`

**Status:** Implementado (funcionalidade completa)

**Funcionalidades:**
- Listagem de sessões de caixa
- Abertura/fechamento de caixa
- Sangria/suprimento
- Listagem de movimentos

---

## 9. Migrations Criadas

| Migration | Descrição |
|-----------|-----------|
| `20260602125700_AddStockMovementUniqueIndexForSaleDeduplication` | Adiciona constraint única para evitar baixa duplicada de estoque |
| `20260602125701_AddFiscalFeatureFlagsToTenantFeatures` | Adiciona campos FiscalEnabled, FiscalProvider, FiscalMode ao TenantFeatures |

---

## 10. Testes Criados

| Teste | Descrição |
|-------|-----------|
| `RemoveSaleItemCommandHandlerTests` | Testes para remoção de item da venda |
| `UpdateSaleItemCommandHandlerTests` | Testes para alteração de item da venda |

---

## 11. Próximos Passos

1. Implementar componente PDVPage completo
2. Implementar fluxo de estorno de venda
3. Implementar worker para processar FiscalJobs
4. Implementar transmissão para SEFAZ (quando fiscal estiver habilitado)
5. Implementar validações de estoque ao adicionar item (reserva)
6. Implementar cálculo completo de fechamento de caixa
