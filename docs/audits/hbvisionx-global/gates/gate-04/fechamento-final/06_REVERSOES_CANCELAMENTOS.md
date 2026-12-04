# Reversões, Cancelamentos e Ciclo de Vida do Gift Card (Gate 04.1)

## 1. Ciclo de Estados do Vale-Presente

```
          [EMISSÃO COM LASTRO]
                   |
                   v
              +----------+   Saldo Consumido = 100%
              |  ACTIVE  | -------------------------> +------------+
              +----------+                            |  DEPLETED  |
               |        ^                             +------------+
               |        | Estorno de Venda (Reversão)       |
Cancelamento   |        +-----------------------------------+
Definitivo     |
               v
         +-----------+
         | CANCELLED |
         +-----------+
```

---

## 2. Reversão Segura de Resgates (`ReverseGiftCardCommandHandler`)

Ao cancelar uma venda no balcão (`CancelSaleCommandHandler`) ou processar a devolução total de itens devolvidos (`ProcessReturnCommandHandler`), o sistema dispara `ReverseGiftCardCommand`.

### Regras de Negócio do Estorno:
1. **Localização Exata:** Localiza unicamente as transações de tipo `REDEEM` vinculadas àquele `SaleId` e ao `TenantId`.
2. **Restituição do Saldo:** Devolve o valor exato resgatado para o `AvailableBalance` do cartão.
3. **Reativação de Cartões Esgotados:** Se o cartão estava com status `DEPLETED`, ele retorna automaticamente ao status `ACTIVE`.
4. **Registro no Razão:** Gera transação de tipo `REVERSAL`, associada à venda estornada e idempotente por transação de resgate.
5. **Atualização de Versão OCC:** Incrementa `Version++` para salvaguarda de concorrência.

---

## 3. Cancelamento Definitivo (`CancelGiftCardCommandHandler`)

Se um cartão precisa ser inutilizado (ex: perda física comunicada pelo cliente, expiração administrativa ou suspeita de fraude):
1. **Permissão Restrita:** Exige permissão `sales.cancel`.
2. **Zeramento do Saldo:** O `AvailableBalance` é zerado.
3. **Registro no Razão:** Uma transação `CANCEL` é gravada com valor negativo igual ao saldo que ainda restava no momento do cancelamento. O saldo após (`BalanceAfter`) fica em R$ 0,00.
4. **Imutabilidade do Histórico:** O cartão não é deletado do banco (`deleted_at` não é chamado para manter a integridade fiscal e o histórico contábil). O status passa para `CANCELLED`.

