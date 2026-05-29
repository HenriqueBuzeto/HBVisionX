# Module Migration Checklist

Este documento define o checklist obrigatório para migração de qualquer módulo para a Application Layer seguindo Clean Architecture.

## Regras
- Nenhum módulo pode ser marcado como migrado sem completar este checklist
- Cada item deve ser verificado e documentado
- Bugs encontrados devem ser corrigidos no padrão base (CustomerTags)

## Checklist Obrigatório

### 1. Domain Layer
- [ ] Entidade criada com interfaces IAuditable e ISoftDeletable
- [ ] Propriedades corretas (Id, TenantId, timestamps, etc.)
- [ ] Navigation properties configuradas

### 2. Infrastructure Layer
- [ ] Configuração EF Core criada (snake_case, índices, etc.)
- [ ] DbSet adicionado ao AppDbContext
- [ ] Repository criado com filtro TenantId em todas as queries
- [ ] Repository implementa soft delete (DeletedAt ao invés de Remove)

### 3. Application Layer - DTOs
- [ ] DTOs criados (Create, Update, List, etc.)
- [ ] DTOs seguem padrão de nomenclatura
- [ ] DTOs validam propriedades obrigatórias

### 4. Application Layer - Commands
- [ ] Commands criados (Create, Update, Delete)
- [ ] Commands implementam ICommand<TResult>
- [ ] Commands têm DTOs como payload

### 5. Application Layer - Queries
- [ ] Queries criadas (GetById, List, Search, etc.)
- [ ] Queries implementam IQuery<TResult>
- [ ] Queries suportam paginação quando necessário

### 6. Application Layer - Validators
- [ ] Validators FluentValidation criados
- [ ] Validators validam regras de negócio
- [ ] Validators retornam mensagens de erro claras

### 7. Application Layer - Handlers
- [ ] CommandHandlers criados
- [ ] QueryHandlers criados
- [ ] Handlers implementam interfaces corretas
- [ ] Handlers usam ICurrentTenant e ICurrentUser
- [ ] Handlers usam IUnitOfWork
- [ ] Handlers implementam logging com padrão (OperationName, TenantId, UserId, EntityId, ExecutionTime, Success/Failure)
- [ ] Handlers usam Result Pattern para sucesso/falha

### 8. API Layer - Controller
- [ ] Controller criado usando dispatchers
- [ ] Controller é fino (sem lógica de negócio)
- [ ] Controller usa ICommandDispatcher para commands
- [ ] Controller usa IQueryDispatcher para queries
- [ ] Controller não depende de HttpContext
- [ ] Controller retorna status codes corretos (200, 400, 401, 403, 404, 409)

### 9. Dependency Injection
- [ ] Repository registrado no DI
- [ ] Handlers registrados no DI
- [ ] Validators registrados no DI (AddValidatorsFromAssemblyContaining)
- [ ] Dispatchers registrados no DI
- [ ] ICurrentTenant e ICurrentUser registrados no DI
- [ ] IUnitOfWork registrado no DI

### 10. Database Migration
- [ ] Migration criada
- [ ] Migration aplicada no banco
- [ ] Migration testada

### 11. Build
- [ ] dotnet build bem-sucedido
- [ ] Sem warnings críticos
- [ ] Todas as referências de projeto corretas

### 12. Runtime Validation
- [ ] POST cria recurso com tenant correto
- [ ] GET lista apenas recursos do tenant atual
- [ ] GET by id retorna 404 para recurso de outro tenant
- [ ] PUT retorna 404 para recurso de outro tenant
- [ ] DELETE retorna 404 para recurso de outro tenant
- [ ] Nome duplicado retorna 409 (ConflictError)
- [ ] DTO inválido retorna 400 (ValidationError)
- [ ] Sem JWT retorna 401
- [ ] Token inválido retorna 401
- [ ] Sem permissão retorna 403
- [ ] Soft delete funciona (DeletedAt preenchido, registro persiste, não aparece em queries)
- [ ] Logs aparecem com informações corretas

### 13. Documentation
- [ ] Documentação atualizada com padrões usados
- [ ] Bugs encontrados documentados
- [ ] Correções aplicadas no padrão base (CustomerTags)
- [ ] Checklist reproduzível documentado

## Critérios de Aprovação
O módulo só pode ser marcado como migrado quando:
1. Todos os itens do checklist estão verificados
2. Build está aprovado
3. Runtime validation está aprovada
4. Documentação está atualizada
5. Bugs encontrados foram corrigidos no padrão base

## Exemplo de Uso
Ao migrar o módulo Profissões:
1. Seguir CUSTOMERTAGS_MIGRATION_REFERENCE.md como guia
2. Completar este checklist item por item
3. Documentar qualquer desvio do padrão
4. Corrigir bugs encontrados no padrão base (CustomerTags)
5. Só então marcar como migrado

## Referências
- CUSTOMERTAGS_MIGRATION_REFERENCE.md - Guia de migração
- CUSTOMERTAGS_PILOT_STATUS.md - Status do piloto
- APPLICATION_LAYER_STANDARD.md - Padrões da Application Layer
- ADR-001-clean-architecture.md - Clean Architecture
- ADR-002-application-layer.md - Application Layer
- ADR-003-multi-tenant-isolation.md - Tenant Isolation
- ADR-004-soft-delete-pattern.md - Soft Delete
- ADR-005-result-pattern.md - Result Pattern

## Data
29/05/2026
