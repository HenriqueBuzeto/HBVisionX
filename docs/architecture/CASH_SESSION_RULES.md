# CASH_SESSION_RULES.md

**Created:** 2026-06-02  
**Type:** Architecture Documentation  
**Status:** COMPLETED  

---

## 1. Overview

Este documento descreve as regras de negócio e validações para o gerenciamento de sessões de caixa no sistema PDV.

---

## 2. Definições

### 2.1 Sessão de Caixa (CashSession)

**Tabela:** `cash_sessions`

**Campos principais:**
- `id`: Guid
- `tenant_id`: Guid
- `branch_id`: Guid
- `cash_id`: string (identificador do caixa físico)
- `cash_label`: string (nome do caixa)
- `operator_user_id`: string (ID do operador)
- `operator_name`: string (nome do operador)
- `shift`: string (turno: manhã, tarde, noite)
- `status`: string (open, closed)
- `opened_at`: DateTimeOffset
- `closed_at`: DateTimeOffset (nullable)
- `opening_amount`: decimal
- `closing_amount`: decimal (nullable)
- `notes`: string (nullable)

### 2.2 Movimento de Caixa (CashMovement)

**Tabela:** `cash_movements`

**Campos principais:**
- `id`: Guid
- `tenant_id`: Guid
- `branch_id`: Guid
- `cash_session_id`: Guid
- `sale_id`: Guid (nullable)
- `type`: string (in, out)
- `payment_method`: string (dinheiro, pix, debito, credito, etc.)
- `amount`: decimal
- `direction`: string (in, out)
- `description`: string
- `created_at`: DateTimeOffset
- `created_by`: Guid

---

## 3. Regras de Abertura

### 3.1 Validações

**Endpoint:** `POST /finance/cash-sessions`

**Validações obrigatórias:**

1. **BranchId obrigatório**
   ```csharp
   if (request.BranchId == Guid.Empty)
       throw new InvalidOperationException("BranchId é obrigatório.");
   ```

2. **Um caixa aberto por filial**
   ```csharp
   var existingOpenSession = await _dbContext.CashSessions
       .AsNoTracking()
       .Where(cs => cs.TenantId == tenantId && cs.BranchId == request.BranchId && cs.Status == "open")
       .FirstOrDefaultAsync(cancellationToken);

   if (existingOpenSession != null)
       throw new InvalidOperationException("Já existe uma sessão de caixa aberta para esta filial.");
   ```

3. **OpeningAmount >= 0**
   ```csharp
   if (request.OpeningAmount < 0)
       throw new InvalidOperationException("Valor de abertura não pode ser negativo.");
   ```

### 3.2 Campos Opcionais

- `cash_id`: Identificador do caixa físico (opcional)
- `cash_label`: Nome do caixa (opcional)
- `operator_user_id`: ID do operador (opcional)
- `operator_name`: Nome do operador (opcional)
- `shift`: Turno (opcional)
- `initial_by_method_cents`: Valores iniciais por método de pagamento (opcional)

### 3.3 Status Inicial

**Status:** `open`

**Timestamp:** `opened_at = DateTimeOffset.UtcNow`

---

## 4. Regras de Fechamento

### 4.1 Validações

**Endpoint:** `PUT /finance/cash-sessions/{id}/close`

**Validações obrigatórias:**

1. **Caixa existe**
   ```csharp
   if (cashSession == null)
       throw new InvalidOperationException("Sessão de caixa não encontrada.");
   ```

2. **Caixa está aberto**
   ```csharp
   if (cashSession.Status != "open")
       throw new InvalidOperationException("Apenas sessões abertas podem ser fechadas.");
   ```

3. **Nenhuma venda em andamento**
   ```csharp
   var salesInProgress = await _dbContext.Sales
       .AsNoTracking()
       .Where(s => s.TenantId == tenantId && s.CashSessionId == id && 
                  (s.Status == "draft" || s.Status == "pending_payment" || s.Status == "paid"))
       .CountAsync(cancellationToken);

   if (salesInProgress > 0)
       throw new InvalidOperationException($"Não é possível fechar o caixa com {salesInProgress} venda(s) em andamento.");
   ```

