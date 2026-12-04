# HBVisionX — Gate Global 04-A: Fluxos Operacionais e Regras de Negócio
## Módulo: Comercial / Trocas e Devoluções

---

### 1. Visão Geral do Ciclo de Vida da Devolução

O ciclo de vida de uma solicitação de troca ou devolução no HBVisionX opera sob uma máquina de estados estrita:

```
[ PENDING_REVIEW ] ──( ProcessReturnCommand )──> [ COMPLETED ] (Efetiva Estoque e Estornos)
         │
         └──( CancelReturnCommand )──────────> [ CANCELLED ] (Trilha de Auditoria)
```

1. **`PENDING_REVIEW` (Em Análise):** Estado inicial ao cadastrar a solicitação. A devolução foi registrada, mas o estoque **não** foi modificado e os valores financeiros e de comissão ainda não foram revertidos.
2. **`COMPLETED` (Concluída):** Efetivação executada por usuário autorizado (`returns.process`). O motor aciona a movimentação de estoque de acordo com a destinação física selecionada e dispara a reversão de comissões e vale-troca.
3. **`CANCELLED` (Cancelada):** Cancelamento formal da solicitação por usuário autorizado (`returns.cancel`). A solicitação é congelada, e o motivo do cancelamento é registrado no `ReturnEventLog`.
4. **`REJECTED` (Rejeitada):** Caso a análise reprove a solicitação em triagem física.

---

### 2. Regras de Negócio e Validações de Domínio

#### 2.1. Bloqueio de Super-Devolução (Over-return Prevention)
- Uma devolução referencia obrigatoriamente uma venda existente (`SaleId`).
- Cada item retornado (`SaleItemId`) é checado contra a quantidade vendida na venda original.
- **Histórico Acumulado:** O sistema calcula a soma de todas as devoluções ativas (`Status != CANCELLED`) anteriores para o mesmo item.
- **Fórmula de Elegibilidade:**
  $$\text{Quantidade Disponível} = \text{Quantidade Vendida} - \sum \text{Devoluções Anteriores Ativas}$$
- Se a quantidade solicitada exceder a quantidade disponível, o comando lança exceção imediata (`InvalidOperationException: "Item ... exceeds available return quantity"`), impossibilitando devoluções em duplicidade ou excedentes.

#### 2.2. Concorrência e Bloqueio Pessimista (`FOR UPDATE`)
- Na criação (`CreateReturnCommandHandler`), quando suportado pelo banco PostgreSQL, o lock pessimista garante que duas solicitações simultâneas para o mesmo `SaleId` não causem condição de corrida (*race condition*).
- No processamento e cancelamento, valida-se concorrência otimista via carimbo de data/hora (`UpdatedAtUtc` / `Version`).

#### 2.3. Destinação de Estoque (`InventoryDisposition`)
Ao processar uma devolução em status `COMPLETED`, o sistema avalia a destinação de cada item retornado:

| Destinação (`InventoryDisposition`) | Comportamento Físico no Estoque | Justificativa Operacional |
| :--- | :--- | :--- |
| **`RESTOCK`** | Retorna ao saldo físico disponível para venda imediata (`PhysicalDelta = +Qtd`). | Produto em perfeitas condições com embalagem preservada. |
| **`QUARANTINE`** | Encaminha para saldo segregado de quarentena (`QuarantineDelta = +Qtd`). | Armações ou lentes que exigem conferência técnica de laboratório. |
| **`BLOCKED`** | Entra como bloqueado/avariado para processo de garantia ou descarte. | Produto com defeito evidente não comercializável. |
| **`NO_RETURN_TO_STOCK`** | Nenhuma movimentação física gerada (`PhysicalDelta = 0`). | Perda total descartada no cliente ou serviço intangível de montagem. |

#### 2.4. Integrações a Jusante (Side-Effects em `ProcessReturnCommand`)
Quando o processamento é concluído com sucesso:
- **`IStockMovementService.ApplyMovementAsync`:** Atualiza os lotes e armazéns da filial correspondente.
- **`ICommissionReversalService.ReverseForReturnAsync`:** Reverte proporcionalmente a comissão creditada ao vendedor na venda original.
- **`IGiftCardReversalService.ReverseForReturnAsync`:** Anula créditos ou saldo caso a venda tenha gerado vale.
- **`ISalesGoalAdjustmentService.AdjustForReturnAsync`:** Abate o valor restituído da meta da equipe de vendas da filial.
- **Idempotência:** A chave `Idempotency-Key` evita reprocessamento duplo de movimentações contábeis e físicas.

