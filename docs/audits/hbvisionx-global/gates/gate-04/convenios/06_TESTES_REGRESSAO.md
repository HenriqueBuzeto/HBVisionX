# Testes e Regressão — Convênios Comerciais (Gate Global 04-D)

## 1. Testes Automatizados no Backend (.NET 10)

Foi criada a suíte de testes unitários e de integração `CustomerAgreementUnitAndFlowTests.cs` em `backend/tests/OticaSaas.Api.Tests/`, contendo 4 cenários essenciais:

1. **`CustomerAgreementsController_List_IsolatesByTenant`:**
   - Valida que convênios cadastrados em tenants distintos nunca são expostos entre si.
2. **`CustomerAgreementsController_CommercialSummary_ComputesKpisAccurately`:**
   - Valida o cálculo dos 4 KPIs operacionais (total de convênios, beneficiários vinculados, descontos aplicados em vendas e status vigente).
3. **`CustomerAgreementsController_CheckEligibility_ReturnsOnlyValidAgreements`:**
   - Valida que convênios expirados ou inativos são devidamente descartados na checagem de elegibilidade para vendas no PDV.
4. **`CustomerAgreementLinksController_LinkCustomer_EnforcesSinglePrimary`:**
   - Valida que ao cadastrar um novo convênio como principal (`IsPrimary = true`), os vínculos anteriores do mesmo cliente são automaticamente desmarcados.

### Execução de Testes Direcionados (.NET 10)
```powershell
dotnet test backend/tests/OticaSaas.Api.Tests/ --filter "CustomerAgreementUnitAndFlowTests"
```
**Resultado:** Aprovado! – Com falha: 0, Aprovado: 4, Ignorado: 0, Total: 4, Duração: 3 s.

### Execução Combinada de Regressão do Gate 04 (.NET 10)
Cobrindo Devoluções (Gate 04-A), Comissões (Gate 04-B), Metas (Gate 04-C) e Convênios (Gate 04-D):
```powershell
dotnet test backend/tests/OticaSaas.Api.Tests/ --filter "FullyQualifiedName~ReturnUnitAndFlowTests|FullyQualifiedName~CommissionUnitAndFlowTests|FullyQualifiedName~SalesGoalUnitAndFlowTests|FullyQualifiedName~CustomerAgreementUnitAndFlowTests"
```
**Resultado:** Aprovado! – Com falha: 0, Aprovado: 15, Ignorado: 0, Total: 15, Duração: 4 s.

---

## 2. Testes de Regressão do Frontend

### 2.1 Verificação de Tipos TypeScript (`tsc --noEmit`)
```powershell
npm run typecheck
```
**Resultado:** Aprovado! 0 erros encontrados.

### 2.2 Suíte de Testes Unitários Vitest
```powershell
npm test -- --run
```
**Resultado:**
- Test Files: 21 passed (21)
- Tests: 107 passed (107)
- Duração: ~16s
- Regressão: 100% íntegra, sem quebras em módulos fiscais, estoque, sessões JWT ou ordens de serviço óticas.

