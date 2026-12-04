# Regras de Saldo e Transações — Vales-Presente (Gate Global 04-E)

## 1. Ciclo de Vida e Máquina de Estados

Um `GiftCard` no HBVisionX possui estados formais bem definidos:
1. **ACTIVE (Ativo):** Vale com saldo disponível (`AvailableBalance > 0`) dentro da validade (se estipulada) e apto para resgate no PDV.
2. **DEPLETED (Esgotado):** Vale cujo saldo disponível foi totalmente consumido (`AvailableBalance == 0`). Caso uma venda que utilizou o vale seja estornada/devolvida, o handler de reversão restaura o saldo e reativa o cartão automaticamente para `ACTIVE`.
3. **EXPIRED (Expirado):** Vale cuja data limite (`ValidUntil`) é anterior ao momento do resgate.
4. **CANCELLED (Cancelado):** Vale cujo saldo restante foi anulado administrativamente. Os lançamentos anteriores são preservados e um movimento compensatório de débito `CANCEL` é adicionado.

---

## 2. Invariantes de Saldo e Integridade Transacional

### 2.1 Razão Append-Only
- O saldo materializado em `GiftCard.AvailableBalance` é estritamente derivado da somatória dos lançamentos em `GiftCardTransaction`.
- Tipos de transação suportados:
  - `ISSUE`: Crédito inicial na emissão do vale (+Amount).
  - `REDEEM`: Débito referente a resgate parcial ou total em venda no PDV (-Amount).
  - `REVERSAL`: Crédito compensatório por cancelamento ou devolução de venda (+Amount).
  - `CANCEL`: Débito que zera o saldo remanescente por determinação administrativa (-Amount).

### 2.2 Invariantes Obrigatórias
1. **Proibição de Saldo Negativo:** O comando de resgate verifica se `AvailableBalance < request.Amount` e rejeita a operação com `ValidationException` antes de persistir qualquer alteração.
2. **Concorrência Otimista (OCC):** A entidade `GiftCard` possui a propriedade `Version`. A cada movimentação que altera o saldo, a versão é incrementada. Em caso de tentativas simultâneas de resgate em múltiplos caixas, o EF Core dispara `DbUpdateConcurrencyException`, impedindo race conditions.
3. **Idempotência Estrita:** Cada comando (`IssueGiftCardCommand`, `RedeemGiftCardCommand`, `ReverseGiftCardCommand`, `CancelGiftCardCommand`) exige e valida um cabeçalho `IdempotencyKey`. Requisições duplicadas retornam o resultado existente sem duplicar créditos ou débitos.

---

## 3. Escopo de Resgate
- `TENANT`: Permite que o vale seja amortizado em qualquer filial pertencente à mesma rede/empresa.
- `BRANCH`: Restringe o resgate exclusivamente à filial emitente (`IssuedBranchId`). O handler valida se `request.RedeemingBranchId == giftCard.IssuedBranchId`.

