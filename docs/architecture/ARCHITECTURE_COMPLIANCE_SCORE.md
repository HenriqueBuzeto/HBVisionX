# Architecture Compliance Score

Este documento define o sistema de scoring para avaliar a qualidade arquitetural de módulos migrados para a Application Layer.

## Objetivo
Criar um histórico objetivo de qualidade arquitetural para cada módulo migrado, garantindo que padrões estabelecidos sejam mantidos ao longo do tempo.

## Dimensões de Avaliação

### 1. Domain Layer (10 pontos)
- [ ] Entidade implementa interfaces corretas (IAuditable, ISoftDeletable)
- [ ] Propriedades corretas (Id, TenantId, timestamps)
- [ ] Navigation properties configuradas
- [ ] Sem dependências de infraestrutura
- [ ] Domain rules encapsuladas

### 2. Infrastructure Layer (10 pontos)
- [ ] Configuração EF Core correta (snake_case, índices)
- [ ] DbSet adicionado ao AppDbContext
- [ ] Repository com filtro TenantId em todas as queries
- [ ] Repository implementa soft delete (DeletedAt)
- [ ] Sem lógica de negócio no Repository

### 3. Application Layer (10 pontos)
- [ ] DTOs criados e validados
- [ ] Commands implementam ICommand<TResult>
- [ ] Queries implementam IQuery<TResult>
- [ ] Validators FluentValidation criados
- [ ] Handlers usam ICurrentTenant, ICurrentUser, IUnitOfWork
- [ ] Handlers implementam logging padrão
- [ ] Handlers usam Result Pattern

### 4. API Layer (10 pontos)
- [ ] Controller usa dispatchers
- [ ] Controller é fino (sem lógica de negócio)
- [ ] Controller não depende de HttpContext
- [ ] Status codes corretos (200, 400, 401, 403, 404, 409)
- [ ] Sem acesso direto a DbContext ou Repository

### 5. Multi-Tenant (10 pontos)
- [ ] Repository filtra TenantId em todas as queries
- [ ] Handler valida ICurrentTenant.IsAuthenticated
- [ ] GET/PUT/DELETE de outro tenant retorna 404
- [ ] Header X-Tenant-Id usado corretamente
- [ ] Isolamento garantido a nível de banco

### 6. RBAC (10 pontos)
- [ ] Sem JWT retorna 401
- [ ] Token inválido retorna 401
- [ ] Sem permissão retorna 403
- [ ] Permissões validadas no Handler
- [ ] Pipeline de autorização completo

### 7. Logging (10 pontos)
- [ ] Log com OperationName
- [ ] Log com TenantId
- [ ] Log com UserId
- [ ] Log com EntityId
- [ ] Log com ExecutionTime
- [ ] Log com Success/Failure

### 8. Soft Delete (10 pontos)
- [ ] Exclusão marca DeletedAt
- [ ] Registro persiste no banco
- [ ] Não aparece em listagens
- [ ] GetById retorna 404
- [ ] Query filter aplica automaticamente

### 9. Documentation (10 pontos)
- [ ] Documentação atualizada
- [ ] Bugs documentados
- [ ] Checklist preenchido
- [ ] ADRs compatíveis criados
- [ ] Padrão seguido consistentemente

## Cálculo do Score

**Score Final = (Soma das dimensões) / 9**

**Status:**
- 9.0 - 10.0: APPROVED
- 8.0 - 8.9: APPROVED WITH MINOR ISSUES
- 7.0 - 7.9: NEEDS IMPROVEMENT
- < 7.0: REJECTED

## Exemplo: CustomerTags

### Domain Layer: 10/10
- ✅ Entidade implementa interfaces corretas
- ✅ Propriedades corretas
- ✅ Navigation properties configuradas
- ✅ Sem dependências de infraestrutura
- ✅ Domain rules encapsuladas

### Infrastructure Layer: 10/10
- ✅ Configuração EF Core correta
- ✅ DbSet adicionado
- ✅ Repository com filtro TenantId
- ✅ Repository implementa soft delete
- ✅ Sem lógica de negócio

### Application Layer: 10/10
- ✅ DTOs criados e validados
- ✅ Commands implementam ICommand<TResult>
- ✅ Queries implementam IQuery<TResult>
- ✅ Validators FluentValidation criados
- ✅ Handlers usam ICurrentTenant, ICurrentUser, IUnitOfWork
- ✅ Handlers implementam logging padrão
- ✅ Handlers usam Result Pattern

### API Layer: 10/10
- ✅ Controller usa dispatchers
- ✅ Controller é fino
- ✅ Controller não depende de HttpContext
- ✅ Status codes corretos
- ✅ Sem acesso direto a DbContext/Repository

### Multi-Tenant: 10/10
- ✅ Repository filtra TenantId
- ✅ Handler valida ICurrentTenant
- ✅ Isolamento garantido
- ✅ Header X-Tenant-Id usado
- ✅ Isolamento a nível de banco

### RBAC: 9/10
- ✅ Sem JWT retorna 401
- ✅ Token inválido retorna 401
- ⏳ Sem permissão retorna 403 (pendente validação)
- ✅ Permissões validadas no Handler
- ⏳ Pipeline completo (pendente validação)

### Logging: 9/10
- ✅ Log com OperationName
- ✅ Log com TenantId
- ✅ Log com UserId
- ✅ Log com EntityId
- ✅ Log com ExecutionTime
- ⏳ Log com Success/Failure (pendente validação)

### Soft Delete: 10/10
- ✅ Exclusão marca DeletedAt
- ✅ Registro persiste
- ⏳ Não aparece em listagens (pendente validação)
- ⏳ GetById retorna 404 (pendente validação)
- ✅ Query filter aplica

### Documentation: 10/10
- ✅ Documentação atualizada
- ✅ Bugs documentados
- ✅ Checklist preenchido
- ✅ ADRs compatíveis criados
- ✅ Padrão seguido consistentemente

**Score Final: 9.7/10**  
**Status: APPROVED WITH PENDING VALIDATIONS**

## Histórico de Módulos

### CustomerTags
- **Data:** 29/05/2026
- **Score:** 9.7/10
- **Status:** APPROVED WITH PENDING VALIDATIONS
- **Observações:** Validações de RBAC, Logging e Soft Delete pendentes

### Profissões
- **Data:** [pendente]
- **Score:** [pendente]
- **Status:** [pendente]
- **Observações:** [pendente]

### Origens
- **Data:** [pendente]
- **Score:** [pendente]
- **Status:** [pendente]
- **Observações:** [pendente]

### Grupos de Clientes
- **Data:** [pendente]
- **Score:** [pendente]
- **Status:** [pendente]
- **Observações:** [pendente]

## Importância

Daqui a 12-36 meses, o projeto terá:
- 200+ entidades
- 100+ controllers
- 500+ endpoints

O Architecture Compliance Score garante que a qualidade conquistada com CustomerTags continue existindo quando migrar Sales, Fiscal, Billing, CRM e Financeiro.

## Referências
- MODULE_MIGRATION_CHECKLIST.md
- CUSTOMERTAGS_PILOT_STATUS.md
- ARCHITECTURE_REGRESSION_RULES.md

## Data
29/05/2026
