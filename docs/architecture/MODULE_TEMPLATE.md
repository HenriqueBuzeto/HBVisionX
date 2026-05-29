# Module Template

Este documento define o "molde oficial" de um módulo migrado para a Application Layer seguindo Clean Architecture.

## Estrutura de Arquivos

```
backend/src/
├── OticaSaas.Domain/
│   └── Entities/
│       └── {ModuleName}.cs
│
├── OticaSaas.Infrastructure/
│   └── Persistence/
│       ├── Configurations/
│       │   └── {ModuleName}Configuration.cs
│       └── Repositories/
│           └── {ModuleName}Repository.cs
│
├── OticaSaas.Application/
│   └── Modules/
│       └── {ModuleName}/
│           ├── DTOs/
│           │   ├── {ModuleName}Dto.cs
│           │   ├── Create{ModuleName}Dto.cs
│           │   └── Update{ModuleName}Dto.cs
│           ├── Commands/
│           │   ├── Create{ModuleName}Command.cs
│           │   ├── Update{ModuleName}Command.cs
│           │   └── Delete{ModuleName}Command.cs
│           ├── Queries/
│           │   ├── Get{ModuleName}ByIdQuery.cs
│           │   └── List{ModuleName}Query.cs
│           ├── Handlers/
│           │   ├── Create{ModuleName}CommandHandler.cs
│           │   ├── Update{ModuleName}CommandHandler.cs
│           │   ├── Delete{ModuleName}CommandHandler.cs
│           │   ├── Get{ModuleName}ByIdQueryHandler.cs
│           │   └── List{ModuleName}QueryHandler.cs
│           └── Validators/
│               ├── Create{ModuleName}Validator.cs
│               └── Update{ModuleName}Validator.cs
│
└── OticaSaas.Api/
    └── Controllers/
        └── {ModuleName}sController.cs
```

## Requisitos Obrigatórios

### 1. Domain Layer
- [ ] Entidade implementa `IAuditable` e `ISoftDeletable`
- [ ] Propriedades: Id, TenantId, CreatedAt, UpdatedAt, DeletedAt
- [ ] Propriedades específicas do domínio
- [ ] Navigation properties configuradas
- [ ] Sem dependências de infraestrutura

### 2. Infrastructure Layer
- [ ] Configuração EF Core com snake_case
- [ ] Índices configurados (tenant_id, unicidade, etc.)
- [ ] DbSet adicionado ao AppDbContext
- [ ] Repository recebe ICurrentTenant
- [ ] Repository filtra TenantId em todas as queries
- [ ] Repository implementa soft delete (DeletedAt ao invés de Remove)
- [ ] Repository sem lógica de negócio

### 3. Application Layer - DTOs
- [ ] {ModuleName}Dto.cs (para leitura)
- [ ] Create{ModuleName}Dto.cs (para criação)
- [ ] Update{ModuleName}Dto.cs (para atualização)
- [ ] DTOs validam propriedades obrigatórias
- [ ] DTOs usam records

### 4. Application Layer - Commands
- [ ] Create{ModuleName}Command.cs implementa ICommand<Result<Guid>>
- [ ] Update{ModuleName}Command.cs implementa ICommand<Result>
- [ ] Delete{ModuleName}Command.cs implementa ICommand<Result>
- [ ] Commands têm DTOs como payload

### 5. Application Layer - Queries
- [ ] Get{ModuleName}ByIdQuery.cs implementa IQuery<Result<{ModuleName}Dto>>
- [ ] List{ModuleName}Query.cs implementa IQuery<Result<PagedResult<{ModuleName}Dto>>>
- [ ] Queries suportam paginação
- [ ] Queries suportam filtros quando necessário

### 6. Application Layer - Validators
- [ ] Create{ModuleName}Validator.cs herda AbstractValidator<Create{ModuleName}Command>
- [ ] Update{ModuleName}Validator.cs herda AbstractValidator<Update{ModuleName}Command>
- [ ] Validators validam regras de negócio
- [ ] Validators retornam mensagens de erro claras em português

### 7. Application Layer - Handlers
- [ ] CommandHandlers implementam ICommandHandler<TCommand, TResult>
- [ ] QueryHandlers implementam IQueryHandler<TQuery, TResult>
- [ ] Handlers recebem IValidator, ICurrentTenant, ICurrentUser, Repository, IUnitOfWork, ILogger
- [ ] Handlers usam ICurrentTenant e ICurrentUser (não HttpContext)
- [ ] Handlers usam IUnitOfWork para transações
- [ ] Handlers implementam logging com padrão:
  - OperationName
  - TenantId
  - UserId
  - EntityId
  - ExecutionTime
  - Success/Failure
- [ ] Handlers usam Result Pattern para sucesso/falha
- [ ] Handlers sem mais de 100 linhas de código

