# SPRINT 3.0 - QA TEST PLAN

Este documento apresenta a estratégia de QA e os casos de testes divididos entre as Sprints 3.0A e 3.0B.

---

## Estratégia de QA: Sprint 3.0A (Cadastros Óticos e Receitas)

O foco da validação nesta fase é blindar as regras de domínio dos novos cadastros especializados e receitas, garantindo validações numéricas estritas no backend e isolamento multi-tenant.

### Casos de Testes Automatizados (xUnit / Integração - 3.0A)

#### Módulo: Catálogo Óptico e Produtos
1. **`CreateFrame_SavesAuditLogAndDatabaseRecord_WhenValid`**:
   - Cria um produto com `ProductType = "frame"`.
   - Salva a extensão correspondente em `frames` com ponte, aro, haste, etc.
   - Verifica se os logs de auditoria (`AuditEvent`) foram gerados.
2. **`CreateLens_CalculatesRefractiveIndexAndProperties_WhenValid`**:
   - Cria um produto com `ProductType = "lens"`.
   - Salva a extensão correspondente em `lenses` com tratamentos (antirreflexo, Blue Light, fotossensível, polarizada).

#### Módulo: Receitas Oftálmicas (Validações Numéricas)
3. **`CreatePrescription_Fails_WhenSphericalValueIsOutOfBound`**:
   - Tenta salvar uma receita com valor esférico maior que `+30.00` ou menor que `-30.00`.
   - Valida que o sistema impede a gravação com erro `400 BadRequest` ou exceção de domínio.
4. **`CreatePrescription_Fails_WhenAxisValueIsOutOfBound`**:
   - Tenta salvar eixo fora do intervalo `0` a `180`.
   - Garante que a validação barra o registro.
5. **`CreatePrescription_Fails_WhenDnpOrHeightAreOutOfBound`**:
   - Valida limites de DNP (20 a 45 mm) e Altura (5 a 45 mm).

#### Módulo: Ordens de Serviço (OS)
6. **`CreateOpticalWorkOrder_SavesItemsAndStatusHistory_InDraftState`**:
   - Cria uma OS básica no status `draft`, vinculando cliente, receita e itens (`OpticalWorkOrderItem`).
   - Verifica se o primeiro registro de `OpticalWorkOrderStatusHistory` foi gravado automaticamente.
7. **`WorkOrder_RequiresTenantIsolation`**:
   - Assegura que o Tenant B não consegue visualizar ou editar receitas e ordens de serviço geradas pelo Tenant A.

---

## Estratégia de QA: Sprint 3.0B (XML Simulado e Estoque Avançado)

*(Essa fase de testes será ativada e detalhada apenas no início do ciclo 3.0B)*
1. **`ImportSimulatedXmlInvoice_MatchesExistingProducts_AndIncrementsStock`**
2. **`ImportSimulatedXmlInvoice_CreatesNewProductsWithAutoSku`**
3. **`ImportSimulatedXmlInvoice_RecordsDiscrepancies`**
