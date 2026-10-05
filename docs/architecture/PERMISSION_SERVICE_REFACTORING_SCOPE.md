# PermissionService Refactoring Scope

**Created:** 2026-06-02  
**Sprint:** 10B.1 - PermissionService Internal Refactoring  
**Type:** Refactoring Scope  
**Status:** COMPLETED ✅  

---

## Objective

Refatorar internamente o PermissionService para isolar acesso ao DbContext, mantendo exatamente o mesmo contrato e comportamento de /auth/permissions/my.

---

## Escopo Permitido

- PermissionService
- Repositories/queries auxiliares necessários para permissões
- DTOs internos, se necessário
- Testes/validações relacionados a /auth/permissions/my

---

## Escopo Excluído

- AuthController
- JwtTokenService
- login
- refresh token
- frontend
- PERMISSION_CATALOG frontend
- PermissionsController legado
- AdminPermissionsController legado
- AdminPermissionChangesController legado
- PermissionMiddleware
- HasPermissionAttribute

---

## Regras Obrigatórias

- Não criar features
- Não alterar contrato de /auth/permissions/my
- Não alterar formato de resposta
- Não alterar cálculo final de permissões
- Não alterar profiles/roles
- Não alterar overrides
- Não mexer no frontend
- Não remover legado nesta sprint
- AuthController só pode continuar chamando PermissionService como já chama hoje
- Preservar tenant isolation e user isolation
- Refatoração interna e incremental

---

## Métodos Públicos Atuais do PermissionService

### 1. HasPermissionAsync

**Assinatura:**
```csharp
Task<bool> HasPermissionAsync(Guid userId, Guid tenantId, string module, string? resource, string action)
```

**Comportamento:**
1. Valida usuário ativo e não deletado
2. Busca perfis do usuário (com permissões e permissões do catálogo)
3. Admin bypass: se qualquer perfil for Admin/Admin Master, permite tudo
4. Filtra perfis ativos apenas
5. Coleta todas as permissões dos perfis ativos (AccessMode = "allow")
6. Coleta overrides do usuário
7. Constrói lista efetiva: perfis + grants - denies
8. Verifica se a permissão solicitada está na lista efetiva

---

### 2. GetUserPermissionsAsync

**Assinatura:**
```csharp
Task<Dictionary<string, bool>> GetUserPermissionsAsync(Guid userId, Guid tenantId)
```

**Comportamento:**
1. Valida usuário ativo e não deletado
2. Busca perfis do usuário
3. Admin bypass: se Admin, retorna TODAS as permissões do catálogo
4. Filtra perfis ativos apenas
5. Permissões dos perfis ativos
6. Aplica overrides (grants/denies)
7. Remove denies (retorna apenas permissões efetivas)
8. Retorna Dictionary<string, bool> onde key = PermissionCode, value = true

---

### 3. SetUserPermissionOverrideAsync

**Assinatura:**
```csharp
Task SetUserPermissionOverrideAsync(Guid userId, Guid tenantId, Guid permissionId, bool granted, Guid grantedBy, string? reason)
```

**Comportamento:**
1. Valida: admin não pode remover permissão de si mesmo
2. Busca override existente
3. Se existe: atualiza AccessMode, Reason, UpdatedAt, UpdatedBy
4. Se não existe: cria novo UserPermissionOverride
5. Salva no DbContext
6. Log de auditoria via AuditLogService

---

## Queries Diretas no DbContext

### 1. HasPermissionAsync

```csharp
// Valida usuário
var user = await _context.Users
    .AsNoTracking()
    .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId);

// Busca perfis do usuário
var userProfiles = await _context.UserProfiles
    .AsNoTracking()
    .Include(up => up.Profile)
        .ThenInclude(p => p.ProfilePermissions)
        .ThenInclude(pp => pp.Permission)
    .Where(up => up.UserId == userId && up.TenantId == tenantId)
    .ToListAsync();

// Coleta overrides do usuário
var overrides = await _context.UserPermissionOverrides
    .AsNoTracking()
    .Include(upo => upo.Permission)
    .Where(upo => upo.UserId == userId && upo.TenantId == tenantId)
    .ToListAsync();
```

