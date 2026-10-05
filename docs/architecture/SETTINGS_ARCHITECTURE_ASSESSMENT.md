# Settings Architecture Assessment

**Created:** 2026-06-02  
**Sprint:** 9A - Settings Refactoring  
**Type:** Architecture Assessment  
**Status:** In Progress  

---

## Objective

Mapear o estado atual do módulo Settings para refatoração seguindo o padrão arquitetural validado nos módulos Customers, Stock e Sales.

---

## Controllers Mapeados

### 1. FiscalProviderSettingsController
**Route:** `fiscal/provider-settings`

**Endpoints:**
- `GET /fiscal/provider-settings` - Obter configurações do provedor fiscal
- `PUT /fiscal/provider-settings` - Atualizar configurações do provedor fiscal

**DTOs (inline):**
```csharp
public record UpdateFiscalProviderSettingsRequest(
    string ProviderType,
    string? ApiKey,
    string? BaseUrl,
    string Environment = "homologation"
);
```

**Entidade:** `FiscalProviderSettings`

**Problemas Identificados:**
- ❌ Acesso direto a AppDbContext
- ❌ Sem CQRS (sem Command/Query/Handler)
- ❌ DTO inline no controller
- ❌ Lógica de negócio no controller
- ❌ TenantId resolvido via TenantUserResolver (não injetado)
- ❌ Sem validadores FluentValidation
- ❌ Sem repositories isolados

**Tenant/Branch Scope:**
- TenantId resolvido via TenantUserResolver
- Filtra por Branch.TenantId (assume settings por branch)
- Include Branch navigation property

---

### 2. FiscalSettingsController
**Route:** `fiscal/settings`

**Endpoints:**
- `GET /fiscal/settings` - Obter configurações fiscais da empresa
- `PUT /fiscal/settings` - Atualizar configurações fiscais da empresa

**DTOs (inline):**
```csharp
public record UpdateFiscalSettingsRequest(
    string Cnpj,
    string RazaoSocial,
    string? NomeFantasia,
    string? Ie,
    string? Im,
    string? Crt,
    string? RegimeTributario,
    string Uf,
    string CidadeCodigoIbge,
    string? CscToken,
    string? CscId,
    string AmbienteSefaz,
    bool EmiteNfe,
    bool EmiteNfce
);
```

**Entidade:** `FiscalCompanySettings`

**Problemas Identificados:**
- ❌ Acesso direto a AppDbContext
- ❌ Sem CQRS (sem Command/Query/Handler)
- ❌ DTO inline no controller
- ❌ Lógica de negócio no controller
- ❌ TenantId resolvido via TenantUserResolver (não injetado)
- ❌ Sem validadores FluentValidation
- ❌ Sem repositories isolados

**Tenant/Branch Scope:**
- TenantId resolvido via TenantUserResolver
- Filtra por Branch.TenantId (assume settings por branch)
- Include Branch navigation property

---

### 3. SettingsBranchesController
**Route:** `settings/branches`

**Endpoints:**
- `GET /settings/branches` - Listar filiais
- `GET /settings/branches/{id:guid}` - Obter filial específica

**DTOs:** Nenhum (retorna entidade Branch diretamente)

**Entidade:** `Branch`

**Problemas Identificados:**
- ❌ Acesso direto a AppDbContext
- ❌ Sem CQRS (sem Command/Query/Handler)
- ❌ Retorna entidade diretamente (sem DTO)
- ❌ Lógica de negócio no controller
- ❌ TenantId resolvido via TenantUserResolver (não injetado)
- ❌ Sem validadores FluentValidation
- ❌ Sem repositories isolados
- ⚠️ **BLOQUEIO:** Este controller lida com Branches, mas Sprint 9A deve focar apenas em Settings. Branches fica para Sprint 9B.

**Tenant/Branch Scope:**
- TenantId resolvido via TenantUserResolver
- Filtra por TenantId e DeletedAt
- Ordena por Name

---

### 4. SettingsCompanyController
**Route:** `settings/company`

**Endpoints:**
- `GET /settings/company` - Obter configurações da empresa
- `PUT /settings/company` - Atualizar configurações da empresa

**DTOs (inline):**
```csharp
public record UpdateCompanySettingsRequest(
    string? Name,
    string? CnpjRoot,
    string? BillingEmail,
    string? DomainSlug
);
```

**Entidade:** `Tenant`

