# CustomerTags - Referência de Migração para Clean Architecture

Este documento serve como referência para migrar outros módulos para a nova Clean Architecture implementada no projeto OticaSaas.

## Visão Geral

O módulo **CustomerTags** foi o primeiro piloto implementado seguindo a nova Clean Architecture com as camadas:
- **Domain**: Entidade e interfaces
- **Infrastructure**: Repositório e configurações EF Core
- **Application**: Commands, Queries, Handlers, Validators, DTOs, Dispatchers
- **API**: Controllers finos usando dispatchers

## Estrutura de Arquivos

```
backend/
├── src/
│   ├── OticaSaas.Domain/
│   │   └── Entities/
│   │       └── CustomerTag.cs
│   ├── OticaSaas.Infrastructure/
│   │   └── Persistence/
│   │       ├── Configurations/
│   │       │   └── CustomerTagConfiguration.cs
│   │       ├── AppDbContext.cs (modificado)
│   │       └── Repositories/
│   │           └── CustomerTagRepository.cs
│   ├── OticaSaas.Application/
│   │   ├── Common/
│   │   │   ├── ICommand.cs
│   │   │   ├── IQuery.cs
│   │   │   ├── ICommandHandler.cs
│   │   │   ├── IQueryHandler.cs
│   │   │   ├── ICommandDispatcher.cs
│   │   │   ├── IQueryDispatcher.cs
│   │   │   ├── CommandDispatcher.cs
│   │   │   ├── QueryDispatcher.cs
│   │   │   ├── IUnitOfWork.cs
│   │   │   ├── ICurrentTenant.cs
│   │   │   ├── ICurrentUser.cs
│   │   │   ├── Result.cs
│   │   │   └── PagedResult.cs
│   │   └── Modules/
│   │       ├── _Shared/
│   │       │   └── UnitOfWork.cs
│   │       └── CustomerTags/
│   │           ├── Commands/
│   │           │   ├── CreateCustomerTagCommand.cs
│   │           │   ├── UpdateCustomerTagCommand.cs
│   │           │   └── DeleteCustomerTagCommand.cs
│   │           ├── Queries/
│   │           │   ├── GetCustomerTagByIdQuery.cs
│   │           │   └── ListCustomerTagsQuery.cs
│   │           ├── Handlers/
│   │           │   ├── CreateCustomerTagCommandHandler.cs
│   │           │   ├── UpdateCustomerTagCommandHandler.cs
│   │           │   ├── DeleteCustomerTagCommandHandler.cs
│   │           │   ├── GetCustomerTagByIdQueryHandler.cs
│   │           │   └── ListCustomerTagsQueryHandler.cs
│   │           ├── Validators/
│   │           │   ├── CreateCustomerTagValidator.cs
│   │           │   └── UpdateCustomerTagValidator.cs
│   │           └── DTOs/
│   │               ├── CustomerTagDto.cs
│   │               ├── CreateCustomerTagDto.cs
│   │               └── UpdateCustomerTagDto.cs
│   └── OticaSaas.Api/
│       ├── Controllers/
│       │   └── CustomerTagsController.cs
│       ├── Common/
│       │   ├── CurrentTenant.cs
│       │   └── CurrentUser.cs
│       └── Program.cs (modificado)
```

## Passo a Passo da Migração

### 1. Domain Layer

