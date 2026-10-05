# SALE_COMPLETION_TRANSACTION.md

**Created:** 2026-06-02  
**Type:** Architecture Documentation  
**Status:** COMPLETED  

---

## 1. Overview

Este documento descreve a transação atômica de finalização de venda, garantindo integridade transacional entre vendas, estoque, caixa e fiscal.

---

## 2. Localização

**Classe:** `SaleCompletionService`  
**Método:** `CompleteAsync`  
**Arquivo:** `backend/src/OticaSaas.Api/Services/SaleCompletionService.cs`

---

## 3. Transação Atômica

### 3.1 Escopo da Transação

A finalização de venda é executada dentro de uma transação única que garante:

- **ACID:** Atomicidade, Consistência, Isolamento, Durabilidade
- **Lock:** Lock pessimista na tabela de vendas
- **Idempotência:** Chave única para evitar processamento duplicado

### 3.2 Passos da Transação

```
BEGIN TRANSACTION

1. Validar idempotency_key
2. Lock sale row (FOR UPDATE)
3. Validar status da venda
4. Validar caixa aberto
5. Validar itens da venda
6. Validar estoque disponível
7. Validar pagamentos >= total
8. Revalidar descontos
9. Baixar estoque (idempotente)
10. Criar movimentos de caixa
11. Atualizar status da venda
12. Atribuir número de venda
13. Criar documento fiscal interno
14. Criar FiscalJob (se FiscalEnabled)
15. Criar histórico de status
16. Registrar idempotência
17. Audit log
18. Trigger comissão
19. Trigger CRM

COMMIT TRANSACTION
```

### 3.3 Rollback

Se qualquer passo falhar, a transação inteira é revertida:

- Estoque não é baixado
- Caixa não é movimentado
- Status da venda não é alterado
- Documento fiscal não é criado
- Nenhum efeito colateral persiste

---

## 4. Validações

### 4.1 Idempotência

**Tabela:** `sale_idempotency`

**Constraint:** `ux_sale_idempotency_tenant_key` em `(tenant_id, idempotency_key)`

**Validação:**
```csharp
var existingIdempotency = await _dbContext.SaleIdempotency
    .AsNoTracking()
    .Where(x => x.TenantId == tenantId && x.IdempotencyKey == request.IdempotencyKey)
    .FirstOrDefaultAsync(cancellationToken);

if (existingIdempotency != null)
{
    // Return existing sale id (idempotent response)
    return existingIdempotency.SaleId;
}
```

### 4.2 Status da Venda

**Permitido:** `draft`, `pending_payment`, `paid`

**Bloqueado:** `completed`, `cancelled`, `refunded`

**Validação:**
```csharp
if (!string.Equals(sale.Status, "draft", StringComparison.OrdinalIgnoreCase) &&
    !string.Equals(sale.Status, "pending_payment", StringComparison.OrdinalIgnoreCase) &&
    !string.Equals(sale.Status, "paid", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Somente vendas em draft, pending_payment ou paid podem ser finalizadas.");
```

### 4.3 Caixa Aberto

**Validação:**
```csharp
if (!string.Equals(cashSession.Status, "open", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Caixa não está aberto.");

if (cashSession.BranchId != sale.BranchId)
    throw new InvalidOperationException("Caixa não pertence à mesma filial da venda.");
```

### 4.4 Pagamentos

**Validação:**
```csharp
var totalPaid = payments.Sum(x => x.Amount);
if (totalPaid < sale.TotalAmount)
    throw new InvalidOperationException("Pagamento insuficiente para finalizar a venda.");
```

### 4.5 Estoque Disponível

**Validação:**
```csharp
var available = balance.PhysicalQty
    - balance.ReservedQty
    - balance.InTransferQty
    - balance.InConditionalQty
    - balance.BlockedQty;

if (available < line.Qty)
    throw new InvalidOperationException("Estoque insuficiente para finalizar a venda.");
```

---

## 5. Baixa de Estoque

### 5.1 Processo

**Método:** `DeductStockAsync`

**Passos:**

1. **Agrupar itens por produto**
   ```csharp
   var grouped = sale.Items
       .Where(x => x.ProductId.HasValue)
       .GroupBy(x => x.ProductId!.Value)
       .Select(g => new { ProductId = g.Key, Qty = g.Sum(x => x.Quantity) })
       .ToList();
   ```

2. **Verificar idempotência de baixa**
   ```csharp
   var existingMovement = await _dbContext.StockMovements
       .AsNoTracking()
       .Where(x => x.TenantId == tenantId && 
                  x.BranchId == sale.BranchId &&
                  x.ProductId == line.ProductId &&
                  x.ReferenceType == "sale" &&
                  x.ReferenceId == sale.Id &&
                  x.MovementType == "sale")
       .FirstOrDefaultAsync(cancellationToken);

   if (existingMovement != null)
       continue; // Skip baixa já feita
   ```

