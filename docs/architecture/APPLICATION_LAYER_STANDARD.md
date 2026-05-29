# APPLICATION LAYER STANDARD

## Visão Geral

Este documento define o padrão oficial para a camada de Application do Otica SaaS, garantindo consistência em todos os módulos durante a refatoração para Clean Architecture Enterprise.

## Regras Fundamentais

### 1. API não pode conter regra de negócio nova
- Controllers devem apenas receber request, chamar Application e devolver response
- Nenhuma lógica de negócio deve ser adicionada na camada de API
- Controllers são thin, apenas orchestration de request/response

### 2. Application não pode depender da API
- Nada de HttpContext, ControllerBase, IActionResult, ClaimsPrincipal direto nos use cases
- Application deve ser agnosta ao framework web
- Interfaces como ICurrentUser e ICurrentTenant devem abstrair o contexto HTTP

### 3. Domain não pode depender de Infrastructure
- Entidades, enums e regras puras ficam no Domain
- EF Core, banco, providers e integrações ficam fora do Domain
- Domain deve ser puro, sem dependências externas

## Estrutura de Módulos

```
Application/Modules/{ModuleName}/
├── Commands/                      # Commands (write operations)
│   ├── Create{Entity}Command.cs
│   ├── Update{Entity}Command.cs
│   ├── Delete{Entity}Command.cs
│   └── [outros commands]
│
├── Queries/                       # Queries (read operations)
│   ├── Get{Entity}ByIdQuery.cs
│   ├── List{Entities}Query.cs
│   ├── Search{Entities}Query.cs
│   └── [outras queries]
│
├── DTOs/                          # Data Transfer Objects
│   ├── {Entity}Dto.cs
│   ├── Create{Entity}Dto.cs
│   ├── Update{Entity}Dto.cs
│   └── [outros DTOs]
│
├── Validators/                   # Validators (FluentValidation)
│   ├── Create{Entity}Validator.cs
│   ├── Update{Entity}Validator.cs
│   └── [outros validators]
│
├── Services/                      # Services específicos do módulo (se necessário)
│   └── [services do módulo]
│
└── Interfaces/                    # Interfaces específicas do módulo (se necessário)
    └── [interfaces do módulo]
```

## Nomenclatura de Commands

### Padrão de Nomes
- **Create**: `Create{Entity}Command`
- **Update**: `Update{Entity}Command`
- **Delete**: `Delete{Entity}Command`
- **Action**: `{Action}{Entity}Command` (ex: `ApproveDiscountCommand`)

### Estrutura de Command
```csharp
public record CreateCustomerTagCommand : ICommand<Result<Guid>>
{
    public required string Name { get; init; }
    public required string Color { get; init; }
    public required string? Description { get; init; }
}

public record UpdateCustomerTagCommand : ICommand<Result>
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required string Color { get; init; }
    public string? Description { get; init; }
}

public record DeleteCustomerTagCommand : ICommand<Result>
{
    public required Guid Id { get; init; }
}
```

## Nomenclatura de Queries

### Padrão de Nomes
- **Get by ID**: `Get{Entity}ByIdQuery`
- **List**: `List{Entities}Query`
- **Search**: `Search{Entities}Query`
- **Get by**: `Get{Entity}By{Property}Query`

### Estrutura de Query
```csharp
public record GetCustomerTagByIdQuery(Guid Id) : IQuery<Result<CustomerTagDto>>;

public record ListCustomerTagsQuery : IQuery<Result<PagedResult<CustomerTagDto>>>
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? Search { get; init; }
    public bool? ActiveOnly { get; init; }
}

public record SearchCustomerTagsQuery(string SearchTerm) : IQuery<Result<List<CustomerTagDto>>>;
```

## Retorno Padrão

### Result Pattern
Todos os comandos e queries devem retornar `Result<T>` ou `Result`.