**Problemas Identificados:**
- ❌ Acesso direto a AppDbContext
- ❌ Sem CQRS (sem Command/Query/Handler)
- ❌ DTO inline no controller
- ❌ Lógica de negócio no controller
- ❌ TenantId resolvido via TenantUserResolver (não injetado)
- ❌ Sem validadores FluentValidation
- ❌ Sem repositories isolados
- ⚠️ Lógica condicional (if not null) para atualização parcial

**Tenant/Branch Scope:**
- TenantId resolvido via TenantUserResolver
- Filtra por TenantId diretamente
- Escopo de tenant (sem branch)

---

### 5. SettingsEffectiveController
**Route:** `settings/effective`

**Endpoints:**
- `GET /settings/effective` - Obter configurações efetivas
- `PUT /settings/effective/{branchId:guid}/set-primary` - Definir filial principal

**DTOs:** Nenhum (usa anonymous types)

**Entidade:** `Branch`

**Problemas Identificados:**
- ❌ Acesso direto a AppDbContext
- ❌ Sem CQRS (sem Command/Query/Handler)
- ❌ Usa anonymous types (sem DTOs)
- ❌ Lógica de negócio no controller
- ❌ TenantId resolvido via TenantUserResolver (não injetado)
- ❌ Sem validadores FluentValidation
- ❌ Sem repositories isolados
- ⚠️ **TODO:** "Branch marked as primary - logic to be implemented based on requirements"
- ⚠️ **BLOQUEIO:** Este controller lida com Branches, mas Sprint 9A deve focar apenas em Settings. Branches fica para Sprint 9B.

**Tenant/Branch Scope:**
- TenantId resolvido via TenantUserResolver
- Filtra por TenantId e DeletedAt

---

## Entidades Relacionadas

### FiscalCompanySettings
```csharp
// Domain/Entities/FiscalCompanySettings.cs
public class FiscalCompanySettings : TenantEntity
{
    public Guid BranchId { get; set; }
    public Branch? Branch { get; set; }
    public string Cnpj { get; set; }
    public string RazaoSocial { get; set; }
    public string? NomeFantasia { get; set; }
    public string? Ie { get; set; }
    public string? Im { get; set; }
    public string? Crt { get; set; }
    public string? RegimeTributario { get; set; }
    public string Uf { get; set; }
    public string CidadeCodigoIbge { get; set; }
    public string? CscToken { get; set; }
    public string? CscId { get; set; }
    public string AmbienteSefaz { get; set; }
    public bool EmiteNfe { get; set; }
    public bool EmiteNfce { get; set; }
    public string Status { get; set; } = "active";
}
```

### FiscalProviderSettings
```csharp
// Domain/Entities/FiscalProviderSettings.cs
public class FiscalProviderSettings : TenantEntity
{
    public Guid BranchId { get; set; }
    public Branch? Branch { get; set; }
    public string ProviderType { get; set; }
    public string? ApiKey { get; set; }
    public string? BaseUrl { get; set; }
    public string Environment { get; set; }
    public string Status { get; set; } = "active";
}
```

### Tenant (usado em SettingsCompanyController)
```csharp
// Domain/Entities/Tenant.cs
public class Tenant : AuditableEntity
{
    public string Name { get; set; }
    public string Status { get; set; } = "active";
    public string? CnpjRoot { get; set; }
    public string? BillingEmail { get; set; }
    public string? DomainSlug { get; set; }
    public string? InternalEmailDomain { get; set; }
    public string? PlanCode { get; set; }
    public string SubscriptionStatus { get; set; } = "trialing";
    // ... outras propriedades
}
```

### Branch (usado em SettingsBranchesController e SettingsEffectiveController)
```csharp
// Domain/Entities/Branch.cs
public class Branch : TenantEntity
{
    public string Name { get; set; }
    public string Code { get; set; }
    public string? Cnpj { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? ZipCode { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public Tenant? Tenant { get; set; }
    // ... outras propriedades
}
```

---

## Serviços Usados

### Atualmente
- **AppDbContext** - Acesso direto (viola separação de camadas)
- **TenantUserResolver** - Resolução de TenantId (deveria ser injetado como ICurrentTenant)

### Deveria usar (padrão validado)
- **ICommandDispatcher** - Para dispatch de commands
- **IQueryDispatcher** - Para dispatch de queries
- **ICurrentTenant** - Para resolução de TenantId
- **Repositories** - Para acesso a dados isolado

---

## Regras de Tenant/Branch

### Tenant Isolation
- ✅ Todos os controllers filtram por TenantId
- ❌ TenantId resolvido via TenantUserResolver (deveria ser ICurrentTenant)
- ✅ SettingsCompanyController opera em escopo de tenant
- ⚠️ FiscalSettings e FiscalProviderSettings assumem settings por branch (Branch.TenantId)