3. **Lock StockBalance (FOR UPDATE)**
   ```csharp
   var balances = await _dbContext.StockBalances
       .FromSqlInterpolated($@"SELECT * FROM stock_balances
   WHERE tenant_id = {tenantId} AND branch_id = {sale.BranchId} AND product_id = {line.ProductId}
   FOR UPDATE")
       .ToListAsync(cancellationToken);
   ```

4. **Validar estoque disponível**
   ```csharp
   var available = balance.PhysicalQty
       - balance.ReservedQty
       - balance.InTransferQty
       - balance.InConditionalQty
       - balance.BlockedQty;

   if (available < line.Qty)
       throw new InvalidOperationException("Estoque insuficiente para finalizar a venda.");
   ```

5. **Atualizar PhysicalQty**
   ```csharp
   var before = balance.PhysicalQty;
   var after = before - line.Qty;
   balance.PhysicalQty = after;
   balance.UpdatedAt = DateTimeOffset.UtcNow;
   balance.UpdatedBy = userId;
   ```

6. **Criar StockMovement**
   ```csharp
   _dbContext.StockMovements.Add(new StockMovement
   {
       Id = Guid.NewGuid(),
       TenantId = tenantId,
       BranchId = sale.BranchId,
       ProductId = line.ProductId,
       QuantityDelta = -line.Qty,
       QuantityBefore = before,
       QuantityAfter = after,
       MovementType = "sale",
       ReferenceType = "sale",
       ReferenceId = sale.Id,
       Reason = "sale_completed",
       Status = "posted",
       CreatedAt = DateTimeOffset.UtcNow,
       UpdatedAt = DateTimeOffset.UtcNow,
       CreatedBy = userId,
       UpdatedBy = userId,
   });
   ```

### 5.2 Constraint Única

**Migration:** `20260602125700_AddStockMovementUniqueIndexForSaleDeduplication`

**Constraint:**
```sql
CREATE UNIQUE INDEX ux_stock_movements_sale_deduplication 
ON stock_movements (tenant_id, reference_id, reference_type, movement_type)
WHERE reference_type = 'sale' AND movement_type = 'sale';
```

**Objetivo:** Previne baixa duplicada para a mesma venda em caso de reprocessamento.

---

## 6. Movimentos de Caixa

### 6.1 Processo

**Método:** `CreateCashMovements`

**Passos:**

1. **Calcular troco**
   ```csharp
   var change = totalPaid - sale.TotalAmount;
   ```

2. **Criar movimento para cada pagamento**
   ```csharp
   foreach (var payment in payments)
   {
       _dbContext.CashMovements.Add(new CashMovement
       {
           Id = Guid.NewGuid(),
           TenantId = tenantId,
           BranchId = sale.BranchId,
           CashSessionId = sale.CashSessionId.Value,
           SaleId = sale.Id,
           Type = "in",
           PaymentMethod = payment.Method,
           Amount = payment.Amount,
           Direction = "in",
           Description = "sale_payment",
           CreatedAt = DateTimeOffset.UtcNow,
           CreatedBy = userId
       });
   }
   ```

3. **Criar movimento de troco (se houver)**
   ```csharp
   if (change > 0)
   {
       _dbContext.CashMovements.Add(new CashMovement
       {
           Id = Guid.NewGuid(),
           TenantId = tenantId,
           BranchId = sale.BranchId,
           CashSessionId = sale.CashSessionId.Value,
           SaleId = sale.Id,
           Type = "out",
           PaymentMethod = "dinheiro",
           Amount = change,
           Direction = "out",
           Description = "change",
           CreatedAt = DateTimeOffset.UtcNow,
           CreatedBy = userId
       });
   }
   ```

---

## 7. Atualização de Status

### 7.1 Status da Venda

**Transição:** `paid` → `completed`

**Atualização:**
```csharp
var fromStatus = sale.Status;
sale.Status = SaleStatus.completed.ToString();
sale.SoldAt = DateTimeOffset.UtcNow;
sale.UpdatedAt = DateTimeOffset.UtcNow;
sale.UpdatedBy = userId;
```

### 7.2 Histórico de Status

**Criação:**
```csharp
_dbContext.SaleStatusHistories.Add(new SaleStatusHistory
{
    Id = Guid.NewGuid(),
    TenantId = tenantId,
    BranchId = sale.BranchId,
    SaleId = sale.Id,
    FromStatus = fromStatus,
    ToStatus = SaleStatus.completed.ToString(),
    Reason = "completed",
    CreatedAt = DateTimeOffset.UtcNow,
    CreatedBy = userId
});
```

---

## 8. Documento Fiscal

### 8.1 Criação

**Método:** `CreateInternalFiscalDocumentAsync`

**Processo:**
1. Verificar idempotência (FiscalDocument já existe)
2. Ler feature flags (FiscalEnabled, FiscalProvider, FiscalMode)
3. Criar FiscalDocument com status `pending_fiscal`
4. Criar FiscalDocumentItems
5. Criar FiscalDocumentEvent
6. Criar FiscalJob (se FiscalEnabled = true)