---

### 2. GetUserPermissionsAsync

```csharp
// Valida usuário
var user = await _context.Users
    .AsNoTracking()
    .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId);

// Busca perfis do usuário
var userProfiles = await _context.UserProfiles
    .AsNoTracking()
    .Include(up => up.Profile)
        .ThenInclude(p => p.ProfilePermissions)
        .ThenInclude(pp => pp.Permission)
    .Where(up => up.UserId == userId && up.TenantId == tenantId)
    .ToListAsync();

// Admin bypass - retorna TODAS as permissões do catálogo
var allPermissions = await _context.Permissions
    .AsNoTracking()
    .Where(p => !string.IsNullOrEmpty(p.Code))
    .ToListAsync();

// Aplica overrides
var overrides = await _context.UserPermissionOverrides
    .AsNoTracking()
    .Include(upo => upo.Permission)
    .Where(upo => upo.UserId == userId && up.TenantId == tenantId)
    .ToListAsync();
```

---

### 3. SetUserPermissionOverrideAsync

```csharp
// Busca override existente
var existingOverride = await _context.UserPermissionOverrides
    .FirstOrDefaultAsync(upo =>
        upo.UserId == userId &&
        upo.TenantId == tenantId &&
        upo.PermissionId == permissionId);

// Cria ou atualiza
if (existingOverride != null)
{
    existingOverride.AccessMode = granted ? "allow" : "deny";
    existingOverride.Reason = reason;
    existingOverride.UpdatedAt = DateTimeOffset.UtcNow;
    existingOverride.UpdatedBy = grantedBy;
}
else
{
    var userPermissionOverride = new UserPermissionOverride { ... };
    _context.UserPermissionOverrides.Add(userPermissionOverride);
}

await _context.SaveChangesAsync();
```

---

## Entidades Acessadas

### 1. User
- Validação de usuário ativo e não deletado
- Filtragem por UserId e TenantId

### 2. UserProfile
- Busca perfis do usuário
- Navegação para Profile e ProfilePermissions
- Filtragem por UserId e TenantId

### 3. Profile
- Verificação de Admin bypass (Name == "Admin" ou "Admin Master")
- Filtragem de perfis ativos (Status == "active")
- Navegação para ProfilePermissions

### 4. ProfilePermission
- Coleta de permissões dos perfis
- Filtragem por AccessMode == "allow"
- Navegação para Permission

### 5. Permission
- Catálogo de permissões (global, sem tenant)
- Admin bypass retorna todas as permissões do catálogo
- Comparação por Module, Action, Resource

### 6. UserPermissionOverride
- Coleta de overrides do usuário
- Filtragem por UserId e TenantId
- Grants (AccessMode == "allow") adicionam
- Denies (AccessMode == "deny") removem
- Criação/atualização via SetUserPermissionOverrideAsync

---

## Cálculo de Permissões por Perfil

### Fluxo

1. Busca UserProfiles do usuário (TenantId, UserId)
2. Navega para Profile e ProfilePermissions
3. Verifica Admin bypass:
   - Se Profile.Name == "Admin" ou "Admin Master"
   - Permite tudo (retorna true)
4. Filtra perfis ativos (Profile.Status == "active")
5. Coleta ProfilePermissions onde AccessMode == "allow"
6. Extrai Permission de cada ProfilePermission
7. Constrói lista de permissões dos perfis

### Código Atual

```csharp
var activeProfiles = userProfiles
    .Where(up => up.Profile != null && string.Equals(up.Profile.Status, "active", StringComparison.OrdinalIgnoreCase))
    .ToList();

var profilePermissions = activeProfiles
    .SelectMany(up => up.Profile!.ProfilePermissions)
    .Where(pp => string.Equals(pp.AccessMode, "allow", StringComparison.OrdinalIgnoreCase))
    .ToList();
```

