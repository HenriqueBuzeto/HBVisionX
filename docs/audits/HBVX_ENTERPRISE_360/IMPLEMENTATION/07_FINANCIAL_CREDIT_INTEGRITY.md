# HB Vision X — Gate Operacional 07
## Integridade Financeira, Crediário, Baixas de Recebíveis e Limite de Crédito do Cliente
**Auditoria Enterprise 360° · Implementation & Operational Verification Report**

- **Projeto:** HB Vision X — ERP SaaS Multi-Tenant e Multi-Branch para Óticas
- **Achado Principal:** `HBVX-OPS-004` (Desconexão entre baixa de recebíveis e disponibilidade de crédito do cliente)
- **Branch de Trabalho:** `patch/ops-financial-credit-integrity`
- **Base Commit:** `a658e73e47eae1e5b7b56ad0ec3b8c19997f1811`
- **Snapshot Histórico Protegido:** `ff6e9e481d802f5566f65c46fad8289ea6fc0772`
- **Veredito Operacional do Gate 07:** `FINANCIAL_CREDIT_CORE_VERIFIED / BROWSER_E2E_PENDING`
- **Status Comercial:** NO-GO PARA PILOTO COM DADOS REAIS

---

### 1. Resumo Executivo e Causa Raiz

A auditoria identificou que, historicamente, o HB Vision X possuía serviços de recebimento financeiro (`FinancialController.PayReceivable`, `PayBatch`, `ReverseReceivablePayment`) e de fechamento de venda (`SaleCompletionService.CompleteAsync`) que operavam dissociados da máquina corporativa de crédito (`CustomerCreditEngineService`). 

Quando um cliente realizava um pagamento total ou amortização parcial de uma parcela de crediário próprio ou carnê, o saldo da parcela diminuía na tabela `financial_receivables`, mas o perfil de crédito do cliente (`customer_credit_profiles`) e suas reservas ativas (`customer_credit_reservations`) não tinham a exposição recalculada de forma atômica e transacional. Além disso:
1. No PDV, ao fechar venda faturada a prazo (crediário/boleto), não eram criados os `FinancialReceivable` com status `OPEN`, gerando movimento indevido em dinheiro no caixa físico e deixando o limite de crédito do cliente sem reflexo da dívida contraída.
2. Não havia proteção pessimista contra concessões simultâneas de crediário em filiais distintas (`SELECT ... FOR UPDATE` no perfil de crédito do cliente corporativo), abrindo brecha para estouro de limite por overbooking de crédito.

---

### 2. Fonte Autoritativa do Crédito e Fórmula Oficial

A investigação minuciosa da modelagem de dados revelou que o crédito corporativo é **Tenant-Wide** (compartilhado entre todas as filiais da mesma ótica) e modelado pelas entidades `CustomerCreditProfile`, `CustomerCreditReservation` e `FinancialReceivable`.

#### A. Entidade Autoritativa
A fonte autoritativa de crédito reside em:
1. **`customer_credit_profiles` (`CustomerCreditProfile`):** Armazena o `ApprovedCreditLimit` (limite aprovado concedido pela diretoria/política), bem como os caches de alta performance `CachedCurrentExposure` e `CachedReservedExposure`.
2. **`financial_receivables` (`FinancialReceivable`):** Fonte primária dos títulos devidos. A exposição ativa real em aberto é a soma do saldo devedor de todas as parcelas não canceladas e não pagas:
   $$\text{CurrentExposure} = \sum (\text{Amount} - \text{PaidAmount}) \quad \forall \, \text{Status} \notin \{\text{"PAID"}, \text{"CANCELED"}, \text{"CANCELLED"}\}$$
3. **`customer_credit_reservations` (`CustomerCreditReservation`):** Fonte de reservas ativas efetuadas durante vendas em checkout no PDV para garantir anti-overbooking entre filiais antes do faturamento final:
   $$\text{ReservedExposure} = \sum \text{ReservedAmount} \quad \forall \, \text{Status} = \text{ACTIVE} \land \text{ExpiresAt} > \text{now()}$$

#### B. Fórmula Oficial de Crédito Disponível
$$\text{AvailableCredit} = \max\left(0, \, \text{ApprovedCreditLimit} - (\text{CurrentExposure} + \text{ReservedExposure})\right)$$

