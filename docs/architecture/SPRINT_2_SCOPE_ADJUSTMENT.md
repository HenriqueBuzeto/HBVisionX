# Sprint 2 - Ajuste de Escopo

**Data:** 01/06/2026
**Status:** ✅ ESCOPO AJUSTADO
**Motivo:** Módulos planejados não estão implementados

---

## Motivo da Alteração

A Sprint 2 foi planejada originalmente para refatorar o módulo Seguros seguindo o padrão arquitetural validado em Convenções. No entanto, ao mapear o estado atual do módulo Seguros, descobriu-se que:

- Seguros possui apenas: Domain Entity + EF Configuration + migrations
- Seguros não possui: Controller, Application layer (Commands, Queries, Handlers, Validators, DTOs), Repository, endpoints de API

Isso significa que Seguros é um módulo **não implementado** - apenas a estrutura de domínio existe. Refatorar Seguros seria equivalente a **implementar o módulo do zero**, o que viola a regra "não criar novas features" estabelecida para esta sprint.

---

## Evidência de que Seguros Não Está Implementado

### Busca por "Insurance" na API Layer
```bash
# Controllers
Resultado: Nenhum arquivo encontrado

# Application Layer
Resultado: Nenhum arquivo encontrado
```

### Busca por "insurances" (plural) na API Layer
```bash
# Controllers
Resultado: Nenhum arquivo encontrado
```

### O Que Existe
- `Insurance.cs` - Entidade de domínio (apenas Name, Contact, Address, Tags, Notes)
- `InsuranceConfiguration.cs` - Configuração do Entity Framework
- Migrações relacionadas a Insurance

### O Que NÃO Existe
- ❌ InsuranceController
- ❌ Application layer para Insurance (Commands, Queries, Handlers, Validators, DTOs)
- ❌ InsuranceRepository
- ❌ Endpoints de API para /api/insurances

---

## Módulos Alternativos Investigados

Para encontrar um módulo existente que pudesse ser refatorado, foram investigados:

### 1. Fornecedores (Supplier)
**Estado:** Não implementado
- Apenas entidade de domínio `Supplier.cs` existe
- Sem controller, sem Application layer, sem endpoints

### 2. Laboratórios (Laboratory)
**Estado:** Não implementado
- Apenas entidade de domínio `Laboratory.cs` existe
- Sem controller, sem Application layer, sem endpoints

### 3. Profissões (Professions)
**Estado:** ✅ Implementado
- ✅ ProfessionsController.cs existe
- ✅ Application layer completa:
  - Commands: CreateProfessionCommand, UpdateProfessionCommand, DeleteProfessionCommand
  - Queries: ListProfessionsQuery, GetProfessionByIdQuery
  - Handlers: CreateProfessionCommandHandler, UpdateProfessionCommandHandler, DeleteProfessionCommandHandler, ListProfessionsQueryHandler, GetProfessionByIdQueryHandler
  - Validators: CreateProfessionValidator, UpdateProfessionValidator
  - DTOs: CreateProfessionDto, UpdateProfessionDto, ProfessionDto

---

## Decisão Tomada

**Sprint 2 Ajustada:**

1. **Seguros:** Marcado como "módulo não implementado / backlog funcional"
   - Não será tratado nesta sprint
   - Futuramente deve ser implementado seguindo o padrão de Convenções

2. **Fornecedores:** Marcado como "módulo não implementado / backlog funcional"
   - Não será tratado nesta sprint
   - Futuramente deve ser implementado seguindo o padrão de Convenções

3. **Laboratórios:** Marcado como "módulo não implementado / backlog funcional"
   - Não será tratado nesta sprint
   - Futuramente deve ser implementado seguindo o padrão de Convenções

4. **Profissões:** Escolhido como novo alvo da Sprint 2
   - Módulo já está implementado
   - Pode ser refatorado seguindo o padrão de Convenções
   - Não requer criação de nova feature

---

## Novo Alvo da Sprint 2

**Módulo:** Profissões (Professions)

**Objetivo:** Replicar exatamente o padrão arquitetural validado em Convenções para o módulo Profissões.

**Regras Obrigatórias:**
- Não criar novas features
- Não alterar contrato dos endpoints
- Não quebrar JWT, tenant, soft delete, logs ou validações existentes
- Não refatorar outros módulos nesta sprint
- Usar Convenções como referência arquitetural principal
- Manter testes de build e runtime obrigatórios

**Padrão Alvo:**
```
Controller (Fino)
  ↓
Command/Query
  ↓
Handler/Application Service
  ↓
Validator
  ↓
Repository
  ↓
DbContext (Isolado)
```

---

## Resumo

**Princípio:** Não criar módulo novo agora. Primeiro corrigimos arquitetura do que já existe.

**Módulos Não Implementados (Backlog Funcional):**
- Seguros (Insurance)
- Fornecedores (Supplier)
- Laboratórios (Laboratory)

**Novo Alvo da Sprint 2:**
- Profissões (Professions) - módulo implementado, pronto para refatoração arquitetural

---

## Próximos Passos

1. Iniciar Sprint 2 com Profissões
2. Mapear estado atual do módulo Profissões
3. Comparar Profissões com Convenções
4. Refatorar Profissões incrementalmente
5. Rodar build
6. Testar endpoints
7. Gerar relatório final Sprint 2