---

## Cálculo de Overrides por Usuário

### Fluxo

1. Busca UserPermissionOverride (TenantId, UserId)
2. Navega para Permission
3. Separa em denied e granted:
   - Denied: AccessMode == "deny"
   - Granted: AccessMode == "allow"
4. Constrói lista efetiva:
   - Perfis + Granted - Denied
5. Aplica ao resultado final

### Código Atual

```csharp
var deniedOverrides = overrides
    .Where(o => string.Equals(o.AccessMode, "deny", StringComparison.OrdinalIgnoreCase))
    .Select(o => o.Permission)
    .ToList();

var grantedOverrides = overrides
    .Where(o => string.Equals(o.AccessMode, "allow", StringComparison.OrdinalIgnoreCase))
    .Select(o => o.Permission)
    .ToList();

var effectivePermissions = profilePermissions
    .Select(pp => pp.Permission)
    .Concat(grantedOverrides)
    .Except(deniedOverrides, new PermissionComparer())
    .ToList();
```

---

## Formato Final Retornado para AuthController

### GetUserPermissionsAsync

**Retorno:** `Dictionary<string, bool>`

**Chave:** PermissionCode (ex: "admin.users.manage")

**Valor:** true (apenas permissões efetivas, denies são removidos)

### AuthController

**Consome:** `Dictionary<string, bool>`

**Filtra:** Onde value == true

**Extrai:** Keys (permission codes)

**Retorna ao Frontend:**
```json
{
  "data": {
    "permissions": ["module.action", "module.action", ...]
  }
}
```

---

## Riscos

### Alto Risco 🔴

1. **Alterar Cálculo de Permissões**
   - **Motivo:** Impacto direto em guards, sidebar, menus
   - **Impacto Frontend:** ALTO
   - **Mitigação:** Preservar exatamente a mesma lógica

2. **Alterar Contrato de /auth/permissions/my**
   - **Motivo:** Frontend depende do formato de resposta
   - **Impacto Frontend:** ALTO
   - **Mitigação:** Não alterar formato de resposta

### Médio Risco 🟡

3. **Admin Bypass**
   - **Motivo:** Perfil Admin/Admin Master permite tudo
   - **Impacto:** Se quebrado, usuários Admin ficam sem acesso
   - **Mitigação:** Preservar lógica de Admin bypass

4. **Tenant Isolation**
   - **Motivo:** Permissões são tenant-scoped
   - **Impacto:** Se quebrado, usuários podem ver permissões de outros tenants
   - **Mitigação:** Preservar filtragem por TenantId

### Baixo Risco 🟢

5. **Acesso Direto a DbContext**
   - **Motivo:** PermissionService usa DbContext diretamente
   - **Impacto:** Baixo se isolado em repository
   - **Mitigação:** Criar PermissionRepository

---

## Padrão Alvo

### Antes (Atual)

```
AuthController
    ↓
PermissionService (acesso direto a DbContext)
    ↓
DbContext
```

### Depois (Alvo)

```
AuthController
    ↓
PermissionService (regra de composição)
    ↓
PermissionRepository (queries EF Core)
    ↓
DbContext
```

---

## Tarefas

1. Criar PermissionRepository
2. Mover queries EF Core para o repository
3. Manter regra de composição no PermissionService
4. Preservar assinatura pública do PermissionService
5. Preservar retorno de /auth/permissions/my
6. Rodar build
7. Testar login, /auth/me, /auth/permissions/my
8. Gerar relatório

---

## Critério de Aceite

- PermissionService sem acesso direto a DbContext ou com acesso reduzido e justificado
- /auth/permissions/my sem breaking change
- Build verde
- Login/Auth intactos
- Frontend sem regressão conhecida