### 8. API Layer - Controller
- [ ] Controller usa [ApiController] e [Route("api/{moduleName}s")]
- [ ] Controller recebe ICommandDispatcher e IQueryDispatcher
- [ ] Controller é fino (sem lógica de negócio)
- [ ] Controller usa dispatchers (não Repository ou DbContext)
- [ ] Controller não depende de HttpContext
- [ ] Controller retorna status codes corretos:
  - 200 para sucesso
  - 400 para ValidationError
  - 401 para Unauthorized
  - 403 para Forbidden
  - 404 para NotFound
  - 409 para Conflict
- [ ] Controller sem mais de 50 linhas de código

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

### 11. Required ADRs
- [ ] Se módulo introduz novo padrão → Criar ADR
- [ ] Se módulo usa padrão existente → Referenciar ADR existente
- [ ] ADRs compatíveis documentados

### 12. Required Checklist
- [ ] MODULE_MIGRATION_CHECKLIST.md completado
- [ ] Todos os itens verificados

### 13. Required Tests
- [ ] Build aprovado
- [ ] Runtime validation aprovada:
  - POST cria recurso com tenant correto
  - GET lista apenas recursos do tenant atual
  - GET by id retorna 404 para recurso de outro tenant
  - PUT retorna 404 para recurso de outro tenant
  - DELETE retorna 404 para recurso de outro tenant
  - Nome duplicado retorna 409
  - DTO inválido retorna 400
  - Sem JWT retorna 401
  - Token inválido retorna 401
  - Sem permissão retorna 403
  - Soft delete funciona
  - Logs aparecem com informações corretas

### 14. Required Score
- [ ] Architecture Compliance Score >= 9.0
- [ ] Status: APPROVED

## Exemplo: CustomerTags

### Domain
```csharp
public class CustomerTag : IAuditable, ISoftDeletable
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#000000";
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public int Order { get; set; } = 0;
    public Guid TenantId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}
```

### Repository
```csharp
public class CustomerTagRepository(AppDbContext dbContext, ICurrentTenant currentTenant)
{
    public async Task<CustomerTag?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.CustomerTags
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentTenant.TenantId && x.DeletedAt == null, cancellationToken);
    }
}
```

### Handler
```csharp
public class CreateCustomerTagCommandHandler(
    IValidator<CreateCustomerTagCommand> validator,
    ICurrentTenant currentTenant,
    ICurrentUser currentUser,
    CustomerTagRepository repository,
    IUnitOfWork unitOfWork,
    ILogger<CreateCustomerTagCommandHandler> logger) : ICommandHandler<CreateCustomerTagCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateCustomerTagCommand command, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        
        // Validar
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
            return Result.Failure<Guid>(validationResult.Errors.First().ErrorMessage);
        
        // Verificar tenant
        if (!currentTenant.IsAuthenticated)
            return Result.Failure<Guid>("Usuário não autenticado");
        
        // Criar entidade
        var entity = new CustomerTag { /* ... */ };
        repository.Add(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        
        stopwatch.Stop();
        logger.LogInformation("CreateCustomerTag - TenantId: {TenantId}, UserId: {UserId}, EntityId: {EntityId}, ExecutionTime: {ExecutionTime}ms, Success: true",
            currentTenant.TenantId, currentUser.UserId, entity.Id, stopwatch.ElapsedMilliseconds);
        
        return Result.Success(entity.Id);
    }
}
```

### Controller
```csharp
[ApiController]
[Route("api/customer-tags")]
public class CustomerTagsController : ControllerBase
{
    private readonly ICommandDispatcher _commandDispatcher;
    private readonly IQueryDispatcher _queryDispatcher;

    public CustomerTagsController(ICommandDispatcher commandDispatcher, IQueryDispatcher queryDispatcher)
    {
        _commandDispatcher = commandDispatcher;
        _queryDispatcher = queryDispatcher;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCustomerTagDto dto)
    {
        var command = new CreateCustomerTagCommand(dto);
        var result = await _commandDispatcher.DispatchAsync<CreateCustomerTagCommand, Result<Guid>>(command);
        
        if (result.IsFailure)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }
}
```

## Quando Usar Este Template

Use este template quando migrar qualquer módulo para a Application Layer. Não é necessário interpretar vários documentos - basta seguir este template.

## Referências
- CUSTOMERTAGS_MIGRATION_REFERENCE.md - Exemplo completo de migração
- MODULE_MIGRATION_CHECKLIST.md - Checklist detalhado
- ARCHITECTURE_COMPLIANCE_SCORE.md - Sistema de scoring
- ARCHITECTURE_REGRESSION_RULES.md - Regras de bloqueio
- ADRs em docs/architecture/decisions/

## Data
29/05/2026