**Detalhes:** Ver [FISCAL_DECOUPLED_STRATEGY.md](./FISCAL_DECOUPLED_STRATEGY.md)

---

## 9. Idempotência

### 9.1 Chave de Idempotência

**Campo:** `IdempotencyKey` em `CompleteSaleRequest`

**Validação:**
```csharp
var existingIdempotency = await _dbContext.SaleIdempotency
    .AsNoTracking()
    .Where(x => x.TenantId == tenantId && x.IdempotencyKey == request.IdempotencyKey)
    .FirstOrDefaultAsync(cancellationToken);

if (existingIdempotency != null)
{
    return existingIdempotency.SaleId;
}
```

### 9.2 Registro de Idempotência

**Criação:**
```csharp
_dbContext.SaleIdempotency.Add(new SaleIdempotency
{
    Id = Guid.NewGuid(),
    TenantId = tenantId,
    SaleId = sale.Id,
    IdempotencyKey = request.IdempotencyKey,
    CreatedAt = DateTimeOffset.UtcNow
});
```

---

## 10. Audit Log

### 10.1 Registro

**Serviço:** `AuditLogService`

**Evento:**
```csharp
await _auditLogService.LogAsync(
    tenantId: tenantId,
    action: "sale.completed",
    entityType: "Sale",
    entityId: sale.Id,
    actorUserId: userId,
    branchId: sale.BranchId,
    changes: new Dictionary<string, object?>
    {
        { "from_status", fromStatus },
        { "to_status", SaleStatus.completed.ToString() },
        { "total_amount", sale.TotalAmount },
        { "sale_number", sale.SaleNumber }
    },
    metadata: new Dictionary<string, object?>
    {
        { "cash_session_id", sale.CashSessionId },
        { "payment_count", payments.Count },
        { "item_count", sale.Items.Count }
    },
    cancellationToken: cancellationToken);
```

---

## 11. Trigger de Comissão

### 11.1 Processamento

**Serviço:** `CommissionService`

**Lógica:**
```csharp
await _commissionService.ProcessSaleCommissionAsync(
    tenantId: tenantId,
    saleId: sale.Id,
    cancellationToken: cancellationToken);
```

**Comportamento:**
- Calcula comissão baseada em regras configuradas
- Cria registros de comissão
- Atualiza comissão do vendedor

**Falha:** Não bloqueia a venda (try-catch com log)

---

## 12. Trigger CRM

### 12.1 Processamento

**Serviço:** `CrmService`

**Evento:** `CrmEvents.SALE_COMPLETED`

**Lógica:**
```csharp
await _crmService.TriggerEventAsync(
    tenantId,
    CrmEvents.SALE_COMPLETED,
    sale.CustomerId,
    sale.Id,
    cancellationToken);
```

**Comportamento:**
- Dispara automações CRM
- Atualiza score do cliente
- Envia notificações (se configurado)

**Falha:** Não bloqueia a venda (try-catch com log)

---

## 13. Commit

### 13.1 SaveChanges

```csharp
await _dbContext.SaveChangesAsync(cancellationToken);
```

### 13.2 Tratamento de Conflito

**Constraint única:** `ux_sale_idempotency_tenant_key`

**Erro:**
```csharp
if (ex is DbUpdateException && ex.InnerException is PostgresException pgEx && pgEx.SqlState == "23505")
{
    // Unique constraint violation - idempotency key already used
    // Return existing sale id
    var existing = await _dbContext.SaleIdempotency
        .AsNoTracking()
        .Where(x => x.TenantId == tenantId && x.IdempotencyKey == request.IdempotencyKey)
        .FirstOrDefaultAsync(cancellationToken);
    
    return existing.SaleId;
}
```

---

## 14. Performance

### 14.1 Otimizações

- **Lock pessimista:** Apenas na tabela de vendas
- **StockBalance lock:** Apenas para produtos da venda
- **Batch insert:** Movimentos de caixa em lote
- **Async/await:** Todas as operações I/O são assíncronas

### 14.2 Timeout

**CancellationToken:** Passado através de toda a cadeia

**Recomendação:** Timeout de 30 segundos para operação completa

---

## 15. Monitoramento

### 15.1 Métricas

- Tempo médio de finalização
- Taxa de sucesso
- Taxa de falha por tipo
- Conflitos de idempotência

### 15.2 Logs

- Início da transação
- Cada passo validado
- Cada erro encontrado
- Commit da transação
- Tempo total de execução

---

## 16. Referências

- [PDV_CAIXA_ESTOQUE_FLOW.md](./PDV_CAIXA_ESTOQUE_FLOW.md)
- [FISCAL_DECOUPLED_STRATEGY.md](./FISCAL_DECOUPLED_STRATEGY.md)
- [CASH_SESSION_RULES.md](./CASH_SESSION_RULES.md)
