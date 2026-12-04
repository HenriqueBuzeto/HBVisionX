# HBVisionX — Gate Global 04-C: Regras Comerciais, Elegibilidade e Progresso de Metas
## Módulo: Comercial / Metas de Vendedores

---

### 1. Fato Gerador e Elegibilidade do Progresso

O valor realizado (`RealizedAmount`) de uma meta é estritamente derivado de **eventos comerciais persistidos**:

1. **Venda Concluída (`SaleStatus == "COMPLETED"`):**
   - No momento da finalização da venda em `SaleCompletionService.cs`, dispara-se o comando `UpdateSalesGoalProgressCommand`.
   - O valor faturado líquido da venda (`sale.TotalAmount`) é creditado:
     $$\text{DeltaAmount} = +\text{TotalAmount}$$
   - A competência da venda (`YYYY-MM`) localiza automaticamente as metas ativas daquele período.
2. **Devolução Processada (`ReturnStatus == "COMPLETED"`):**
   - Ao processar a devolução em `ProcessReturnCommandHandler.cs` (Gate 04-A), o valor total restituído dos itens é estornado da meta:
     $$\text{DeltaAmount} = -\sum \text{RefundAmount}$$
   - O saldo realizado é decrementado sem jamais ficar negativo (`Math.Max(0, RealizedAmount + DeltaAmount)`).
3. **Cancelamento de Venda:**
   - Similarmente, o cancelamento integral em `CancelSaleCommandHandler.cs` emite o comando com valor negativo equivalente à venda cancelada.

---

### 2. Escopos de Metas Suportados pelo Domínio

O modelo suporta três granularidades operacionais:

| Nível de Meta | Configuração de Chaves | Finalidade Comercial |
| :--- | :--- | :--- |
| **Meta Individual de Vendedor** | `BranchId != null` e `SellerId != null` | Cota mensal de vendas atribuída a um vendedor específico da loja. |
| **Meta Global da Loja / Filial** | `BranchId != null` e `SellerId == null` | Alvo conjunto de faturamento de toda a equipe da filial. |
| **Meta Global da Rede / Tenant** | `BranchId == null` e `SellerId == null` | Alvo corporativo consolidado para toda a organização ótica. |

Quando uma venda de um vendedor da Loja A é concluída, o handler incrementa de forma transparente tanto a meta individual do vendedor quanto a meta conjunta da filial.

---

### 3. Fórmulas de Atingimento e Tratamento de Exceções

O percentual de atingimento da meta é calculado de forma determinística:

$$\text{AchievedPercentage} = \begin{cases} 
\left( \frac{\text{RealizedAmount}}{\text{TargetAmount}} \right) \times 100, & \text{se } \text{TargetAmount} > 0 \\
0, & \text{se } \text{TargetAmount} \le 0 
\end{cases}$$

- **Metas Superadas:** Não há teto artificial de corte. Se um vendedor com meta de R\$ 40.000,00 realizar R\$ 48.000,00, seu percentual é exibido como `120.0%` e o badge "Bateu meta" é ativado.
- **Divisão por Zero:** Metas com alvo zero retornam taxa `0.0%`, prevenindo exceções aritméticas.

---

### 4. Proteção Contra Dupla Contagem e Concorrência

1. **Idempotência Real:**
   - Cada chamada ao `UpdateSalesGoalProgressCommandHandler` requer uma `IdempotencyKey` única (ex: `GOAL_{sale.Id}` para vendas ou `GOAL_RET_{ret.Id}` para devoluções).
   - O handler valida a existência prévia da chave em `SalesGoalEventLogs`. Tentativas de reenvio de pacotes de rede ou reprocessamentos assíncronos não somam o valor novamente.
2. **Trilha Cronológica Imutável:**
   - A tabela `sales_goal_event_logs` grava o estado anterior (`PreviousRealized`), o novo estado (`NewRealized`), o motivo e a referência à venda ou devolução que gerou o impacto.