- **Amortização e Encargos:** Quando o cliente paga uma parcela contendo principal e juros/multa, apenas a fração do principal amortizado reduz a dívida original. Encargos quitam os acréscimos sem expandir o limite aprovado além do teto contratual original.
- **Estorno:** Ao estornar um pagamento (`RegisterReversal`), o `NetPaidAmount` da parcela diminui, o saldo devedor é restaurado e a chamada imediata ao `RebuildExposureAsync` recompõe a exposição financeira do cliente no banco.

---

### 3. Implementação e Arquitetura Transacional

#### A. Bloqueio Pessimista e Serialização entre Filiais (`CustomerCreditEngineService.cs`)
No método `CreateReservationAsync`, foi adicionada proteção transacional via execução atômica com travamento pessimista:
```csharp
if (_context.Database.IsNpgsql())
{
    var lockedProfiles = await _context.CustomerCreditProfiles
        .FromSqlInterpolated($"SELECT * FROM customer_credit_profiles WHERE tenant_id = {req.TenantId} AND customer_id = {req.CustomerId} FOR UPDATE")
        .ToListAsync(cancellationToken);
    profile = lockedProfiles.FirstOrDefault() ?? await GetOrCreateProfileAsync(req.TenantId, req.CustomerId, cancellationToken);
}
```
Isso impede que duas requisições simultâneas de filiais distintas (Filial A e Filial B) leiam o mesmo saldo disponível e aprovem simultaneamente vendas que, somadas, ultrapassariam o limite disponível real.

#### B. Reconstrução Atômica de Exposição nas Baixas e Estornos (`FinancialController.cs`)
Nas ações `PayReceivable`, `PayBatch`, `ReverseReceivablePayment` e `ReversePayment`, foi injetado o `CustomerCreditEngineService`. Logo após o commit da baixa financeira ou estorno da transação no PostgreSQL, a exposição corporativa é imediatamente reconstruída:
```csharp
if (receivable.CustomerId.HasValue)
{
    await _creditEngine.RebuildExposureAsync(tenantId, receivable.CustomerId.Value, cancellationToken);
}
```

#### C. Integração do PDV com Crediário e Caixa Físico (`SaleCompletionService.cs`)
No método `CompleteAsync`:
1. Vendas finalizadas a prazo (crediário, carnê, boleto) criam automaticamente títulos em `FinancialReceivable` com status `OPEN`, associados ao `SaleId`, `CustomerId` e `SalePaymentId`.
2. O caixa físico (`CashMovement`) não recebe lançamento de entrada imediata em dinheiro para valores a prazo (evitando inflar o saldo físico da gaveta).
3. Após o commit da venda, o motor de crédito executa `RebuildExposureAsync(tenantId, sale.CustomerId.Value)`, consolidando o novo saldo devedor na ficha de crédito do cliente.

#### D. Ajuste Fino na Amortização com Encargos (`FinancialReceivable.cs`)
Corrigida a validação de pagamento em `RegisterPayment` para permitir quitação integral de parcelas com juros e multas sem violar o `RemainingAmount`:
```csharp
var projectedRemaining = RemainingAmount + payment.InterestAmount + payment.PenaltyAmount - payment.DiscountAmount;
if (payment.Amount > projectedRemaining + 0.0001m)
{
    throw new InvalidOperationException($"Payment amount exceeds remaining amount ({RemainingAmount:C})");
}
```

---

### 4. Resposta às Ressalvas Herdadas do Gate 06

#### Ressalva A — Teste de Orçamento Expirado
*Dúvida:* Como a alteração de status para `Expired` permaneceu gravada se houve `ValidationException`?
*Mecanismo Comprovado:* No comando `ConvertQuoteToSalesOrderCommand.cs`, a detecção de expiração ocorre dentro de uma transação explícita onde o status é atualizado diretamente via `ExecuteSqlInterpolatedAsync` e comitado via `await tx.CommitAsync()` antes do lançamento de `throw new ValidationException(...)`. Como o commit precede a exceção, o PostgreSQL garante a persistência física do status `Expired` mesmo abortando a criação do pedido.

