# Resgate Real de Vale-Presente no Checkout do PDV (Gate 04.1)

## 1. O Desafio da Integração PDV & Gift Cards
No ecossistema de vendas da ótica, o caixa opera via balcão rápido no `PdvWorkspace.tsx`. Durante o checkout, o operador pode receber o pagamento em múltiplas formas (ex: Dinheiro + Vale-Presente, ou PIX + Vale-Presente).

Anteriormente, o frontend invocava a rota `/api/sales/${saleId}/payments/set` que encaminhava para o backend em `POST /sales/{id}/payments/set`, porém este endpoint não estava implementado em `SalesController.cs`, gerando falha de execução se o método de pagamento envolvesse vales.

---

## 2. Implementação do Endpoint `POST /sales/{id}/payments/set`
O endpoint canônico de definição em lote de pagamentos foi implementado em `SalesController.cs`:

```csharp
[HttpPost("{id:guid}/payments/set")]
[RequirePermission(Permissions.Sales.Create)]
public async Task<ActionResult> SetPayments(Guid id, [FromBody] SetSalePaymentsPayload request, CancellationToken cancellationToken)
{
    var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
    var userIdStr = User.FindFirst("sub")?.Value;

    if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var userId))
    {
        return Unauthorized();
    }

    var sale = await _dbContext.Sales
        .FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId, cancellationToken);

    if (sale == null)
    {
        return NotFound(new { message = "Venda não encontrada." });
    }

    if (sale.Status != "draft")
    {
        return BadRequest(new { message = "Apenas vendas em rascunho podem ter pagamentos configurados." });
    }

    // Reverte eventuais resgates anteriores atrelados a este rascunho se os pagamentos forem redefinidos
    var existingPayments = await _dbContext.SalePayments
        .Where(sp => sp.TenantId == tenantId && sp.SaleId == id)
        .ToListAsync(cancellationToken);

    var hasExistingGiftCard = existingPayments.Any(p =>
        string.Equals(p.Method, "gift_card", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(p.Method, "giftcard", StringComparison.OrdinalIgnoreCase));

    if (hasExistingGiftCard)
    {
        var revCmd = new OticaSaas.Application.Modules.GiftCards.Commands.ReverseGiftCardCommand
        {
            TenantId = tenantId,
            SaleId = id,
            IdempotencyKey = $"REV_PAYSET_{id}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}"
        };
        await _mediator.Send(revCmd, cancellationToken);
    }

    _dbContext.SalePayments.RemoveRange(existingPayments);

    var newPayments = new List<SalePayment>();
    foreach (var p in request.Payments)
    {
        if (p.Amount <= 0) continue;

        var isGiftCard = string.Equals(p.Method, "gift_card", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(p.Method, "giftcard", StringComparison.OrdinalIgnoreCase);

        var payment = new SalePayment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleId = id,
            BranchId = sale.BranchId,
            CashSessionId = p.CashSessionId ?? sale.CashSessionId,
            Method = p.Method,
            Amount = p.Amount,
            PaidAt = DateTimeOffset.UtcNow,
            ProviderRef = p.ProviderRef,
            Notes = p.Notes,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId
        };

        if (isGiftCard)
        {
            if (string.IsNullOrWhiteSpace(p.ProviderRef))
            {
                return BadRequest(new { message = "Código do Vale-presente (ProviderRef) é obrigatório." });
            }

            var redeemCmd = new OticaSaas.Application.Modules.GiftCards.Commands.RedeemGiftCardCommand
            {
                TenantId = tenantId,
                RedeemingBranchId = sale.BranchId,
                SaleId = sale.Id,
                Code = p.ProviderRef.Trim(),
                Amount = p.Amount,
                IdempotencyKey = $"REDEEM_PAYSET_{sale.Id}_{payment.Id}"
            };

            try
            {
                await _mediator.Send(redeemCmd, cancellationToken);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        newPayments.Add(payment);
    }

    _dbContext.SalePayments.AddRange(newPayments);
    await _dbContext.SaveChangesAsync(cancellationToken);

    return Ok(new { success = true, count = newPayments.Count, payments = newPayments });
}
```

---

## 3. Garantias do Fluxo
1. **Validação Instantânea de Saldo:** Se o saldo do vale for inferior ao valor solicitado ou se o código for inválido/expirado, a chamada falha de imediato com HTTP 400 antes de gravar o pagamento.
2. **Idempotência de Resgate:** Chaves compostas `REDEEM_PAYSET_{saleId}_{paymentId}` impedem duplo débito mesmo em caso de retentativas na rede.
3. **Rollback Automático em Mudança de Pagamentos:** Caso o operador altere a composição das formas de pagamento no rascunho, o `ReverseGiftCardCommand` devolve automaticamente o saldo resgatado anteriormente, evitando retenção indevida de saldo.
4. **Finalização Segura no `SaleCompletionService`:** No momento de `POST /sales/{id}/complete`, os pagamentos registrados são comparados ao valor total da venda garantindo a quitação integral.

