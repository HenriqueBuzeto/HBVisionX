# ADR-001: Clean Architecture

## Status
Accepted

## Contexto
O projeto OticaSaas estava crescendo com lógica de negócio misturada nos Controllers, dificultando testes, manutenção e evolução. A API estava se tornando um monólito acoplado com responsabilidades mistas.

## Decisão
Adotar Clean Architecture com separação clara de responsabilidades em camadas:
- **Domain:** Entidades e interfaces de domínio
- **Application:** Casos de uso, commands, queries, handlers
- **Infrastructure:** Implementações concretas (EF Core, repositórios)
- **API:** Controllers finos usando dispatchers

## Motivo
- Separar lógica de negócio de infraestrutura
- Facilitar testes unitários de handlers
- Permitir troca de implementações (ex: ORM)
- Organizar código de forma escalável
- Reduzir acoplamento entre componentes

## Consequências

### Positivas
- Controllers finos e focados apenas em HTTP
- Lógica de negócio isolada em handlers testáveis
- Independência de infraestrutura no Domain
- Facilidade de testes unitários
- Escalabilidade organizacional

### Negativas
- Curva de aprendizado inicial
- Mais arquivos e estrutura de diretórios
- Boilerplate adicional (commands, queries, handlers)
- Complexidade inicial maior

### Estrutura de Camadas
```
Domain/
├── Entities/
└── Interfaces/

Application/
├── Common/ (ICommand, IQuery, Result, etc.)
└── Modules/
    └── {ModuleName}/
        ├── Commands/
        ├── Queries/
        ├── Handlers/
        ├── Validators/
        └── DTOs/

Infrastructure/
├── Persistence/
│   ├── Configurations/
│   └── Repositories/
└── Services/

API/
└── Controllers/ (usando dispatchers)
```

## Exemplo de Implementação

### Command
```csharp
public record CreateCustomerTagCommand(CreateCustomerTagDto Payload) : ICommand<Result<Guid>>;
```

### Handler
```csharp
public class CreateCustomerTagCommandHandler : ICommandHandler<CreateCustomerTagCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateCustomerTagCommand command, CancellationToken cancellationToken)
    {
        // Lógica de negócio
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

## Data
29/05/2026

## Referências
- APPLICATION_LAYER_STANDARD.md - Padrões da Application Layer
- CUSTOMERTAGS_MIGRATION_REFERENCE.md - Exemplo de migração
