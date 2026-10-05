# Branches Architecture Assessment

**Created:** 2026-06-02  
**Sprint:** 9B - Branches Refactoring  
**Type:** Architecture Assessment  
**Status:** READY FOR REFACTORING  

---

## Objective

Refatorar os módulos relacionados a Branches seguindo o padrão validado em Settings, Customers, Stock e Sales (CQRS), sem alterar comportamento funcional.

---

## Escopo

### Incluído ✅
- SettingsBranchesController - GET /settings/branches, GET /settings/branches/{id}
- BranchesController - GET /branches, GET /branches/{id}, POST /branches, PUT /branches/{id}, DELETE /branches/{id}
- SettingsEffectiveController - GET /settings/effective, PUT /settings/effective/{branchId}/set-primary

### Excluído ❌
- Users/RBAC
- Sales
- Stock
- Customers
- Fiscal emissão
- Finance
- CRM
- Billing

---

## Controllers Envolvidos

### 1. SettingsBranchesController

**Localização:** `src/OticaSaas.Api/Controllers/SettingsBranchesController.cs`

**Endpoints:**
- `GET /settings/branches` - Listar filiais do tenant
- `GET /settings/branches/{id:guid}` - Obter filial por ID

**Problemas Identificados:**
- ❌ Acesso direto a AppDbContext
- ❌ Uso de TenantUserResolver (deve usar ICurrentTenant)
- ❌ DTO inline (retorna Branch entity diretamente)
- ❌ Sem validação de input
- ❌ Sem CQRS pattern

**Dependências:**
- AppDbContext
- TenantUserResolver

---

### 2. BranchesController

**Localização:** `src/OticaSaas.Api/Controllers/BranchesController.cs`

**Endpoints:**
- `GET /branches` - Listar filiais do tenant
- `GET /branches/{id:guid}` - Obter filial por ID
- `POST /branches` - Criar nova filial
- `PUT /branches/{id:guid}` - Atualizar filial
- `DELETE /branches/{id:guid}` - Soft delete de filial

**Problemas Identificados:**
- ❌ Acesso direto a AppDbContext
- ❌ Uso de TenantUserResolver (deve usar ICurrentTenant)
- ❌ DTO inline (retorna Branch entity diretamente em GET)
- ❌ DTOs inline no controller (CreateBranchRequest, UpdateBranchRequest)
- ❌ Sem validação de input
- ❌ Sem CQRS pattern
- ✅ Usa DTO existente BranchListItemDto em List

**Dependências:**
- AppDbContext
- TenantUserResolver
- OticaSaas.Api.Contracts.Branches.BranchListItemDto

---

### 3. SettingsEffectiveController

**Localização:** `src/OticaSaas.Api/Controllers/SettingsEffectiveController.cs`

**Endpoints:**
- `GET /settings/effective` - Obter configurações efetivas (branches)
- `PUT /settings/effective/{branchId:guid}/set-primary` - Definir filial principal

**Problemas Identificados:**
- ❌ Acesso direto a AppDbContext
- ❌ Uso de TenantUserResolver (deve usar ICurrentTenant)
- ❌ DTO inline (retorna object anônimo)
- ❌ Lógica de set-primary incompleta (comentário "logic to be implemented")
- ❌ Sem validação de input
- ❌ Sem CQRS pattern

**Dependências:**
- AppDbContext
- TenantUserResolver

**Risco Alto:** SettingsEffective depende de composição tenant + branch + provider + series + fiscal settings. Lógica incompleta pode quebrar funcionalidade existente.

---

## Uso de TenantUserResolver

### Localização
`src/OticaSaas.Api/Security/TenantUserResolver.cs`

**Uso Atual:**
- SettingsBranchesController (2x)
- BranchesController (5x)
- SettingsEffectiveController (2x)

**Problema:**
- TenantUserResolver extrai TenantId do JWT claim manualmente
- Deve ser substituído por ICurrentTenant (padrão estabelecido em Settings, Customers, Stock, Sales)

---

## Uso de BranchScopeResolver

