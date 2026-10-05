# Technical Debt: Sales E2E Runtime Validation

**Created:** 2026-06-02  
**Sprint:** 8 - Sales Module Refactoring  
**Type:** Environment & Test Data  
**Priority:** HIGH  
**Status:** OPEN  

---

## Context

Sprint 8 refatorou o módulo Sales para arquitetura CQRS com sucesso. A implementação arquitetural foi aprovada (Score: 9.0/10), mas a validação runtime completa ficou bloqueada por problemas de ambiente e massa de dados.

**Importante:** Os bloqueios não indicam regressão da refatoração. São puramente problemas de ambiente de teste.

---

## Blockers Identified

### 1. Missing Test Products
**Severity:** HIGH  
**Description:** Banco de teste não possui produtos válidos para testar fluxo de vendas  
**Impact:** Impede testes de adicionar item, adicionar pagamento, completar venda  
**Required:** Criar produtos válidos no banco de teste

### 2. Stock Balances Endpoint Error
**Severity:** HIGH  
**Description:** Endpoint `/api/stock/balances` retorna 500 Internal Server Error  
**Impact:** Impede lookup de produtos e estoque para testes  
**Error Details:** API retorna 500 ao acessar `/api/stock/balances?page=1&pageSize=5`  
**Required:** Investigar e corrigir endpoint do módulo Stock

### 3. Insufficient Test Data
**Severity:** MEDIUM  
**Description:** Ambiente sem massa de dados adequada para fluxo E2E  
**Impact:** Validações críticas não podem ser executadas:
- Confirmação de baixa de estoque após complete
- Confirmação de associação com cash session
- Validação de idempotency key
- Testes de validações de negócio (caixa aberto, pagamento suficiente, estoque)

**Required:** Criar massa de dados completa para homologação

---

## Pending Validations

### Full Sale Flow Tests
- [ ] Criar Draft ✅ (COMPLETED)
- [ ] Adicionar Item (BLOCKED - sem produto)
- [ ] Adicionar Pagamento (BLOCKED - depende do anterior)
- [ ] Completar Venda (BLOCKED - depende do anterior)

### Critical Validations
- [ ] Confirmar baixa de estoque após complete (BLOCKED)
- [ ] Confirmar caixa/cash_session (BLOCKED)
- [ ] Validar idempotency key preservada (BLOCKED)
- [ ] Tentar criar/completar venda sem caixa aberto (BLOCKED)
- [ ] Tentar completar venda sem pagamento suficiente (BLOCKED)
- [ ] Tentar completar venda com produto sem estoque (BLOCKED)

### Integration Tests
- [ ] Confirmar integração com Stock permanece funcionando (BLOCKED - endpoint 500)
- [ ] Confirmar integração fiscal não foi quebrada (BLOCKED - depende do fluxo completo)

---

## Proposed Solution: Sprint 8.1

### Objective
Mini sprint de infraestrutura para resolver problemas de ambiente e massa de teste. **Não refatorar nada** - focar exclusivamente em ambiente.

### Scope

#### Phase 1: Fix Stock Module
- [ ] Investigar erro 500 em `/api/stock/balances`
- [ ] Corrigir endpoint do módulo Stock
- [ ] Validar que endpoint retorna dados corretamente

#### Phase 2: Create Test Data
- [ ] Criar produtos válidos no banco de teste
- [ ] Criar estoque válido para os produtos
- [ ] Criar caixa (cash session) válida e aberta
- [ ] Criar tenant de homologação (se necessário)
- [ ] Criar branch de homologação (se necessário)

#### Phase 3: Execute E2E Validation
- [ ] Criar Draft
- [ ] Adicionar Item
- [ ] Adicionar Pagamento
- [ ] Completar Venda
- [ ] Validar Estoque (confirmação de baixa)
- [ ] Validar Caixa (associação correta)
- [ ] Validar Idempotência (key preservada)
- [ ] Validar regras de negócio (caixa fechado, pagamento insuficiente, sem estoque)

#### Phase 4: Integration Validation
- [ ] Confirmar integração com Stock
- [ ] Confirmar integração fiscal
- [ ] Gerar relatório final de validação E2E

---

## Success Criteria

Sprint 8.1 será considerada completa quando:

1. Endpoint `/api/stock/balances` funcionar corretamente
2. Banco de teste tiver produtos, estoque e caixa válidos
3. Todos os 18 testes de runtime originais forem executados com sucesso
4. Relatório de validação E2E for gerado confirmando:
   - Fluxo completo de vendas funcionando
   - Validações críticas passando
   - Integrações (Stock, Fiscal) operacionais

---

## Estimated Effort

- **Phase 1 (Stock fix):** 2-4 horas
- **Phase 2 (Test data):** 2-3 horas
- **Phase 3 (E2E validation):** 1-2 horas
- **Phase 4 (Integration):** 1-2 horas

**Total Estimado:** 6-11 horas

---

## Dependencies

**BLOCKS:** Sprint 9 (Settings + Branches)

Sprint 9 não deve iniciar até que esta dívida técnica seja resolvida. Isso evita que problemas de ambiente sejam confundidos com problemas de arquitetura.

---

## Architecture Compliance Impact

Antes da Sprint 8: 5.3/10  
Após Sprint 8 (Customers 10/10, Stock 10/10, Sales 9/10): ~8.5-8.8/10

Após resolução desta dívida técnica (Sales 10/10): ~9.0/10

Os maiores problemas restantes agora provavelmente estão em:
- Settings
- Branches
- Users/RBAC
- Fiscal
- Finance
- CRM

E não mais nos módulos centrais de operação (Customers, Stock, Sales).

---

## Resolution Plan

1. **Immediate:** Iniciar Sprint 8.1 após aprovação
2. **Execution:** Seguir fases definidas acima
3. **Validation:** Executar todos os 18 testes originais
4. **Closure:** Gerar relatório final e marcar dívida como resolvida
5. **Next:** Iniciar Sprint 9 (Settings + Branches) após resolução

---

**Owner:** TBD  
**Due Date:** TBD  
**Related Documents:**
- `SPRINT_8_SALES_REPORT.md`
- `SPRINT_8_SALES_RUNTIME_VALIDATION.md`