```csharp
public class Result<T>
{
    public bool IsSuccess { get; private set; }
    public bool IsFailure => !IsSuccess;
    public T? Value { get; private set; }
    public string? Error { get; private set; }
    public List<string>? Errors { get; private set; }

    public static Result<T> Success(T value) => new() { IsSuccess = true, Value = value };
    public static Result<T> Failure(string error) => new() { IsSuccess = false, Error = error };
    public static Result<T> Failure(List<string> errors) => new() { IsSuccess = false, Errors = errors };
}

public class Result
{
    public bool IsSuccess { get; private set; }
    public bool IsFailure => !IsSuccess;
    public string? Error { get; private set; }
    public List<string>? Errors { get; private set; }

    public static Result Success() => new() { IsSuccess = true };
    public static Result Failure(string error) => new() { IsSuccess = false, Error = error };
    public static Result Failure(List<string> errors) => new() { IsSuccess = false, Errors = errors };
}
```

## Validação

### Usar FluentValidation
Todos os DTOs de entrada devem ter validators usando FluentValidation.

```csharp
public class CreateCustomerTagValidator : AbstractValidator<CreateCustomerTagCommand>
{
    public CreateCustomerTagValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Nome é obrigatório")
            .MaximumLength(100).WithMessage("Nome deve ter no máximo 100 caracteres");

        RuleFor(x => x.Color)
            .NotEmpty().WithMessage("Cor é obrigatória")
            .Matches(@"^#[0-9A-Fa-f]{6}$").WithMessage("Cor deve estar em formato hex (ex: #FF0000)");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Descrição deve ter no máximo 500 caracteres");
    }
}
```

### Validação no Handler
```csharp
public class CreateCustomerTagCommandHandler : ICommandHandler<CreateCustomerTagCommand, Result<Guid>>
{
    private readonly IValidator<CreateCustomerTagCommand> _validator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;

    public async Task<Result<Guid>> Handle(CreateCustomerTagCommand command, CancellationToken cancellationToken)
    {
        // Validar
        var validationResult = await _validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return Result<Guid>.Failure(validationResult.Errors.Select(e => e.ErrorMessage).ToList());
        }

        // Executar lógica
        // ...
    }
}
```

## Tratamento de Erros

### Tipos de Erros
- **ValidationError**: Erro de validação de input
- **NotFoundError**: Recurso não encontrado
- **ConflictError**: Conflito (ex: duplicidade)
- **BusinessRuleError**: Violação de regra de negócio
- **UnauthorizedError**: Sem permissão
- **ForbiddenError**: Acesso negado

### Mensagens de Erro
```csharp
public static class ErrorMessages
{
    public static class CustomerTag
    {
        public const string NotFound = "Tag não encontrada";
        public const string NameAlreadyExists = "Já existe uma tag com este nome";
        public const string CannotDeleteInUse = "Não é possível excluir tag em uso";
    }
}
```

## Paginação

### PagedResult Pattern
```csharp
public record PagedResult<T>
{
    public List<T> Items { get; init; } = [];
    public int TotalCount { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}
```

### Query com Paginação
```csharp
public record ListCustomerTagsQuery : IQuery<Result<PagedResult<CustomerTagDto>>>
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? Search { get; init; }
}
```

## Tenant Obrigatório

### ICurrentTenant Interface
```csharp
public interface ICurrentTenant
{
    Guid? TenantId { get; }
    bool IsAuthenticated { get; }
}
```

### Uso no Handler
```csharp
public class CreateCustomerTagCommandHandler : ICommandHandler<CreateCustomerTagCommand, Result<Guid>>
{
    private readonly ICurrentTenant _currentTenant;

    public async Task<Result<Guid>> Handle(CreateCustomerTagCommand command, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result<Guid>.Failure("Tenant não autenticado");
        }

        // Usar _currentTenant.TenantId em todas as queries
    }
}
```

## Auditoria

### IAuditable Interface
```csharp
public interface IAuditable
{
    Guid CreatedBy { get; set; }
    DateTime CreatedAt { get; set; }
    Guid? UpdatedBy { get; set; }
    DateTime? UpdatedAt { get; set; }
}
```

### ICurrentUser Interface
```csharp
public interface ICurrentUser
{
    Guid? UserId { get; }
    string? Email { get; }
    bool IsAuthenticated { get; }
}
```