### Localização
`src/OticaSaas.Api/Security/BranchScopeResolver.cs`

**Funcionalidade:**
- Resolve branch scope (Local, Group, Global)
- Usa X-Branch-Id header
- Usa User.PrimaryBranchId como fallback
- Verifica UserScopes para permissões

**Uso Atual:**
- ❌ NÃO usado nos controllers de branches
- ❌ NÃO usado nos controllers de settings branches
- ❌ NÃO usado em SettingsEffective

**Problema:**
- BranchScopeResolver existe mas não é utilizado nos controllers de branches
- Pode ser necessário integrar na refatoração para garantir branch scope correto

---

## Uso de ICurrentTenant

### Localização
`src/OticaSaas.Api/Common/CurrentTenant.cs`

**Funcionalidade:**
- Resolve tenant_id do JWT claim
- Implementa ICurrentTenant (Application Layer)
- Padrão estabelecido em Settings, Customers, Stock, Sales

**Uso Atual:**
- ✅ Usado em Sales handlers (já refatorados)
- ❌ NÃO usado em controllers de branches

**Ação Necessária:**
- Substituir TenantUserResolver por ICurrentTenant em todos os controllers de branches

---

## Uso de X-Branch-Id

### Localização
`src/OticaSaas.Api/Security/BranchScopeResolver.cs`

**Funcionalidade:**
- Header HTTP para especificar branch selecionado
- Usado por BranchScopeResolver para resolver local branch

**Uso Atual:**
- ❌ NÃO usado nos controllers de branches
- ❌ NÃO usado nos controllers de settings branches
- ❌ NÃO usado em SettingsEffective

**Regra da Sprint:**
- ❌ NÃO alterar X-Branch-Id

**Ação Necessária:**
- Preservar X-Branch-Id header se for integrado na refatoração
- Não alterar comportamento de branch scope resolver

---

## Uso de PrimaryBranchId

### Localização
`src/OticaSaas.Domain/Entities/User.cs`

**Funcionalidade:**
- Propriedade na entidade User
- Usado por BranchScopeResolver como fallback quando X-Branch-Id não está presente
- Indica filial principal do usuário

**Uso Atual:**
- ✅ Usado por BranchScopeResolver
- ❌ NÃO usado nos controllers de branches
- ❌ NÃO usado em SettingsEffective (set-primary endpoint tem lógica incompleta)

**Regra da Sprint:**
- ❌ NÃO alterar PrimaryBranchId

**Ação Necessária:**
- Preservar PrimaryBranchId na entidade User
- Preservar uso em BranchScopeResolver
- SettingsEffective.set-primary deve atualizar PrimaryBranchId se for o caso

---

## Uso de AppDbContext Direto

### Controllers Afetados
- SettingsBranchesController (2 queries)
- BranchesController (5 operações)
- SettingsEffectiveController (2 operações)

**Problema:**
- Acesso direto a DbContext nos controllers
- Viola separação de responsabilidades
- Dificulta testes e manutenção

**Ação Necessária:**
- Criar repositories concretos (BranchRepository)
- Mover lógica de acesso a dados para repositories
- Controllers injetam repositories

---

## DTOs Inline

### SettingsBranchesController
```csharp
// DTO inline - retorna Branch entity diretamente
public async Task<ActionResult<List<Branch>>> List(CancellationToken cancellationToken)
public async Task<ActionResult<Branch>> Get(Guid id, CancellationToken cancellationToken)
```

### BranchesController
```csharp
// DTO inline - retorna Branch entity diretamente
public async Task<ActionResult<Branch>> Get(Guid id, CancellationToken cancellationToken)
public async Task<ActionResult<Branch>> Create(...)
public async Task<ActionResult<Branch>> Update(...)

// DTO inline - request DTOs no controller
public record CreateBranchRequest(string Name, string? Code, string? Cnpj, string? Address);
public record UpdateBranchRequest(string Name, string? Code, string? Cnpj, string? Address);

// DTO existente usado em List
public async Task<ActionResult<List<BranchListItemDto>>> List(...)
```

