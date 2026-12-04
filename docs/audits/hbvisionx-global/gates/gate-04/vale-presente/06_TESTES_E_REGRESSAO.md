# Testes e Regressão — Vales-Presente (Gate Global 04-E)

## 1. Testes Automatizados no Backend (.NET 10)

Foi criada a suíte de testes `GiftCardUnitAndFlowTests.cs` em `backend/tests/OticaSaas.Api.Tests/`, contendo 5 testes direcionados para validar as invariantes e fluxos críticos do domínio:

1. **`IssueGiftCard_CreatesCardAndInitialTransaction_WithIdempotency`:**
   - Valida que a emissão cria o cartão, gera o código seguro, gera o mascaramento correto, lança a transação `ISSUE` inicial e garante que chamadas repetidas com a mesma chave de idempotência não dupliquem registros.
2. **`RedeemGiftCard_PartialAndFull_PreventsNegativeBalanceAndEnforcesOCC`:**
   - Valida resgates parciais, rejeição rigorosa de tentativas de resgate com valor superior ao saldo disponível (`AvailableBalance`), esgotamento para status `DEPLETED` quando saldo zera e incremento do token de concorrência (`Version`).
3. **`ReverseGiftCard_ReversesRedemptionAtomically`:**
   - Valida a reversão atômica de resgates de venda (como executado pelo `ProcessReturnCommandHandler` em Trocas e Devoluções), restaurando o saldo e reativando cartões esgotados para status `ACTIVE`.
4. **`CancelGiftCard_ZeroesBalanceAndAppendsCancelTransaction`:**
   - Valida o cancelamento de cartão zerando o saldo disponível através de transação compensatória `CANCEL`, preservando o histórico auditável append-only.
5. **`GiftCardsApi_SummaryQuery_AggregatesAndIsolatesByTenant`:**
   - Valida que a consolidação de indicadores e listagem de vales é rigorosamente isolada por `TenantId`.

### Execução de Testes Direcionados (.NET 10)
```powershell
dotnet test backend/tests/OticaSaas.Api.Tests/ --filter "GiftCardUnitAndFlowTests"
```
**Resultado:** Aprovado! – Com falha: 0, Aprovado: 5, Ignorado: 0, Total: 5, Duração: 3 s.

### Execução Combinada de Regressão Global do Gate 04 (.NET 10)
Cobrindo Devoluções (04-A), Comissões (04-B), Metas (04-C), Convênios (04-D) e Vales-Presente (04-E):
```powershell
dotnet test backend/tests/OticaSaas.Api.Tests/ --filter "FullyQualifiedName~ReturnUnitAndFlowTests|FullyQualifiedName~CommissionUnitAndFlowTests|FullyQualifiedName~SalesGoalUnitAndFlowTests|FullyQualifiedName~CustomerAgreementUnitAndFlowTests|FullyQualifiedName~GiftCardUnitAndFlowTests"
```
**Resultado:** Aprovado! – Com falha: 0, Aprovado: 20, Ignorado: 0, Total: 20, Duração: 4 s.

---

## 2. Testes de Regressão Frontend

### 2.1 Verificação de Tipos TypeScript (`tsc --noEmit`)
```powershell
npm run typecheck
```
**Resultado:** Aprovado! 0 erros.

### 2.2 Suíte de Testes Unitários Vitest
```powershell
npm test -- --run
```
**Resultado:**
- Test Files: 21 passed (21)
- Tests: 107 passed (107)
- Duração: ~16 s
- 100% de estabilidade mantida nos fluxos de clientes, fiscal, estoque, ordens de serviço óticas e autenticação de tokens JWT.