### Uso no Handler
```csharp
public class CreateCustomerTagCommandHandler : ICommandHandler<CreateCustomerTagCommand, Result<Guid>>
{
    private readonly ICurrentUser _currentUser;

    public async Task<Result<Guid>> Handle(CreateCustomerTagCommand command, CancellationToken cancellationToken)
    {
        var tag = new CustomerTag
        {
            Id = Guid.NewGuid(),
            TenantId = _currentTenant.TenantId!.Value,
            Name = command.Name,
            Color = command.Color,
            Description = command.Description,
            CreatedBy = _currentUser.UserId!.Value,
            CreatedAt = DateTime.UtcNow
        };

        // ...
    }
}
```

## Soft Delete

### ISoftDelete Interface
```csharp
public interface ISoftDelete
{
    bool IsDeleted { get; set; }
    DateTime? DeletedAt { get; set; }
    Guid? DeletedBy { get; set; }
}
```

### Delete Command Pattern
```csharp
public class DeleteCustomerTagCommandHandler : ICommandHandler<DeleteCustomerTagCommand, Result>
{
    public async Task<Result> Handle(DeleteCustomerTagCommand command, CancellationToken cancellationToken)
    {
        var tag = await _repository.GetByIdAsync(command.Id, _currentTenant.TenantId!.Value, cancellationToken);
        if (tag is null)
        {
            return Result.Failure(ErrorMessages.CustomerTag.NotFound);
        }

        // Soft delete
        tag.IsDeleted = true;
        tag.DeletedAt = DateTime.UtcNow;
        tag.DeletedBy = _currentUser.UserId!.Value;

        await _repository.UpdateAsync(tag, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
```

### Queries Filtrando Soft Delete
```csharp
public class ListCustomerTagsQueryHandler : IQueryHandler<ListCustomerTagsQuery, Result<PagedResult<CustomerTagDto>>>
{
    public async Task<Result<PagedResult<CustomerTagDto>>> Handle(ListCustomerTagsQuery query, CancellationToken cancellationToken)
    {
        // Sempre filtrar IsDeleted = false nas queries
        var tags = await _repository.ListAsync(
            _currentTenant.TenantId!.Value,
            x => !x.IsDeleted,
            cancellationToken
        );
    }
}
```

## Dependency Injection

### Registro de Handlers
```csharp
// Program.cs
services.AddScoped<ICommandHandler<CreateCustomerTagCommand, Result<Guid>>, CreateCustomerTagCommandHandler>();
services.AddScoped<ICommandHandler<UpdateCustomerTagCommand, Result>, UpdateCustomerTagCommandHandler>();
services.AddScoped<ICommandHandler<DeleteCustomerTagCommand, Result>, DeleteCustomerTagCommandHandler>();
services.AddScoped<IQueryHandler<GetCustomerTagByIdQuery, Result<CustomerTagDto>>, GetCustomerTagByIdQueryHandler>();
services.AddScoped<IQueryHandler<ListCustomerTagsQuery, Result<PagedResult<CustomerTagDto>>>, ListCustomerTagsQueryHandler>();
```

### Registro de Validators
```csharp
// Program.cs
services.AddValidatorsFromAssemblyContaining<CreateCustomerTagValidator>();
```

### Registro de Services
```csharp
// Program.cs
services.AddScoped<ICustomerTagRepository, CustomerTagRepository>();
services.AddScoped<IUnitOfWork, UnitOfWork>();
services.AddScoped<ICurrentTenant, CurrentTenant>();
services.AddScoped<ICurrentUser, CurrentUser>();
```

## Logging