### SettingsEffectiveController
```csharp
// DTO inline - retorna object anônimo
public async Task<ActionResult<object>> Get(CancellationToken cancellationToken)
{
    return Ok(new { branches });
}
```

**Ação Necessária:**
- Mover DTOs para Application Layer (Modules/Branches/DTOs)
- Criar DTOs para Branch entity
- Criar DTOs para SettingsEffective response
- Preservar BranchListItemDto se for adequado

---

## Regras de Filial Matriz

### PrimaryBranchId
- Propriedade na entidade User
- Usado por BranchScopeResolver como fallback
- SettingsEffective.set-primary deve atualizar se for o caso

### Branch.IsPrimary
- ❌ NÃO existe na entidade Branch
- ❌ NÃO há flag de filial principal na entidade Branch
- Apenas User.PrimaryBranchId indica filial principal do usuário

**Risco:**
- SettingsEffective.set-primary endpoint tem lógica incompleta
- Comentário "Branch marked as primary - logic to be implemented based on requirements"
- Pode quebrar funcionalidade se implementado incorretamente

**Ação Necessária:**
- Investigar requisitos de filial principal
- Implementar lógica correta em SettingsEffective.set-primary
- Não alterar PrimaryBranchId na entidade User

---

## Regras de Settings Effective

### Funcionalidade
- Agrega configurações efetivas para o tenant/filial atual
- Deve incluir: branches, fiscal settings, provider settings, series

### Estado Atual
- GET /settings/effective retorna apenas branches
- PUT /settings/effective/{branchId}/set-primary tem lógica incompleta

**Risco Alto:**
- SettingsEffective depende de composição tenant + branch + provider + series + fiscal settings
- Lógica incompleta pode quebrar funcionalidade existente
- Deve ser o último a ser refatorado

**Ação Necessária:**
- Investigar requisitos completos de SettingsEffective
- Preservar comportamento atual (só retorna branches)
- Implementar set-primary corretamente
- Não alterar composição de settings effective

---

## Riscos de Regressão

### Settings Module (já refatorado na Sprint 9A)
- ✅ SettingsCompanyController - 10/10 compliance
- ✅ FiscalProviderSettingsController - 10/10 compliance
- ✅ FiscalSettingsController - 10/10 compliance
- ⚠️ SettingsBranchesController - pode ser afetado por mudanças em Branch entity
- ⚠️ SettingsEffectiveController - pode ser afetado por mudanças em Branch entity

### Sales Module (já refatorado na Sprint 8)
- ✅ Sales controllers - 10/10 compliance
- ⚠️ Sales depende de Branch (branch_id)
- ⚠️ Sales depende de branch scope
- ⚠️ Mudanças em Branch podem quebrar sales

### Stock Module (já refatorado)
- ✅ Stock controllers - 10/10 compliance
- ⚠️ Stock depende de Branch (branch_id)
- ⚠️ Stock depende de branch scope
- ⚠️ Mudanças em Branch podem quebrar stock

### Customers Module (já refatorado)
- ✅ Customers controllers - 10/10 compliance
- ⚠️ Customers é tenant-scoped (sem branch_id obrigatório)
- ⚠️ Menor risco de regressão

### Branch Scope Resolver
- ⚠️ BranchScopeResolver usa Branch entity
- ⚠️ BranchScopeResolver usa User.PrimaryBranchId
- ⚠️ Mudanças em Branch podem quebrar branch scope

### X-Branch-Id Header
- ⚠️ X-Branch-Id é usado por BranchScopeResolver
- ❌ NÃO alterar X-Branch-Id

---

## Ordem Recomendada de Refatoração

### 1. SettingsBranchesController (Primeiro)
**Motivo:**
- Mais simples (só GET operations)
- Menos risco de regressão
- Não altera Branch entity
- Só lista e obtém branches

**Tarefas:**
- Criar DTOs para Branch
- Criar Query (ListBranchesQuery, GetBranchQuery)
- Criar Handlers
- Criar Repository (BranchRepository)
- Refatorar controller

---