**Criar entidade** (`CustomerTag.cs`):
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
    
    // Navigation properties
    public ICollection<Customer> Customers { get; set; } = [];
}
```

### 2. Infrastructure Layer

**Criar configuração EF Core** (`CustomerTagConfiguration.cs`):
```csharp
public class CustomerTagConfiguration : IEntityTypeConfiguration<CustomerTag>
{
    public void Configure(EntityTypeBuilder<CustomerTag> builder)
    {
        builder.ToTable("customer_tags");
        
        builder.HasKey(x => x.Id);
        
        builder.Property(x => x.Name)
            .HasMaxLength(100)
            .IsRequired();
            
        builder.Property(x => x.Color)
            .HasMaxLength(7)
            .IsRequired();
            
        builder.Property(x => x.Description)
            .HasMaxLength(500);
            
        builder.HasIndex(x => x.TenantId);
        builder.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
        
        // Navigation properties
        builder.HasMany(x => x.Customers)
            .WithMany(x => x.Tags)
            .UsingEntity<Dictionary<string, object>>(
                "customer_tag_links",
                j => j.HasOne<Customer>().WithMany().OnDelete(DeleteBehavior.Cascade),
                j => j.HasOne<CustomerTag>().WithMany().OnDelete(DeleteBehavior.Cascade));
    }
}
```

**Adicionar DbSet no AppDbContext**:
```csharp
public DbSet<CustomerTag> CustomerTags { get; set; }
```

**Criar repositório** (`CustomerTagRepository.cs`):
```csharp
public class CustomerTagRepository(AppDbContext dbContext, ICurrentTenant currentTenant)
{
    public async Task<CustomerTag?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.CustomerTags
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentTenant.TenantId && x.DeletedAt == null, cancellationToken);
    }
    
    public async Task<List<CustomerTag>> ListAsync(string? search = null, bool? activeOnly = null, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var query = dbContext.CustomerTags
            .AsNoTracking()
            .Where(x => x.TenantId == currentTenant.TenantId && x.DeletedAt == null);
            
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(x => x.Name.Contains(search));
            
        if (activeOnly.HasValue)
            query = query.Where(x => x.IsActive == activeOnly.Value);
            
        return await query
            .OrderBy(x => x.Order)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }
    
    public async Task<int> CountAsync(string? search = null, bool? activeOnly = null, CancellationToken cancellationToken = default)
    {
        var query = dbContext.CustomerTags
            .Where(x => x.TenantId == currentTenant.TenantId && x.DeletedAt == null);
            
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(x => x.Name.Contains(search));
            
        if (activeOnly.HasValue)
            query = query.Where(x => x.IsActive == activeOnly.Value);
            
        return await query.CountAsync(cancellationToken);
    }
    
    public async Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        return await dbContext.CustomerTags
            .AnyAsync(x => x.TenantId == currentTenant.TenantId && x.Name == name && x.DeletedAt == null, cancellationToken);
    }
    
    public void Add(CustomerTag entity)
    {
        dbContext.CustomerTags.Add(entity);
    }
    
    public void Update(CustomerTag entity)
    {
        dbContext.CustomerTags.Update(entity);
    }
    
    public void Delete(CustomerTag entity)
    {
        dbContext.CustomerTags.Update(entity);
    }
}
```

### 3. Application Layer

**Criar contratos base** (`Common/`):
- `ICommand.cs`, `IQuery.cs`
- `ICommandHandler.cs`, `IQueryHandler.cs`
- `ICommandDispatcher.cs`, `IQueryDispatcher.cs`
- `CommandDispatcher.cs`, `QueryDispatcher.cs`
- `IUnitOfWork.cs`, `UnitOfWork.cs`
- `ICurrentTenant.cs`, `ICurrentUser.cs`
- `Result.cs`, `PagedResult.cs`

**Criar DTOs** (`Modules/CustomerTags/DTOs/`):
```csharp
// CustomerTagDto.cs
public record CustomerTagDto(
    Guid Id,
    string Name,
    string Color,
    string? Description,
    bool IsActive,
    int Order,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);

// CreateCustomerTagDto.cs
public record CreateCustomerTagDto(
    string Name,
    string Color,
    string? Description = null,
    bool IsActive = true,
    int Order = 0);

// UpdateCustomerTagDto.cs
public record UpdateCustomerTagDto(
    string Name,
    string Color,
    string? Description = null,
    bool? IsActive = null,
    int? Order = null);
```

**Criar Commands** (`Modules/CustomerTags/Commands/`):
```csharp
// CreateCustomerTagCommand.cs
public record CreateCustomerTagCommand(CreateCustomerTagDto Payload) : ICommand<Result<Guid>>;

// UpdateCustomerTagCommand.cs
public record UpdateCustomerTagCommand(Guid Id, UpdateCustomerTagDto Payload) : ICommand<Result>;

// DeleteCustomerTagCommand.cs
public record DeleteCustomerTagCommand(Guid Id) : ICommand<Result>;
```

**Criar Queries** (`Modules/CustomerTags/Queries/`):
```csharp
// GetCustomerTagByIdQuery.cs
public record GetCustomerTagByIdQuery(Guid Id) : IQuery<Result<CustomerTagDto>>;

