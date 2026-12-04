# Emissão e Lastro Financeiro dos Vales-Presente (Gate 04.1)

## 1. Princípio da Contrapartida Contábil
Vales-presente representam um **passivo circulante** da ótica (obrigação de entregar produtos no futuro). A emissão sem contrapartida registrada configura um risco de fraude ou descontrole de fluxo de caixa.

No Gate 04.1, foram estabelecidas 4 modalidades estritas de lastro para emissão no HBVisionX:

1. **`PAID_SALE` (Venda de Cartão Presente no Balcão):**
   - O cliente adquire o cartão pagando via Dinheiro, PIX ou Cartão no PDV.
   - O recebimento financeiro entra no caixa (`cash_movements` ou `financial_receivables`), balanceando o passivo do Gift Card.
2. **`RETURN_CREDIT` (Crédito Gerado por Devolução/Troca):**
   - Gerado automaticamente pelo módulo de Trocas e Devoluções (`ProcessReturnCommandHandler`) quando o cliente opta por crédito em loja em vez de reembolso em dinheiro.
3. **`PROMOTIONAL` (Bonificação/Campanha Comercial Autorizada):**
   - Emitido como premiação ou fidelização. Exige obrigatoriamente preenchimento de `Justification` formal informando o motivo e a campanha/aprovação da diretoria.
4. **`MANUAL_BACKED` (Aporte Manual Auditado):**
   - Emissão com lastro externo ou institucional, documentada no histórico com identificação do operador responsável.

---

## 2. Modificações no Contrato e Comandos

### DTO `IssueGiftCardCommand`
```csharp
public class IssueGiftCardCommand : IRequest<Guid>
{
    public Guid TenantId { get; set; }
    public Guid IssuedBranchId { get; set; }
    
    public decimal Amount { get; set; }
    public string RedeemScope { get; set; } = "TENANT"; 
    
    public DateTimeOffset? ValidUntil { get; set; }
    
    public Guid? BuyerCustomerId { get; set; }
    public Guid? BeneficiaryCustomerId { get; set; }
    public string? Message { get; set; }

    /// <summary>
    /// Lastro financeiro da emissão: "PAID_SALE", "RETURN_CREDIT", "PROMOTIONAL", "MANUAL_BACKED"
    /// </summary>
    public string OriginType { get; set; } = "PAID_SALE";
    public Guid? OriginReferenceId { get; set; }
    public string? Justification { get; set; }
    
    public string IdempotencyKey { get; set; } = string.Empty;
}
```

### Regra de Validação no `IssueGiftCardCommandHandler`
```csharp
var validOrigins = new[] { "PAID_SALE", "RETURN_CREDIT", "PROMOTIONAL", "MANUAL_BACKED" };
var origin = string.IsNullOrWhiteSpace(request.OriginType) ? "PAID_SALE" : request.OriginType.Trim().ToUpperInvariant();
if (!validOrigins.Contains(origin))
{
    throw new ValidationException($"Origem/lastro financeiro inválido: '{request.OriginType}'. Válidos: {string.Join(", ", validOrigins)}.");
}

if (origin == "PROMOTIONAL" && string.IsNullOrWhiteSpace(request.Justification))
{
    throw new ValidationException("Emissões promocionais exigem justificativa de concessão.");
}
```

---

## 3. Evidência em Teste Automatizado
O teste unitário `IssueGiftCard_WithPromotionalOriginWithoutJustification_ThrowsValidationException` em `backend/tests/OticaSaas.Api.Tests/GiftCardConcurrencyAndCheckoutTests.cs` comprova que qualquer tentativa de emissão promocional arbitrária sem justificativa é bloqueada pelo pipeline do MediatR, lançando `ValidationException`.