### 2. BranchesController (Segundo)
**Motivo:**
- Tem POST/PUT/DELETE (altera Branch entity)
- Maior risco de regressão
- Deve ser testado após SettingsBranchesController

**Tarefas:**
- Criar DTOs para Branch (CreateBranchRequest, UpdateBranchRequest, BranchDto)
- Criar Commands (CreateBranchCommand, UpdateBranchCommand, DeleteBranchCommand)
- Criar Queries (ListBranchesQuery, GetBranchQuery)
- Criar Handlers
- Criar Validators
- Criar Repository (BranchRepository - reutilizar de SettingsBranches)
- Refatorar controller

---

### 3. SettingsEffectiveController (Último)
**Motivo:**
- Dependência de composição tenant + branch + provider + series + fiscal settings
- Lógica de set-primary incompleta
- Maior risco de regressão
- Deve ser testado após BranchesController

**Tarefas:**
- Investigar requisitos completos de SettingsEffective
- Criar DTOs para SettingsEffective response
- Criar Query (GetSettingsEffectiveQuery)
- Criar Command (SetPrimaryBranchCommand)
- Criar Handlers
- Criar Validators
- Criar Service/Repository se necessário
- Implementar lógica de set-primary corretamente
- Refatorar controller

---

## Padrão Alvo

### Controller Fino
```csharp
[ApiController]
[Authorize]
[Route("branches")]
public sealed class BranchesController : ControllerBase
{
    private readonly IQueryDispatcher _queryDispatcher;
    private readonly ICommandDispatcher _commandDispatcher;

    public BranchesController(IQueryDispatcher queryDispatcher, ICommandDispatcher commandDispatcher)
    {
        _queryDispatcher = queryDispatcher;
        _commandDispatcher = commandDispatcher;
    }

    [HttpGet]
    public async Task<ActionResult<List<BranchDto>>> List(CancellationToken cancellationToken)
    {
        var query = new ListBranchesQuery();
        var result = await _queryDispatcher.DispatchAsync<ListBranchesQuery, Result<List<BranchDto>>>(query, cancellationToken);

        if (result.IsFailure)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpPost]
    public async Task<ActionResult<BranchDto>> Create([FromBody] CreateBranchRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateBranchCommand(request);
        var result = await _commandDispatcher.DispatchAsync<CreateBranchCommand, Result<BranchDto>>(command, cancellationToken);

        if (result.IsFailure)
            return BadRequest(result.Error);

        return CreatedAtAction(nameof(Get), new { id = result.Value.Id }, result.Value);
    }
}
```

### Application Layer (CQRS)
```csharp
// Query
public record ListBranchesQuery : IQuery<Result<List<BranchDto>>>;
public record GetBranchQuery(Guid Id) : IQuery<Result<BranchDto>>;

// Command
public record CreateBranchCommand(CreateBranchRequest Request) : ICommand<Result<BranchDto>>;
public record UpdateBranchCommand(Guid Id, UpdateBranchRequest Request) : ICommand<Result<BranchDto>>;
public record DeleteBranchCommand(Guid Id) : ICommand<Result>;

// Handler
public class ListBranchesQueryHandler : IQueryHandler<ListBranchesQuery, Result<List<BranchDto>>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly BranchRepository _repository;

    public ListBranchesQueryHandler(ICurrentTenant currentTenant, BranchRepository repository)
    {
        _currentTenant = currentTenant;
        _repository = repository;
    }

    public async Task<Result<List<BranchDto>>> Handle(ListBranchesQuery query, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId!.Value;
        var branches = await _repository.GetByTenantIdAsync(tenantId, cancellationToken);

        var dtos = branches.Select(b => new BranchDto
        {
            Id = b.Id,
            Name = b.Name,
            Code = b.Code,
            Cnpj = b.Cnpj,
            Address = b.Address
        }).ToList();

        return Result<List<BranchDto>>.Success(dtos);
    }
}

// Validator
public class CreateBranchRequestValidator : AbstractValidator<CreateBranchRequest>
{
    public CreateBranchRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Nome da filial é obrigatório")
            .MaximumLength(200).WithMessage("Nome da filial deve ter no máximo 200 caracteres");

        RuleFor(x => x.Code)
            .MaximumLength(50).WithMessage("Código deve ter no máximo 50 caracteres")
            .When(x => x.Code != null);

        RuleFor(x => x.Cnpj)
            .MaximumLength(20).WithMessage("CNPJ deve ter no máximo 20 caracteres")
            .When(x => x.Cnpj != null);
    }
}
```

