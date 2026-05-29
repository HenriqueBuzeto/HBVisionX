# ADR-002: Application Layer

## Status
Accepted

## Contexto
A Clean Architecture define uma camada de Application para casos de uso, mas não especifica exatamente como implementar. Precisávamos de um padrão consistente para commands, queries, handlers e dispatchers.

## Decisão
Adotar padrão CQRS simplificado com:
- **Commands:** Operações de escrita (Create, Update, Delete)
- **Queries:** Operações de leitura (GetById, List)
- **Handlers:** Lógica de negócio para commands/queries
- **Dispatchers:** Mediator para rotear commands/queries para handlers
- **Result Pattern:** Retornar sucesso/falha de forma consistente

## Motivo
- Separar operações de leitura e escrita (CQRS simplificado)
- Desacopolar controllers de handlers via dispatchers
- Padronizar retorno de operações com Result Pattern
- Facilitar testes unitários de handlers
- Permitir adicionar cross-cutting concerns (logging, validação) nos dispatchers

## Consequências

### Positivas
- Controllers finos e focados apenas em HTTP
- Handlers testáveis independentemente de HTTP
- Padrão consistente em toda aplicação
- Facilidade de adicionar middleware (logging, validação, autorização)
- Result Pattern padroniza tratamento de erros

### Negativas
- Boilerplate adicional (classes de command/query/handler)
- Curva de aprendizado para nova equipe
- Complexidade inicial maior
- Reflection em dispatchers (pequeno overhead)

### Contratos Base

#### Command
```csharp
public interface ICommand<TResult>
{
}

public interface ICommandHandler<TCommand, TResult> where TCommand : ICommand<TResult>
{
    Task<TResult> Handle(TCommand command, CancellationToken cancellationToken = default);
}
```

#### Query
```csharp
public interface IQuery<TResult>
{
}

public interface IQueryHandler<TQuery, TResult> where TQuery : IQuery<TResult>
{
    Task<TResult> Handle(TQuery query, CancellationToken cancellationToken = default);
}
```

#### Dispatchers
```csharp
public interface ICommandDispatcher
{
    Task<TResult> DispatchAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default) 
        where TCommand : ICommand<TResult>;
}

public interface IQueryDispatcher
{
    Task<TResult> DispatchAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default) 
        where TQuery : IQuery<TResult>;
}
```

## Exemplo de Implementação

### Command
```csharp
public record CreateCustomerTagCommand(CreateCustomerTagDto Payload) : ICommand<Result<Guid>>;
```

### Handler
```csharp
public class CreateCustomerTagCommandHandler(
    IValidator<CreateCustomerTagCommand> validator,
    ICurrentTenant currentTenant,
    CustomerTagRepository repository,
    IUnitOfWork unitOfWork,
    ILogger<CreateCustomerTagCommandHandler> logger) : ICommandHandler<CreateCustomerTagCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateCustomerTagCommand command, CancellationToken cancellationToken)
    {
        // Validação
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
            return Result.Failure<Guid>(validationResult.Errors.First().ErrorMessage);
        
        // Lógica de negócio
        // ...
        
        return Result.Success(entity.Id);
    }
}
```

### Controller
```csharp
[HttpPost]
public async Task<IActionResult> Create([FromBody] CreateCustomerTagDto dto)
{
    var command = new CreateCustomerTagCommand(dto);
    var result = await _commandDispatcher.DispatchAsync<CreateCustomerTagCommand, Result<Guid>>(command);
    
    if (result.IsFailure)
        return BadRequest(result.Error);

    return Ok(result.Value);
}
```

## DI Configuration
```csharp
builder.Services.AddScoped<ICommandDispatcher, CommandDispatcher>();
builder.Services.AddScoped<IQueryDispatcher, QueryDispatcher>();
builder.Services.AddScoped<ICommandHandler<CreateCustomerTagCommand, Result<Guid>>, CreateCustomerTagCommandHandler>();
```

## Data
29/05/2026

## Referências
- ADR-001-clean-architecture.md
- APPLICATION_LAYER_STANDARD.md
- CUSTOMERTAGS_MIGRATION_REFERENCE.md