4. **ClosingAmount >= 0**
   ```csharp
   if (request.ClosingAmount < 0)
       throw new InvalidOperationException("Valor de fechamento não pode ser negativo.");
   ```

### 4.2 Status Final

**Status:** `closed`

**Timestamp:** `closed_at = DateTimeOffset.UtcNow`

### 4.3 Cálculos (Futuro)

**Não implementado nesta sprint.**

**Cálculos planejados:**

1. **Total por método de pagamento**
   - Dinheiro: soma de movimentos type='in' e payment_method='dinheiro'
   - PIX: soma de movimentos type='in' e payment_method='pix'
   - Débito: soma de movimentos type='in' e payment_method='debito'
   - Crédito: soma de movimentos type='in' e payment_method='credito'

2. **Sangrias**
   - Soma de movimentos type='out' e description='sangria'

3. **Suprimentos**
   - Soma de movimentos type='in' e description='suprimento'

4. **Estornos**
   - Soma de movimentos type='out' e description='estorno'

5. **Total esperado**
   - OpeningAmount + Total vendas + Suprimentos - Sangrias - Estornos

6. **Diferença**
   - ClosingAmount - Total esperado

---

## 5. Regras de Movimentos

### 5.1 Validações

**Endpoint:** `POST /finance/cash-sessions/{id}/movements`

**Validações obrigatórias:**

1. **Caixa existe**
   ```csharp
   if (cashSession == null)
       throw new InvalidOperationException("Sessão de caixa não encontrada.");
   ```

2. **Caixa está aberto**
   ```csharp
   if (cashSession.Status != "open")
       throw new InvalidOperationException("Apenas sessões abertas podem receber movimentos.");
   ```

3. **Amount > 0**
   ```csharp
   if (request.Amount <= 0)
       throw new InvalidOperationException("Valor deve ser maior que zero.");
   ```

### 5.2 Tipos de Movimento

**Type:** `in` ou `out`

**Direction:** `in` ou `out`

**Regra:** Type e Direction devem ser iguais

### 5.3 Métodos de Pagamento

**Valores permitidos:**
- `dinheiro`
- `pix`
- `debito`
- `credito`
- `boleto`
- `transferencia`
- `outros`

### 5.4 Descrições Comuns

**Entradas (type='in'):**
- `sale_payment`: Pagamento de venda
- `suprimento`: Suprimento de caixa
- `adjustment_in`: Ajuste positivo

**Saídas (type='out'):**
- `change`: Troco
- `sangria`: Sangria
- `estorno`: Estorno
- `adjustment_out`: Ajuste negativo

---

## 6. Regras de Venda

### 6.1 Venda Exige Caixa Aberto

**Validação na criação de rascunho:**
```csharp
if (!sale.CashSessionId.HasValue)
    throw new InvalidOperationException("Venda sem caixa vinculado.");

var cashSession = await _dbContext.CashSessions
    .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == sale.CashSessionId.Value, cancellationToken);

if (cashSession == null)
    throw new InvalidOperationException("Caixa não encontrado.");

if (!string.Equals(cashSession.Status, "open", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Caixa não está aberto.");

if (cashSession.BranchId != sale.BranchId)
    throw new InvalidOperationException("Caixa não pertence à mesma filial da venda.");
```

### 6.2 Venda Vinculada à Filial do Caixa

**Regra:** BranchId da venda deve ser igual ao BranchId do caixa

**Validação:**
```csharp
if (cashSession.BranchId != sale.BranchId)
    throw new InvalidOperationException("Caixa não pertence à mesma filial da venda.");
```

---

## 7. Regras de Consistência

### 7.1 Consistência de Status

**Regra:** Venda não pode ser finalizada se caixa estiver fechado

**Validação:**
```csharp
if (!string.Equals(cashSession.Status, "open", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Caixa não está aberto.");
```

### 7.2 Consistência de Filial

**Regra:** Todos os componentes devem pertencer à mesma filial