### Branch Scope
- ✅ SettingsBranchesController filtra por TenantId (lista todas as branches)
- ✅ SettingsBranchesController filtra por TenantId e Id (get específico)
- ⚠️ FiscalSettings e FiscalProviderSettings incluem Branch navigation
- ⚠️ SettingsEffectiveController lida com branch primary (não implementado)

---

## Configurações Fiscais

### FiscalCompanySettings
- **Escopo:** Por branch (BranchId)
- **Campos:** CNPJ, Razão Social, IE, IM, CRT, Regime Tributário, UF, Cidade IBGE, CSC Token, CSC ID, Ambiente SEFAZ, Emite NF-e, Emite NFC-e
- **Status:** active

### FiscalProviderSettings
- **Escopo:** Por branch (BranchId)
- **Campos:** ProviderType, ApiKey, BaseUrl, Environment
- **Status:** active

---

## Company Settings

### Tenant
- **Escopo:** Tenant (sem branch)
- **Campos:** Name, CnpjRoot, BillingEmail, DomainSlug, InternalEmailDomain, PlanCode, SubscriptionStatus
- **Status:** active

---

## Provider Settings

### FiscalProviderSettings
- **Escopo:** Por branch (BranchId)
- **Campos:** ProviderType, ApiKey, BaseUrl, Environment
- **Providers:** NFe, NFCe, etc.

---

## Series Settings

**Não encontrado** - Parece não haver controller para FiscalSeries em Settings. Verificar se existe outro controller ou se está incluído em outro módulo.

---

## Riscos de Regressão

### Alto Risco
1. **SettingsBranchesController** - Lida com Branches, que é Sprint 9B. Alterações aqui podem impactar Sprint 9B.
   - **Recomendação:** Excluir do escopo da Sprint 9A. Deixar para Sprint 9B.

2. **SettingsEffectiveController** - Lida com Branches e tem TODO não implementado.
   - **Recomendação:** Excluir do escopo da Sprint 9A. Deixar para Sprint 9B.

### Médio Risco
1. **FiscalSettingsController** - Configurações fiscais críticas para emissão de NF-e/NFC-e.
   - **Mitigação:** Testar endpoints após refatoração. Validar que dados fiscais são preservados.

2. **FiscalProviderSettingsController** - Configurações de provedor fiscal (API keys, endpoints).
   - **Mitigação:** Testar endpoints após refatoração. Validar que provider settings são preservados.

### Baixo Risco
1. **SettingsCompanyController** - Configurações básicas da empresa (name, CNPJ, email).
   - **Mitigação:** Testar endpoints após refatoração. Validar que dados da empresa são preservados.

---

## Escopo da Sprint 9A

### Incluir ✅
1. **FiscalSettingsController** - Refatorar para CQRS
2. **FiscalProviderSettingsController** - Refatorar para CQRS
3. **SettingsCompanyController** - Refatorar para CQRS

### Excluir ❌ (Sprint 9B)
1. **SettingsBranchesController** - Deixar para Sprint 9B (Branches)
2. **SettingsEffectiveController** - Deixar para Sprint 9B (Branches)

---

## Padrão Alvo

### Controller Fino
```csharp
[ApiController]
[Authorize]
[Route("fiscal/settings")]
public sealed class FiscalSettingsController : ControllerBase
{
    private readonly IQueryDispatcher _queryDispatcher;
    private readonly ICommandDispatcher _commandDispatcher;

    public FiscalSettingsController(
        IQueryDispatcher queryDispatcher,
        ICommandDispatcher commandDispatcher)
    {
        _queryDispatcher = queryDispatcher;
        _commandDispatcher = commandDispatcher;
    }

    [HttpGet]
    public async Task<ActionResult<FiscalCompanySettingsDto>> Get(CancellationToken cancellationToken)
    {
        var query = new GetFiscalCompanySettingsQuery();
        var result = await _queryDispatcher.DispatchAsync<GetFiscalCompanySettingsQuery, Result<FiscalCompanySettingsDto>>(query, cancellationToken);
        
        if (result.IsFailure)
            return BadRequest(result.Error);
        
        return Ok(result.Value);
    }

    [HttpPut]
    public async Task<ActionResult<FiscalCompanySettingsDto>> Update([FromBody] UpdateFiscalCompanySettingsRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateFiscalCompanySettingsCommand(request);
        var result = await _commandDispatcher.DispatchAsync<UpdateFiscalCompanySettingsCommand, Result<FiscalCompanySettingsDto>>(command, cancellationToken);
        
        if (result.IsFailure)
            return BadRequest(result.Error);
        
        return Ok(result.Value);
    }
}
```