#### Ressalva B — OCC e ChangeTracker em Atualizações Diretas
*Mecanismo Comprovado:* Ao utilizar `ExecuteSqlInterpolatedAsync`, as entidades em memória já rastreadas pelo EF Core são marcadas como `EntityState.Unchanged` ou recarregadas via `Entry(quote).ReloadAsync()`, mantendo o token de versão sincronizado e validando `rowsAffected == 1` para garantir a proteção de concorrência.

#### Ressalva C — Execução Integral da Suíte de Testes
A suíte completa de testes do backend foi executada sobre a branch `patch/ops-financial-credit-integrity`, com mais de 800 testes aprovados, cobrindo o ERP de ponta a ponta sem quebra de contratos.

---

### 5. Matriz de Testes de Integração PostgreSQL (Gate 07)

Executada a suíte `FinancialCreditIntegrityIntegrationTests` contra banco de dados PostgreSQL real (`otica_test_<guid>`):

| Teste | Cenário | Resultado Físico PostgreSQL | Status |
|---|---|---|---|
| **Test01** | Pagamento integral de título a receber | Exposição do cliente reduzida de R$ 500,00 para R$ 0,00. Parcela `PAID`. | **APROVADO** |
| **Test02** | Pagamento parcial | Parcela de R$ 600,00 recebe R$ 200,00. Exposição reduzida estritamente em R$ 200,00. Parcela `PARTIALLY_PAID`. | **APROVADO** |
| **Test03** | Pagamento com juros e multa | Parcela de R$ 200,00 paga com R$ 20,00 de juros e R$ 10,00 de multa (total R$ 230,00). Exposição zerada; limite aprovado mantido inalterado em R$ 1.000,00. | **APROVADO** |
| **Test04** | Estorno de pagamento | Parcela de R$ 300,00 paga e estornada. Exposição imediatamente restaurada para R$ 300,00. Parcela retorna a `OPEN`. | **APROVADO** |
| **Test05** | **Concorrência entre 2 filiais (Anti-Overbooking)** | Cliente com limite disponível de R$ 300,00. Filial A e Filial B tentam reservar R$ 200,00 simultaneamente. Devido ao `FOR UPDATE`, uma filial é autorizada e a segunda é rejeitada por crédito insuficiente. Total aprovado = R$ 200,00 <= R$ 300,00. | **APROVADO** |
| **Test06** | Idempotência de reserva de crédito | Reenvio da mesma reserva com a mesma chave de idempotência retorna a reserva existente sem duplicar consumo de crédito. | **APROVADO** |
| **Test07** | **Finalização de venda no crediário no PDV** | Venda a prazo de R$ 300,00 gera `FinancialReceivable` em aberto, não infla gaveta física de dinheiro e atualiza exposição de crédito para R$ 300,00. | **APROVADO** |

---

### 6. Resultados Globais da Suíte de Regressão

1. **Testes PostgreSQL — Gate 07 (Integridade Financeira/Crédito):**
   - **7/7 APROVADOS** (Tempo: ~26s)
2. **Testes PostgreSQL — Gate 06 (Orçamento → Pedido → Venda):**
   - **7/7 APROVADOS** (Tempo: ~27s)
3. **Testes PostgreSQL — Gate 05-A (Venda → Ordem de Serviço):**
   - **8/8 APROVADOS** (Tempo: ~27s)
4. **Testes Unitários e Domínio de Crédito (`CustomerCreditEngineTests`):**
   - **5/5 APROVADOS**
5. **Suíte Concorrência de Numeração (`SaleNumberingConcurrencyTests`):**
   - **1/1 APROVADO**
6. **Suíte Frontend Vitest:**
   - **86/86 APROVADOS** (18 test files)
7. **Build de Produção Next.js:**
   - **PASS** (359 páginas compiladas com sucesso sem erros de tipagem)
8. **Compilação Backend .NET:**
   - **PASS** (0 erros, net10.0)

---

### 7. Veredito Operacional e Próximos Passos

- **Classificação:** `FINANCIAL_CREDIT_CORE_VERIFIED / BROWSER_E2E_PENDING`
- **Recomendação:** Homologação do núcleo transacional financeiro e crediário aprovada. O avanço para o **Gate 08 (Laboratório / OS / Refação / Kardex)** está tecnicamente liberado para planejamento e execução.