// ListCustomerTagsQuery.cs
public record ListCustomerTagsQuery(
    int Page = 1,
    int PageSize = 20,
    string? Search = null,
    bool? ActiveOnly = null) : IQuery<Result<PagedResult<CustomerTagDto>>>;
```

**Criar Validators** (`Modules/CustomerTags/Validators/`):
```csharp
// CreateCustomerTagValidator.cs
public class CreateCustomerTagValidator : AbstractValidator<CreateCustomerTagCommand>
{
    public CreateCustomerTagValidator()
    {
        RuleFor(x => x.Payload.Name)
            .NotEmpty().WithMessage("Nome é obrigatório")
            .MaximumLength(100).WithMessage("Nome deve ter no máximo 100 caracteres");
            
        RuleFor(x => x.Payload.Color)
            .NotEmpty().WithMessage("Cor é obrigatória")
            .Matches("^#[0-9A-Fa-f]{6}$").WithMessage("Cor deve estar em formato hex (ex: #FF0000)");
            
        RuleFor(x => x.Payload.Description)
            .MaximumLength(500).WithMessage("Descrição deve ter no máximo 500 caracteres");
    }
}
```

**Criar Handlers** (`Modules/CustomerTags/Handlers/`):
```csharp
// CreateCustomerTagCommandHandler.cs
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
        // Validar
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
            return Result.Failure<Guid>(validationResult.Errors.First().ErrorMessage);
            
        // Verificar tenant
        if (!currentTenant.IsAuthenticated)
            return Result.Failure<Guid>("Usuário não autenticado");
            
        // Verificar usuário
        if (!currentUser.IsAuthenticated)
            return Result.Failure<Guid>("Usuário não autenticado");
            
        // Verificar unicidade
        if (await repository.ExistsByNameAsync(command.Payload.Name, cancellationToken))
            return Result.Failure<Guid>("Tag com este nome já existe");
            
        // Criar entidade
        var entity = new CustomerTag
        {
            Id = Guid.NewGuid(),
            Name = command.Payload.Name,
            Color = command.Payload.Color,
            Description = command.Payload.Description,
            IsActive = command.Payload.IsActive,
            Order = command.Payload.Order,
            TenantId = currentTenant.TenantId,
            CreatedAt = DateTimeOffset.UtcNow
        };
        
        repository.Add(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        
        logger.LogInformation("CustomerTag criada: {Id} - {Name}", entity.Id, entity.Name);
        
        return Result.Success(entity.Id);
    }
}
```

### 4. API Layer

**Criar CurrentTenant** (`Common/CurrentTenant.cs`):
```csharp
public class CurrentTenant(IHttpContextAccessor httpContextAccessor) : ICurrentTenant
{
    public Guid TenantId => Guid.TryParse(httpContextAccessor.HttpContext?.Request.Headers["X-Tenant-Id"], out var id) ? id : Guid.Empty;
    public bool IsAuthenticated => TenantId != Guid.Empty;
}
```

**Criar CurrentUser** (`Common/CurrentUser.cs`):
```csharp
public class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid UserId => Guid.TryParse(httpContextAccessor.HttpContext?.User.FindFirst("sub")?.Value, out var id) ? id : Guid.Empty;
    public string? Email => httpContextAccessor.HttpContext?.User.FindFirst("email")?.Value;
    public bool IsAuthenticated => UserId != Guid.Empty;
}
```

**Criar Controller** (`Controllers/CustomerTagsController.cs`):
```csharp
[ApiController]
[Route("api/customer-tags")]
public class CustomerTagsController : ControllerBase
{
    private readonly ICommandDispatcher _commandDispatcher;
    private readonly IQueryDispatcher _queryDispatcher;

    public CustomerTagsController(
        ICommandDispatcher commandDispatcher,
        IQueryDispatcher queryDispatcher)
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

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var query = new GetCustomerTagByIdQuery(id);
        var result = await _queryDispatcher.DispatchAsync<GetCustomerTagByIdQuery, Result<CustomerTagDto>>(query);
        