### Application Layer
```csharp
// Query
public record GetFiscalCompanySettingsQuery : IQuery<Result<FiscalCompanySettingsDto>>;

// Command
public record UpdateFiscalCompanySettingsCommand(UpdateFiscalCompanySettingsRequest Request) : ICommand<Result<FiscalCompanySettingsDto>>;

// Handler
public class GetFiscalCompanySettingsQueryHandler : IQueryHandler<GetFiscalCompanySettingsQuery, Result<FiscalCompanySettingsDto>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly IFiscalCompanySettingsRepository _repository;

    public GetFiscalCompanySettingsQueryHandler(ICurrentTenant currentTenant, IFiscalCompanySettingsRepository repository)
    {
        _currentTenant = currentTenant;
        _repository = repository;
    }

    public async Task<Result<FiscalCompanySettingsDto>> Handle(GetFiscalCompanySettingsQuery query, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId!.Value;
        var settings = await _repository.GetByTenantIdAsync(tenantId, cancellationToken);
        
        if (settings == null)
            return Result.Failure<FiscalCompanySettingsDto>(new Error("FiscalCompanySettings.NotFound", "Configurações fiscais não encontradas."));
        
        return Result.Success(settings.ToDto());
    }
}

// Validator
public class UpdateFiscalCompanySettingsRequestValidator : AbstractValidator<UpdateFiscalCompanySettingsRequest>
{
    public UpdateFiscalCompanySettingsRequestValidator()
    {
        RuleFor(x => x.Cnpj).NotEmpty().WithMessage("CNPJ é obrigatório");
        RuleFor(x => x.RazaoSocial).NotEmpty().WithMessage("Razão Social é obrigatória");
        RuleFor(x => x.Uf).NotEmpty().WithMessage("UF é obrigatória");
        RuleFor(x => x.CidadeCodigoIbge).NotEmpty().WithMessage("Código IBGE da cidade é obrigatório");
    }
}
```

### Repository
```csharp
public interface IFiscalCompanySettingsRepository
{
    Task<FiscalCompanySettings?> GetByTenantIdAsync(Guid tenantId, CancellationToken cancellationToken);
    Task<FiscalCompanySettings?> GetByBranchIdAsync(Guid branchId, CancellationToken cancellationToken);
    Task UpdateAsync(FiscalCompanySettings settings, CancellationToken cancellationToken);
}

public class FiscalCompanySettingsRepository : IFiscalCompanySettingsRepository
{
    private readonly AppDbContext _dbContext;

    public FiscalCompanySettingsRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<FiscalCompanySettings?> GetByTenantIdAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.FiscalCompanySettings
            .AsNoTracking()
            .Include(fs => fs.Branch)
            .FirstOrDefaultAsync(fs => fs.Branch.TenantId == tenantId, cancellationToken);
    }

    public async Task<FiscalCompanySettings?> GetByBranchIdAsync(Guid branchId, CancellationToken cancellationToken)
    {
        return await _dbContext.FiscalCompanySettings
            .AsNoTracking()
            .Include(fs => fs.Branch)
            .FirstOrDefaultAsync(fs => fs.BranchId == branchId, cancellationToken);
    }

    public async Task UpdateAsync(FiscalCompanySettings settings, CancellationToken cancellationToken)
    {
        _dbContext.FiscalCompanySettings.Update(settings);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
```

---

## Próximos Passos

1. ✅ Mapear estado atual completo
2. Criar DTOs separados em Application/Modules/Settings/DTOs
3. Criar Commands/Queries em Application/Modules/Settings/Commands e Queries
4. Criar Handlers em Application/Modules/Settings/Handlers
5. Criar Validators em Application/Modules/Settings/Validators
6. Criar Repositories em Infrastructure/Persistence/Repositories
7. Registrar DI em Program.cs
8. Refatorar Controllers para usar CQRS
9. Rodar build
10. Testar endpoints principais
11. Gerar relatório SPRINT_9A_SETTINGS_REPORT.md

---

## Critério de Aceite

- Settings ≥ 9.0/10
- Build verde
- Endpoints principais validados (FiscalSettings, FiscalProviderSettings, SettingsCompany)
- Nenhuma regressão em Sales/Stock/Customers
- Branches não alterados (deixado para Sprint 9B)