### ILogger Pattern
```csharp
public class CreateCustomerTagCommandHandler : ICommandHandler<CreateCustomerTagCommand, Result<Guid>>
{
    private readonly ILogger<CreateCustomerTagCommandHandler> _logger;

    public CreateCustomerTagCommandHandler(
        ILogger<CreateCustomerTagCommandHandler> logger,
        // ...
    )
    {
        _logger = logger;
    }

    public async Task<Result<Guid>> Handle(CreateCustomerTagCommand command, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Criando tag de cliente: {Name}", command.Name);

        try
        {
            // Lógica...

            _logger.LogInformation("Tag de cliente criada com sucesso: {Id}", tag.Id);
            return Result<Guid>.Success(tag.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao criar tag de cliente: {Name}", command.Name);
            return Result<Guid>.Failure("Erro ao criar tag de cliente");
        }
    }
}
```

## Controller Pattern

### Controller Simplificado
```csharp
[ApiController]
[Route("api/[controller]")]
[HasPermission("customer_tags.manage")]
public class CustomerTagsController : ControllerBase
{
    private readonly ICommandDispatcher _commandDispatcher;
    private readonly IQueryDispatcher _queryDispatcher;

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCustomerTagCommand command)
    {
        var result = await _commandDispatcher.DispatchAsync<CreateCustomerTagCommand, Result<Guid>>(command);
        
        if (result.IsFailure)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCustomerTagCommand command)
    {
        command = command with { Id = id };
        var result = await _commandDispatcher.DispatchAsync<UpdateCustomerTagCommand, Result>(command);
        
        if (result.IsFailure)
            return BadRequest(result.Error);

        return Ok();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var command = new DeleteCustomerTagCommand(id);
        var result = await _commandDispatcher.DispatchAsync<DeleteCustomerTagCommand, Result>(command);
        
        if (result.IsFailure)
            return BadRequest(result.Error);

        return Ok();
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var query = new GetCustomerTagByIdQuery(id);
        var result = await _queryDispatcher.DispatchAsync<GetCustomerTagByIdQuery, Result<CustomerTagDto>>(query);
        
        if (result.IsFailure)
            return NotFound(result.Error);

        return Ok(result.Value);
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] ListCustomerTagsQuery query)
    {
        var result = await _queryDispatcher.DispatchAsync<ListCustomerTagsQuery, Result<PagedResult<CustomerTagDto>>>(query);
        
        if (result.IsFailure)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }
}
```

## Exemplo Completo: CustomerTags

### Estrutura
```
Application/Modules/CustomerTags/
├── Commands/
│   ├── CreateCustomerTagCommand.cs
│   ├── UpdateCustomerTagCommand.cs
│   └── DeleteCustomerTagCommand.cs
├── Queries/
│   ├── GetCustomerTagByIdQuery.cs
│   └── ListCustomerTagsQuery.cs
├── DTOs/
│   └── CustomerTagDto.cs
├── Validators/
│   ├── CreateCustomerTagValidator.cs
│   └── UpdateCustomerTagValidator.cs
└── Handlers/
    ├── CreateCustomerTagCommandHandler.cs
    ├── UpdateCustomerTagCommandHandler.cs
    ├── DeleteCustomerTagCommandHandler.cs
    ├── GetCustomerTagByIdQueryHandler.cs
    └── ListCustomerTagsQueryHandler.cs
```

### Controller
```csharp
[ApiController]
[Route("api/customer-tags")]
[HasPermission("customer_tags.manage")]
public class CustomerTagsController : ControllerBase
{
    // Controller simplificado, apenas orchestration
}
```

## Checklist de Migração

Antes de considerar um módulo migrado:

- [ ] Todos os Commands seguem o padrão de nomenclatura
- [ ] Todas as Queries seguem o padrão de nomenclatura
- [ ] Todos os DTOs têm Validators
- [ ] Todos os handlers retornam Result<T> ou Result
- [ ] Tenant é validado em todos os handlers
- [ ] Auditoria (CreatedBy, CreatedAt) é aplicada
- [ ] Soft Delete é implementado corretamente
- [ ] Queries filtram IsDeleted = false
- [ ] Logging está implementado
- [ ] DI está configurada corretamente
- [ ] Controller está simplificado (thin)
- [ ] Tests estão migrados/atualizados
- [ ] Documentação está atualizada

## Referências

- Clean Architecture por Robert C. Martin
- MediatR Pattern
- Result Pattern
- FluentValidation
- CQRS Pattern