### Repository
```csharp
public class BranchRepository
{
    private readonly AppDbContext _dbContext;

    public BranchRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<Branch>> GetByTenantIdAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.DeletedAt == null)
            .OrderBy(b => b.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Branch?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.Branches
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == id && b.TenantId == tenantId && b.DeletedAt == null, cancellationToken);
    }

    public async Task<Branch?> GetByIdForUpdateAsync(Guid id, Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.Branches
            .FirstOrDefaultAsync(b => b.Id == id && b.TenantId == tenantId && b.DeletedAt == null, cancellationToken);
    }

    public async Task AddAsync(Branch branch, CancellationToken cancellationToken)
    {
        _dbContext.Branches.Add(branch);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Branch branch, CancellationToken cancellationToken)
    {
        _dbContext.Branches.Update(branch);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SoftDeleteAsync(Branch branch, CancellationToken cancellationToken)
    {
        branch.DeletedAt = DateTimeOffset.UtcNow;
        branch.UpdatedAt = DateTimeOffset.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
```

---

## DTOs Necessários

### BranchDto
```csharp
public record BranchDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Code { get; init; }
    public string? Cnpj { get; init; }
    public string? Address { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
```

### CreateBranchRequest
```csharp
public record CreateBranchRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Code { get; init; }
    public string? Cnpj { get; init; }
    public string? Address { get; init; }
}
```

### UpdateBranchRequest
```csharp
public record UpdateBranchRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Code { get; init; }
    public string? Cnpj { get; init; }
    public string? Address { get; init; }
}
```

### SettingsEffectiveDto
```csharp
public record SettingsEffectiveDto
{
    public List<BranchListItemDto> Branches { get; init; } = [];
    // Futuro: incluir fiscal settings, provider settings, series
}
```

### SetPrimaryBranchRequest
```csharp
public record SetPrimaryBranchRequest
{
    public Guid BranchId { get; init; }
}
```

---

## Regras de Validação

### CreateBranchRequestValidator
- Name: obrigatório, max 200 caracteres
- Code: max 50 caracteres
- Cnpj: max 20 caracteres
- Address: max 500 caracteres

### UpdateBranchRequestValidator
- Name: obrigatório, max 200 caracteres
- Code: max 50 caracteres
- Cnpj: max 20 caracteres
- Address: max 500 caracteres

### SetPrimaryBranchRequestValidator
- BranchId: obrigatório, deve ser válido

---

## Tenant/Branch Scope Preservado

### Tenant Isolation
- ✅ Todos os handlers usarão ICurrentTenant para resolver TenantId
- ✅ Branches filtrados por TenantId
- ✅ Preservar TenantUserResolver apenas se necessário para BranchScopeResolver

### Branch Scope
- ✅ Preservar X-Branch-Id header
- ✅ Preservar BranchScopeResolver
- ✅ Preservar User.PrimaryBranchId
- ✅ Não alterar branch scope resolver

---

## Conclusão

Sprint 9B - Branches Refactoring está **PRONTA PARA INICIAR**.

**Status:** READY FOR REFACTORING

**Risco:** MÉDIO (devido a dependências de Settings, Sales, Stock)

**Ordem Recomendada:**
1. SettingsBranchesController (menor risco)
2. BranchesController (médio risco)
3. SettingsEffectiveController (alto risco - último)

**Atenção Especial:**
- SettingsEffective deve ser o último (depende de composição tenant + branch + provider + series + fiscal settings)
- Preservar X-Branch-Id, PrimaryBranchId, BranchScopeResolver
- Não alterar regra de seleção de filial
- Não alterar branch scope resolver
