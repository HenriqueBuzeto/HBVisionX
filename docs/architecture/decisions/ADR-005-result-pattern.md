# ADR-005: Result Pattern

## Status
Accepted

## Contexto
Precisávamos de um padrão consistente para retornar sucesso/falha de operações sem usar exceções para fluxo de controle normal. Exceções deveriam ser reservadas para erros verdadeiramente excepcionais.

## Decisão
Adotar Result Pattern para encapsular sucesso/falha de operações com mensagens de erro claras e tipo-safe.

## Motivo
- Evitar uso de exceções para fluxo de controle normal
- Padronizar retorno de operações com sucesso/falha
- Facilitar tratamento de erros em handlers e controllers
- Type-safe (não perde tipo de retorno em caso de sucesso)
- Mensagens de erro claras e consistentes

## Consequências

### Positivas
- Tratamento de erros explícito e type-safe
- Sem exceções para fluxo normal
- Mensagens de erro claras e consistentes
- Facilita testes de casos de erro
- Composição de resultados possível

### Negativas
- Boilerplate adicional (wrapping de resultados)
- Curva de aprendizado inicial
- Necessário desembrulhar Result em cada operação

### Implementação

#### Result<T>
```csharp
public class Result<T>
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public T? Value { get; }
    public string? Error { get; }

    private Result(bool isSuccess, T? value, string? error)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
    }

    public static Result<T> Success(T value) => new Result<T>(true, value, null);
    public static Result<T> Failure(string error) => new Result<T>(false, default, error);
}
```

#### Result (sem tipo)
```csharp
public class Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public string? Error { get; }

    private Result(bool isSuccess, string? error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public static Result Success() => new Result(true, null);
    public static Result Failure(string error) => new Result(false, error);
}
```

### Exemplo de Uso

#### Handler
```csharp
public class CreateCustomerTagCommandHandler : ICommandHandler<CreateCustomerTagCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateCustomerTagCommand command, CancellationToken cancellationToken)
    {
        // Validação
        if (!currentTenant.IsAuthenticated)
            return Result.Failure<Guid>("Usuário não autenticado");
        
        // Verificar unicidade
        if (await repository.ExistsByNameAsync(command.Payload.Name, cancellationToken))
            return Result.Failure<Guid>("Tag com este nome já existe");
        
        // Criar entidade
        var entity = new CustomerTag { /* ... */ };
        repository.Add(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        
        return Result.Success(entity.Id);
    }
}
```

#### Controller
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

### Regras
- Exceções apenas para erros verdadeiramente excepcionais (ex: falha de banco de dados)
- Erros de validação e negócio devem retornar Result.Failure
- Mensagens de erro devem ser claras e em português
- Controllers devem verificar result.IsFailure antes de acessar result.Value

## Data
29/05/2026

## Referências
- ADR-002-application-layer.md
- CUSTOMERTAGS_MIGRATION_REFERENCE.md