**Componentes:**
- Sale.BranchId
- CashSession.BranchId
- SaleItem.BranchId
- SalePayment.BranchId
- CashMovement.BranchId

---

## 8. Regras de Idempotência

### 8.1 Movimentos de Venda

**Regra:** Movimentos de caixa gerados por venda não devem ser duplicados

**Implementação:**
- Movimentos são criados dentro da transação de finalização de venda
- Se transação falhar, movimentos não são criados
- Idempotency key previne duplicação de finalização

### 8.2 Movimentos Manuais

**Regra:** Movimentos manuais (sangria, suprimento) não têm idempotência

**Recomendação:** Frontend deve validar e prevenir duplo clique

---

## 9. Regras de Segurança

### 9.1 Permissões

**Permissões necessárias:**

- `cash.open`: Abrir caixa
- `cash.close`: Fechar caixa
- `cash.view`: Visualizar caixa
- `cash.movement`: Criar movimentos manuais (sangria, suprimento)

### 9.2 Auditoria

**Tabela:** `audit_events`

**Eventos auditados:**
- `cash.opened`: Abertura de caixa
- `cash.closed`: Fechamento de caixa
- `cash.movement.created`: Criação de movimento
- `cash.movement.deleted`: Exclusão de movimento

### 9.3 Rastreabilidade

**Campos de rastreabilidade:**
- `created_by`: Usuário que criou
- `created_at`: Timestamp de criação
- `updated_by`: Usuário que atualizou
- `updated_at`: Timestamp de atualização

---

## 10. Regras de Concorrência

### 10.1 Lock

**Lock pessimista:** Não implementado nesta sprint

**Recomendação futura:**
- Lock na tabela cash_sessions durante fechamento
- Lock na tabela stock_balances durante baixa

### 10.2 Conflitos

**Conflito potencial:**
- Dois usuários tentando fechar o mesmo caixa simultaneamente

**Solução futura:**
- Implementar lock pessimista
- Implementar versionamento (rowversion)

---

## 11. Regras de Integração

### 11.1 Integração com Vendas

**Movimentos automáticos:**
- Criados durante finalização de venda
- Vinculados à SaleId
- Type='in' para pagamentos
- Type='out' para troco

### 11.2 Integração com Estoque

**Sem integração direta:**
- Estoque tem seu próprio movimento (StockMovement)
- Caixa tem seu próprio movimento (CashMovement)
- Ambos são criados na mesma transação

### 11.3 Integração com Fiscal

**Sem integração direta:**
- FiscalDocument não afeta caixa
- FiscalJob não afeta caixa
- Caixa é independente de fiscal

---

## 12. Frontend

### 12.1 Caixa PDV

**Local:** `app/(pdv)/pdv/caixa/page.tsx`

**Funcionalidades:**
- Buscar caixa atual
- Exibir informações do caixa
- Listar movimentos recentes
- Fechar caixa

### 12.2 Caixa Financeiro

**Local:** `app/(app)/financeiro/caixa/page.tsx`

**Funcionalidades:**
- Listagem de sessões de caixa
- Abertura/fechamento de caixa
- Sangria/suprimento
- Listagem de movimentos

---

## 13. API Endpoints

| Método | Endpoint | Descrição |
|--------|----------|-----------|
| GET | `/finance/cash-sessions` | Listar sessões de caixa |
| GET | `/finance/cash-sessions/current` | Buscar sessão atual |
| GET | `/finance/cash-sessions/{id}` | Buscar sessão por ID |
| POST | `/finance/cash-sessions` | Abrir caixa |
| PUT | `/finance/cash-sessions/{id}/close` | Fechar caixa |
| POST | `/finance/cash-sessions/{id}/movements` | Criar movimento de caixa |

---

## 14. Referências

- [PDV_CAIXA_ESTOQUE_FLOW.md](./PDV_CAIXA_ESTOQUE_FLOW.md)
- [SALE_COMPLETION_TRANSACTION.md](./SALE_COMPLETION_TRANSACTION.md)
