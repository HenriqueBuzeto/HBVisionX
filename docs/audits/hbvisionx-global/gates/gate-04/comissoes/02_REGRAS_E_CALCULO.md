# HBVisionX — Gate Global 04-B: Regras Comerciais, Fato Gerador e Cálculo
## Módulo: Comercial / Comissões de Vendedores

---

### 1. Fato Gerador e Reconhecimento da Comissão

No HBVisionX, o fato gerador da comissão comercial é a **conclusão efetiva da venda (`SaleStatus == "COMPLETED"`)**. 

1. **Momento do Reconhecimento:**
   - A comissão é apurada assim que a venda atinge o status `COMPLETED` (seja no checkout do PDV ou na finalização do pedido de venda).
   - O percentual e a base de cálculo aplicados são **congelados** no registro `CommissionEntry` no instante da apuração.
2. **Imutabilidade Histórica:**
   - Alterações posteriores nas regras comerciais (`CommissionRules`) ou percentuais de cadastro do vendedor **não recalculam** vendas passadas retroativamente.
   - A comissão permanece vinculada à competência mensal (`CompetencyPeriod`, formato `YYYY-MM`) da data da venda.

---

### 2. Hierarquia e Mecanismo de Aplicação de Regras (`CommissionRule`)

O cálculo avalia as regras ativas da filial (`BranchId`), ordenadas por **prioridade decrescente (`Priority`)**:

| Nível de Regra (`RuleType`) | Critério de Associação | Aplicação Operacional |
| :--- | :--- | :--- |
| **1. Por Vendedor (`BY_SELLER`)** | `SellerId == sale.SellerId` | Regra negociada para vendedores seniores ou campanhas individuais. |
| **2. Por Produto (`BY_PRODUCT`)** | `ProductId == item.ProductId` | Comissões específicas sobre armações de alto valor ou coleções exclusivas. |
| **3. Por Categoria (`BY_CATEGORY`)** | `ProductCategoryId == item.ProductCategoryId` | Ex: 4.0% em lentes oftálmicas, 3.0% em óculos solares. |
| **4. Por Marca (`BY_BRAND`)** | `ProductBrandId == item.ProductBrandId` | Incentivo específico concedido por fabricantes/grifes. |
| **5. Regra Padrão (`DEFAULT`)** | Sem filtros específicos | Percentual base da filial quando nenhuma regra mais específica for aplicável. |

**Fórmula de Cálculo por Item:**
$$\text{Base Elegível} = (\text{Preço Unitário} \times \text{Quantidade}) - \text{Descontos do Item}$$
$$\text{Comissão Original} = (\text{Base Elegível} \times \frac{\text{Percentual}}{100}) + \text{Valor Fixo}$$

---

### 3. Ciclo de Vida e Tratamento de Devoluções / Estornos

O ciclo de vida da entrada de comissão (`CommissionEntry`) compreende os seguintes estados:

```
[ PENDING ] ──( Aprovação de Fechamento )──> [ APPROVED ] ──( Liquidação / Contas a Pagar )──> [ PAID ]
     │                                              │
     └──( Devolução Parcial / Total / Cancelamento )┴──> [ REVERSED / ADJUSTED ]
```

#### Regras de Estorno Proporcional (Integração Gate 04-A):
1. **Devolução Parcial:**
   - O comando `ReverseCommissionCommand` recebe o valor restituído e subtrai da comissão proporcionalmente ao item devolvido.
   - Cria-se um registro na tabela `commission_adjustments` com `SourceReturnId` e `IdempotencyKey`.
   - Atualiza-se:
     $$\text{AdjustedAmount} = \text{AdjustedAmount} + \text{ReversalAmount}$$
     $$\text{NetCommissionAmount} = \text{OriginalCommissionAmount} - \text{AdjustedAmount}$$
2. **Proteção Contra Sobre-Estorno (*Over-Reversal Protection*):**
   - O valor de estorno nunca pode exceder o saldo remanescente reversível:
     $$\text{MaxReversible} = \text{OriginalCommissionAmount} - \text{AdjustedAmount}$$
   - Se uma devolução posterior tentar estornar mais do que o saldo restante, o valor é travado em `MaxReversible`.
3. **Comissões Já Pagas (`Status == "PAID"`):**
   - A comissão paga **não é apagada**.
   - Cria-se um lançamento de ajuste compensatório (`CommissionAdjustment` com `AdjustmentType = "RETURN"`) que gera um saldo a compensar no próximo ciclo de pagamento do vendedor (ou desconto no contas a pagar).

