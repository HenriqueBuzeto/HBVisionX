# Architecture Regression Rules

Este documento define as regras que previnem regressões arquiteturais e garantem que a qualidade conquistada seja mantida ao longo do tempo.

## Motivo

Daqui a 12-36 meses, o projeto terá:
- 200+ entidades
- 100+ controllers
- 500+ endpoints

A arquitetura não quebra porque foi mal desenhada. Ela quebra porque alguém começa a criar exceções aos padrões estabelecidos.

## Nunca Permitido

### Controller Layer
- ❌ Controller acessando DbContext diretamente
- ❌ Controller acessando Repository diretamente
- ❌ Controller contendo lógica de negócio
- ❌ Controller acessando ICurrentUser ou ICurrentTenant diretamente (usar apenas header X-Tenant-Id)
- ❌ Controller fazendo validações de negócio
- ❌ Controller retornando exceções sem tratamento
- ❌ Controller com mais de 50 linhas de código

### Handler Layer
- ❌ Handler usando HttpContext diretamente (usar ICurrentTenant/ICurrentUser)
- ❌ Handler acessando DbContext diretamente (usar Repository)
- ❌ Handler fazendo validações de UI (usar Validators)
- ❌ Handler sem logging
- ❌ Handler sem tratamento de erros
- ❌ Handler com mais de 100 linhas de código

### Repository Layer
- ❌ Repository sem filtro TenantId em todas as queries
- ❌ Repository com lógica de negócio
- ❌ Repository retornando registros soft deleted (DeletedAt != null)
- ❌ Repository acessando HttpContext
- ❌ Repository sem soft delete implementado
- ❌ Repository com queries complexas (mover para Query Handler)

### Application Layer
- ❌ Command/Query sem implementar interface correta
- ❌ Handler sem usar Result Pattern
- ❌ Validator sem FluentValidation
- ❌ DTO sem validação
- ❌ Command/Query com mais de 10 parâmetros

### Multi-Tenant
- ❌ Query sem filtro TenantId
- ❌ GetById retornando 403 para outro tenant (deve ser 404)
- ❌ Update/Delete permitindo operação em outro tenant
- ❌ Handler sem validar ICurrentTenant.IsAuthenticated
- ❌ Repository sem receber ICurrentTenant

### Security
- ❌ Endpoint sem autorização JWT
- ❌ Handler sem validar permissões quando necessário
- ❌ Retornar dados sensíveis sem autorização
- ❌ Expor TenantId em respostas de API

### Database
- ❌ Migration sem índices necessários
- ❌ Tabela sem TenantId (exceto tabelas de sistema)
- ❌ Coluna sem snake_case
- ❌ Exclusão física (DELETE FROM) ao invés de soft delete

## Permitido

### Fluxo de Chamadas
```
Controller → Dispatcher → Handler → Repository → DbContext
```

### Controller
- ✅ Controller → ICommandDispatcher
- ✅ Controller → IQueryDispatcher
- ✅ Controller → DTOs
- ✅ Controller → Status codes (200, 400, 401, 403, 404, 409)

### Handler
- ✅ Handler → ICurrentTenant
- ✅ Handler → ICurrentUser
- ✅ Handler → IUnitOfWork
- ✅ Handler → Repository
- ✅ Handler → Validator
- ✅ Handler → Logger
- ✅ Handler → Result<T>

### Repository
- ✅ Repository → DbContext
- ✅ Repository → ICurrentTenant
- ✅ Repository → LINQ queries
- ✅ Repository → Soft delete (DeletedAt)

### Application Layer
- ✅ Command → ICommand<TResult>
- ✅ Query → IQuery<TResult>
- ✅ Handler → ICommandHandler<TCommand, TResult>
- ✅ Handler → IQueryHandler<TQuery, TResult>
- ✅ Validator → IValidator<T>
- ✅ Result<T> → Success/Failure

## Bloqueadores de Merge

### PR não pode ser mergeado se:
- ❌ Não completou MODULE_MIGRATION_CHECKLIST.md
- ❌ Não tem ADR compatível para decisões arquiteturais
- ❌ Não tem validação multi-tenant
- ❌ Não usa Result Pattern
- ❌ Controller não usa dispatchers
- ❌ Repository não filtra TenantId
- ❌ Soft delete não implementado
- ❌ Logging não implementado
- ❌ Architecture Compliance Score < 7.0
- ❌ Build falha
- ❌ Testes de runtime falham
- ❌ **Código foi alterado mas checklist não foi atualizado** (Architecture Documentation Drift)
- ❌ **Código foi alterado mas dashboard não foi atualizado** (Architecture Documentation Drift)
- ❌ **Código foi alterado mas score não foi recalculado** (Architecture Documentation Drift)

### Code Review Obrigatório
- Todo novo módulo migrado
- Mudanças em padrões base (Dispatcher, Result, Repository)
- Mudanças em multi-tenancy
- Mudanças em segurança (JWT, RBAC)
- Mudanças em soft delete

## Regras de Exceção

### Quando uma exceção pode ser permitida:
1. Documentada em ADR específico
2. Aprovada por arquiteto técnico
3. Com justificativa clara do motivo
4. Com plano de mitigação
5. Com prazo definido para correção

### Processo de Exceção
1. Criar ADR-XXX descrevendo a exceção
2. Documentar motivo e impacto
3. Definir plano de mitigação
4. Aprovar por arquiteto técnico
5. Implementar com monitoramento
6. Revisar após 6 meses

## Exemplos de Exceções Aceitáveis

### Exceção: Módulo legado temporário
- **Motivo:** Módulo em processo de migração
- **ADR:** ADR-XXX-legacy-module-transition
- **Prazo:** 3 meses para migração completa

### Exceção: Endpoint de sistema
- **Motivo:** Endpoint administrativo sem multi-tenancy
- **ADR:** ADR-XXX-system-endpoints
- **Mitigação:** Documentado como exceção aprovada

## Ferramentas de Validação

### Static Analysis
- Regras de lint para detectar violações
- Scanner para verificar acesso a DbContext em Controllers
- Scanner para verificar Repository sem TenantId

### Runtime Validation
- Middleware para validar que Controllers usam dispatchers
- Middleware para validar que Repository filtra TenantId
- Middleware para validar que soft delete está ativo

### CI/CD
- Build falha se Architecture Compliance Score < 7.0
- Build falha se MODULE_MIGRATION_CHECKLIST.md não completado
- Build falha se ADRs compatíveis não criados

## Monitoramento

### Métricas
- Architecture Compliance Score médio por módulo
- Número de violações por mês
- Tempo médio para correção de violações
- Número de exceções aprovadas

### Alertas
- Score < 7.0 em novo módulo
- Aumento de violações em módulos existentes
- Exceções sem ADR documentado
- Merge sem checklist completado

## Referências
- ARCHITECTURE_COMPLIANCE_SCORE.md
- MODULE_MIGRATION_CHECKLIST.md
- CUSTOMERTAGS_PILOT_STATUS.md
- ADRs em docs/architecture/decisions/

## Data
29/05/2026