        if (result.IsFailure)
            return NotFound(result.Error);

        return Ok(result.Value);
    }
}
```

**Configurar DI no Program.cs**:
```csharp
// Application Layer DI
builder.Services.AddScoped<ICurrentTenant, CurrentTenant>();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<ICommandDispatcher, CommandDispatcher>();
builder.Services.AddScoped<IQueryDispatcher, QueryDispatcher>();
builder.Services.AddScoped<CustomerTagRepository>();

// FluentValidation
builder.Services.AddValidatorsFromAssemblyContaining<CreateCustomerTagValidator>(ServiceLifetime.Scoped);

// CustomerTags Handlers
builder.Services.AddScoped<ICommandHandler<CreateCustomerTagCommand, Result<Guid>>, CreateCustomerTagCommandHandler>();
builder.Services.AddScoped<ICommandHandler<UpdateCustomerTagCommand, Result>, UpdateCustomerTagCommandHandler>();
builder.Services.AddScoped<ICommandHandler<DeleteCustomerTagCommand, Result>, DeleteCustomerTagCommandHandler>();
builder.Services.AddScoped<IQueryHandler<GetCustomerTagByIdQuery, Result<CustomerTagDto>>, GetCustomerTagByIdQueryHandler>();
builder.Services.AddScoped<IQueryHandler<ListCustomerTagsQuery, Result<PagedResult<CustomerTagDto>>>, ListCustomerTagsQueryHandler>();
```

## Padrões e Regras

### Multi-tenancy
- Todas as queries devem filtrar por `TenantId`
- Use `ICurrentTenant` para obter o tenant atual
- Repositórios devem aplicar filtro automaticamente

### Validação
- Use FluentValidation para validação de DTOs
- Validação deve ser feita no Handler antes da lógica de negócio
- Retorne `Result.Failure<T>(errorMessage)` em caso de erro

### Auditoria
- Entidades devem implementar `IAuditable` e `ISoftDeletable`
- Handlers devem definir `CreatedAt`, `UpdatedAt`, `DeletedAt`
- Soft delete: marque `DeletedAt` ao invés de remover o registro

### Result Pattern
- Use `Result<T>` para retornar sucesso/falha
- `Result.Success(value)` para sucesso
- `Result.Failure<T>(errorMessage)` para falha

### Controllers Finos
- Controllers devem ser finos, apenas chamando dispatchers
- Lógica de negócio fica nos Handlers
- Use `ICommandDispatcher` para commands
- Use `IQueryDispatcher` para queries

## Migration

Após criar a entidade e configuração EF Core:
```bash
cd backend/src/OticaSaas.Infrastructure
dotnet ef migrations add AddCustomerTags
dotnet ef database update
```

## Testes

Para testar manualmente os endpoints:
1. Faça login para obter token JWT
2. Use o header `X-Tenant-Id` para multi-tenancy
3. Use o header `Authorization: Bearer <token>` para autenticação

Exemplo:
```bash
curl -X POST "http://localhost:7000/api/customer-tags" \
  -H "Content-Type: application/json" \
  -H "X-Tenant-Id: 22222222-2222-2222-2222-222222222222" \
  -H "Authorization: Bearer <token>" \
  -d '{"name": "VIP", "color": "#FF0000", "description": "Cliente VIP"}'
```

## Checklist de Migração

- [ ] Criar entidade no Domain
- [ ] Criar configuração EF Core
- [ ] Adicionar DbSet no AppDbContext
- [ ] Criar repositório no Infrastructure
- [ ] Criar DTOs (Create, Update, List)
- [ ] Criar Commands (Create, Update, Delete)
- [ ] Criar Queries (GetById, List)
- [ ] Criar Validators FluentValidation
- [ ] Criar Handlers (CommandHandlers e QueryHandlers)
- [ ] Criar Controller usando dispatchers
- [ ] Configurar DI no Program.cs
- [ ] Criar migration
- [ ] Aplicar migration
- [ ] Testar endpoints manualmente
- [ ] Validar build `dotnet build`

## Próximos Passos

Use este documento como referência para migrar outros módulos como:
- Products
- Customers
- Sales
- Etc.

Siga a mesma estrutura e padrões estabelecidos no CustomerTags.
