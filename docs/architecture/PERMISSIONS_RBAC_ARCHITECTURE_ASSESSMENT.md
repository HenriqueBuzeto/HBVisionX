# Permissions/RBAC Architecture Assessment

**Created:** 2026-06-02  
**Sprint:** 10B - Permissions/RBAC Assessment  
**Type:** Architecture Assessment  
**Status:** COMPLETED ✅  

---

## Objective

Mapear completamente Permissions/RBAC antes de qualquer refatoração, sem alterar código nesta etapa.

---

## Escopo

### Incluído ✅
- PermissionService
- PermissionsController
- AdminPermissionsController
- AdminPermissionChangesController
- PermissionMiddleware
- HasPermissionAttribute
- Profile (entity)
- UserProfile (entity)
- Permission (entity)
- ProfilePermission (entity)
- UserPermissionOverride (entity)
- /auth/permissions/my (endpoint)
- /permissions/my (frontend proxy)
- /admin/permissions (frontend proxy)

### Excluído ❌
- AuthController
- JwtTokenService
- login
- refresh token
- guards/sidebar implementation
- frontend components

---

## Componentes Ativos

### 1. PermissionService ✅ ATIVO

**Arquivo:** `backend/src/OticaSaas.Api/Services/PermissionService.cs`  
**Interface:** `backend/src/OticaSaas.Api/Services/IPermissionService.cs`

**Status:** ATIVO - Usado por AuthController para /auth/permissions/my

**Métodos:**
- `HasPermissionAsync(userId, tenantId, module, resource, action)` - Verifica se usuário tem permissão específica
- `GetUserPermissionsAsync(userId, tenantId)` - Retorna todas as permissões do usuário como Dictionary<string, bool>
- `SetUserPermissionOverrideAsync(userId, tenantId, permissionId, granted, grantedBy, reason)` - Define override de permissão

**Lógica de Permissão:**
1. Valida usuário ativo e não deletado
2. Busca perfis do usuário (com permissões e permissões do catálogo)
3. **Admin bypass:** se qualquer perfil for "Admin" ou "Admin Master", permite tudo
4. Filtra perfis ativos apenas
5. Coleta todas as permissões dos perfis ativos (AccessMode = "allow")
6. Coleta overrides do usuário (UserPermissionOverride)
7. Constrói lista efetiva: perfis + grants - denies
8. Verifica se a permissão solicitada está na lista efetiva

**Admin Bypass:**
```csharp
private static bool IsAdminProfile(Profile profile)
{
    return profile != null &&
           (string.Equals(profile.Name, "Admin", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(profile.Name, "Admin Master", StringComparison.OrdinalIgnoreCase));
}
```

**Código de Permissão:**
- Usa `Permission.Code` se disponível
- Fallback para `{Module}.{Action}` se Code vazio
- Resource é ignorado na verificação (usado apenas para catálogo)

**Acesso Direto a DbContext:** ✅ SIM
- Usa `AppDbContext` diretamente
- Navegações: Users, UserProfiles, Profile, ProfilePermissions, Permission, UserPermissionOverrides

**Audit Log:**
- `SetUserPermissionOverrideAsync` usa `AuditLogService.LogAsync`
- Loga criação/atualização de override

---

### 2. /auth/permissions/my ✅ ATIVO

**Arquivo:** `backend/src/OticaSaas.Api/Controllers/AuthController.cs`  
**Endpoint:** `GET /auth/permissions/my`

**Status:** ATIVO - Usa PermissionService.GetUserPermissionsAsync

**Implementação:**
```csharp
[HttpGet("permissions/my")]
[Authorize]
public async Task<IActionResult> MyPermissions(CancellationToken cancellationToken)
{
    var userId = User.FindFirst("sub")?.Value;
    var tenantId = User.FindFirst("tenant_id")?.Value;

    if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(tenantId))
    {
        return Unauthorized();
    }

    var permissionService = _serviceProvider.GetRequiredService<IPermissionService>();
    var permissions = await permissionService.GetUserPermissionsAsync(
        Guid.Parse(userId),
        Guid.Parse(tenantId));

    var permissionCodes = permissions
        .Where(p => p.Value)
        .Select(p => p.Key)
        .ToList();

    return Ok(new
    {
        data = new
        {
            permissions = permissionCodes
        }
    });
}
```

**Contrato de Resposta:**
```json
{
  "data": {
    "permissions": ["module.action", "module.action", ...]
  }
}
```

**Uso pelo Frontend:**
- Usado para carregar permissões do usuário atual
- Usado por guards, sidebar, menus
- Usado em login flow

---

### 3. /admin/permissions (Frontend Proxy) ✅ ATIVO

**Arquivo:** `app/api/admin/permissions/route.ts`

**Status:** ATIVO - Usa fallback para PERMISSION_CATALOG local

**Implementação:**
1. Tenta chamar backend `/admin/permissions`
2. Se backend retornar 404, usa fallback para PERMISSION_CATALOG local
3. Valida permissão `admin.permissions.manage` via `requirePermission(auth, "admin.permissions.manage")`
4. Retorna catálogo de permissões local (PERMISSION_CATALOG)

**Fallback Logic:**
```typescript
try {
  const { res, payload } = await fetchBackendJson({
    path: "/admin/permissions",
    method: "GET",
    query,
    requestHeaders: request.headers
  });
  if (res.ok) {
    const normalized = normalizeBackendListResult<any>({ payload, page, pageSize });
    return jsonPaged(normalized);
  }
  if (res.status !== 404) {
    return jsonBackendError({ res, payload, defaultMessage: "Falha ao carregar permissões" });
  }
} catch {
  // fallback to legacy implementation
}

const rawAuth = parseAuthFromHeaders(request.headers);
const auth = await enrichAuthWithAccess(rawAuth);

const decision = requirePermission(auth, "admin.permissions.manage");
if (!decision.allowed) {
  return jsonBackendError({
    res: new Response(null, { status: 403, statusText: "Forbidden" }),
    payload: { message: decision.reason, code: "forbidden" },
    defaultMessage: "Acesso negado"
  });
}

const items = PERMISSION_CATALOG;
return jsonPaged({ items, page, pageSize, total: items.length });
```

**PERMISSION_CATALOG:**
- Arquivo: `permissions.json` na raiz do projeto
- Contém catálogo de permissões (id, code, module, resource, action, displayName)
- Exemplos: `admin.access`, `admin.users.manage`, `finance.cash.view`, `customers.manage`, etc.

**Impacto:**
- Frontend depende de PERMISSION_CATALOG local
- Backend `/admin/permissions` está desativado (retorna 404)
- Frontend usa fallback local para mostrar catálogo de permissões

---

## Componentes Legados/Desativados

### 1. PermissionsController ❌ LEGACY_RBAC

**Arquivo:** `backend/src/OticaSaas.Api/Controllers/PermissionsController.cs`

**Status:** LEGACY_RBAC - Desativado em 26/05/2026

**Comentário:**
```csharp
// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. Controller mantido para compatibilidade mas endpoint /permissions/my está desativado.
// Futuramente refazer RBAC do zero com nova arquitetura.
```

**Endpoints Desativados:**
- `GET /permissions/my` - Comentado (não ativo)

**Rota Frontend:** `app/api/permissions/my/route.ts`
- Retorna 404 (endpoint desativado)
- Comentar: "LEGACY_RBAC - Endpoint desativado, retorna 404"

---

### 2. AdminPermissionsController ❌ LEGACY_RBAC

**Arquivo:** `backend/src/OticaSaas.Api/Controllers/AdminPermissionsController.cs`

**Status:** LEGACY_RBAC - Desativado em 26/05/2026

**Comentário:**
```csharp
// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. Controller mantido para compatibilidade mas endpoints estão desativados.
// Futuramente refazer RBAC do zero com nova arquitetura.
```

**Endpoints Desativados (Todos Comentados):**
- `GET /admin/permissions` - List permissões
- `GET /admin/permissions/{id}` - Get permissão por ID
- `POST /admin/permissions` - Criar permissão
- `PUT /admin/permissions/{id}` - Atualizar permissão
- `DELETE /admin/permissions/{id}` - Deletar permissão

**Impacto:**
- Frontend usa fallback local para PERMISSION_CATALOG
- Backend endpoints não são mais usados

---

### 3. AdminPermissionChangesController ❌ LEGACY_RBAC

**Arquivo:** `backend/src/OticaSaas.Api/Controllers/AdminPermissionChangesController.cs`

**Status:** LEGACY_RBAC - Desativado em 26/05/2026

**Comentário:**
```csharp
// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. Controller mantido para compatibilidade mas endpoints estão desativados.
// Futuramente refazer RBAC do zero com nova arquitetura.
```

**Endpoints Desativados (Todos Comentados):**
- `GET /admin/permission-changes` - List user permission overrides
- `DELETE /admin/permission-changes` - Deletar override de permissão

**Impacto:**
- Overrides de permissão ainda são gerenciados via PermissionService.SetUserPermissionOverrideAsync
- Não existe endpoint público para listar/deletar overrides
- Somente via código direto (admin) ou seed

---

### 4. PermissionMiddleware ❌ LEGACY_RBAC

**Arquivo:** `backend/src/OticaSaas.Api/Middleware/PermissionMiddleware.cs`

**Status:** LEGACY_RBAC - Desativado em 26/05/2026

**Comentário:**
```csharp
// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. Middleware mantido para compatibilidade mas não é usado no fluxo ativo.
// Futuramente refazer RBAC do zero com nova arquitetura.
```

**Implementação:**
- Adiciona permissões como claims no contexto HTTP
- Chama `permissionService.GetUserPermissionsAsync(userId, tenantId)`
- Adiciona claims "permission" para cada permissão

**Uso no Program.cs:**
```csharp
app.UseAuthentication();
// app.UseMiddleware<PermissionMiddleware>();  // COMENTADO
app.UseAuthorization();
```

**Impacto:**
- Não é usado no fluxo ativo (comentado)
- Permissões não são adicionadas como claims automaticamente

---

### 5. HasPermissionAttribute ❌ LEGACY_RBAC

**Arquivo:** `backend/src/OticaSaas.Api/Attributes/HasPermissionAttribute.cs`

**Status:** LEGACY_RBAC - Desativado em 26/05/2026

**Comentário:**
```csharp
// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. Atributo mantido para compatibilidade mas não executa validação.
// Futuramente refazer RBAC do zero com nova arquitetura.
```

**Implementação:**
- Implementa `IAsyncAuthorizationFilter`
- **Apenas verifica autenticação básica (userId e tenantId)**
- **Não valida mais permissões**
- Comentado: `var hasPermission = await permissionService.HasPermissionAsync(...)`

**Uso em Controllers:**
- **NENHUM controller usa HasPermissionAttribute**
- Busca por "HasPermission" nos controllers retornou 0 resultados

**Impacto:**
- Não é usado em nenhum lugar
- Apenas verifica autenticação básica se usado

---

### 6. /permissions/my (Frontend Proxy) ❌ LEGACY_RBAC

**Arquivo:** `app/api/permissions/my/route.ts`

**Status:** LEGACY_RBAC - Desativado em 26/05/2026

**Comentário:**
```csharp
// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. Rota proxy mantida para compatibilidade mas endpoint está desativado.
// Futuramente refazer RBAC do zero com nova arquitetura.
```

**Implementação:**
- Retorna 404 (endpoint desativado)
- Comentar: "LEGACY_RBAC - Endpoint desativado, retorna 404"

**Impacto:**
- Frontend usa `/auth/permissions/my` em vez de `/permissions/my`
- Este endpoint não é mais usado

---

## Entidades

### 1. Profile (Entity)

**Arquivo:** `backend/src/OticaSaas.Domain/Entities/Profile.cs`

**Status:** ATIVO - Usado por PermissionService

**Propriedades:**
- Id (Guid)
- TenantId (Guid) - Tenant-scoped
- Name (string)
- Status (string) - "active", "inactive"
- Type (string?)
- Hierarchy (int?)
- Permissions (List<ProfilePermission>) - Navigation
- UserProfiles (List<UserProfile>) - Navigation

**Uso:**
- PermissionService verifica se profile é "Admin" ou "Admin Master"
- Admin bypass permite tudo

---

### 2. UserProfile (Entity)

**Arquivo:** `backend/src/OticaSaas.Domain/Entities/UserProfile.cs`

**Status:** ATIVO - Usado por PermissionService

**Propriedades:**
- Id (Guid)
- TenantId (Guid) - Tenant-scoped
- UserId (Guid)
- ProfileId (Guid)
- Profile (Profile) - Navigation
- User (User) - Navigation
- CreatedAt, UpdatedAt

**Uso:**
- PermissionService busca perfis do usuário
- Navega para Profile e ProfilePermissions

---

### 3. Permission (Entity)

**Arquivo:** `backend/src/OticaSaas.Domain/Entities/Permission.cs`

**Status:** ATIVO - Usado por PermissionService e PERMISSION_CATALOG

**Propriedades:**
- Id (Guid) - GLOBAL (sem tenant)
- Code (string) - Ex: "admin.users.manage"
- Description (string?)
- Module (string) - Ex: "admin"
- Resource (string?) - Ex: "users"
- Action (string) - Ex: "manage"
- DisplayName (string?)
- SortOrder (int?)
- ProfilePermissions (List<ProfilePermission>) - Navigation

**Uso:**
- PermissionService verifica permissões
- PERMISSION_CATALOG local (permissions.json) contém catálogo de permissões
- Global (sem tenant) - catálogo é compartilhado entre tenants

---

### 4. ProfilePermission (Entity)

**Arquivo:** `backend/src/OticaSaas.Domain/Entities/ProfilePermission.cs`

**Status:** ATIVO - Usado por PermissionService

**Propriedades:**
- Id (Guid)
- TenantId (Guid) - Tenant-scoped
- ProfileId (Guid)
- PermissionId (Guid)
- AccessMode (string) - "allow" ou "deny"
- Limits (string?)
- Profile (Profile) - Navigation
- Permission (Permission) - Navigation

**Uso:**
- PermissionService coleta permissões dos perfis
- Filtra por AccessMode = "allow"

---

### 5. UserPermissionOverride (Entity)

**Arquivo:** `backend/src/OticaSaas.Domain/Entities/UserPermissionOverride.cs`

**Status:** ATIVO - Usado por PermissionService

**Propriedades:**
- Id (Guid)
- TenantId (Guid) - Tenant-scoped
- UserId (Guid)
- PermissionId (Guid)
- AccessMode (string) - "allow" ou "deny"
- Reason (string?)
- CreatedAt, CreatedBy
- UpdatedAt, UpdatedBy
- User (User) - Navigation
- Permission (Permission) - Navigation

**Uso:**
- PermissionService coleta overrides do usuário
- Grants adicionam permissão, denies removem
- Gerenciado via PermissionService.SetUserPermissionOverrideAsync
- Audit log obrigatório

---

## Endpoints Usados pelo Frontend

### Ativos ✅

1. **GET /auth/permissions/my**
   - Status: ATIVO
   - Backend: AuthController
   - Uso: Carregar permissões do usuário atual
   - Contrato: `{ data: { permissions: ["module.action", ...] } }`
   - Impacto Frontend: ALTO (usado por guards, sidebar, menus)

2. **GET /admin/permissions**
   - Status: ATIVO (frontend proxy)
   - Backend: AdminPermissionsController (retorna 404)
   - Frontend: Usa fallback para PERMISSION_CATALOG local
   - Uso: Listar catálogo de permissões
   - Impacto Frontend: MÉDIO (usado em admin de permissões)

### Desativados ❌

1. **GET /permissions/my**
   - Status: LEGACY_RBAC - Desativado
   - Backend: PermissionsController (endpoint comentado)
   - Frontend: Retorna 404
   - Uso: Nenhum

2. **GET /admin/permissions/{id}**
   - Status: LEGACY_RBAC - Desativado
   - Backend: AdminPermissionsController (endpoint comentado)
   - Uso: Nenhum

3. **POST /admin/permissions**
   - Status: LEGACY_RBAC - Desativado
   - Backend: AdminPermissionsController (endpoint comentado)
   - Frontend: Retorna erro "Não suportado no modo legado"
   - Uso: Nenhum

4. **PUT /admin/permissions/{id}**
   - Status: LEGACY_RBAC - Desativado
   - Backend: AdminPermissionsController (endpoint comentado)
   - Uso: Nenhum

5. **DELETE /admin/permissions/{id}**
   - Status: LEGACY_RBAC - Desativado
   - Backend: AdminPermissionsController (endpoint comentado)
   - Uso: Nenhum

6. **GET /admin/permission-changes**
   - Status: LEGACY_RBAC - Desativado
   - Backend: AdminPermissionChangesController (endpoint comentado)
   - Uso: Nenhum

7. **DELETE /admin/permission-changes**
   - Status: LEGACY_RBAC - Desativado
   - Backend: AdminPermissionChangesController (endpoint comentado)
   - Uso: Nenhum

---

## Acesso Direto a DbContext

### PermissionService ✅ SIM

**Acesso Direto:** SIM

**DbContext:** AppDbContext

**Navegações:**
- Users
- UserProfiles
- Profile
- ProfilePermissions
- Permission
- UserPermissionOverrides

**Risco:** MÉDIO - Acesso direto deve ser isolado em repository

---

## Lógica de Permissão Duplicada

### Não Identificado ❌

**Status:** NÃO

**Observação:**
- PermissionService é o único lugar onde lógica de permissão é implementada
- HasPermissionAttribute não valida mais permissões (apenas autenticação)
- PermissionMiddleware não é usado (comentado)
- Não há duplicação de lógica

---

## Como Permissões São Calculadas

### Por Perfil

1. Busca perfis do usuário (UserProfile)
2. Filtra perfis ativos (Status = "active")
3. Coleta ProfilePermissions onde AccessMode = "allow"
4. **Admin bypass:** se profile é "Admin" ou "Admin Master", permite tudo

### Por Override de Usuário

1. Busca UserPermissionOverride do usuário
2. Grants (AccessMode = "allow") adicionam permissão
3. Denies (AccessMode = "deny") removem permissão
4. Lógica efetiva: perfis + grants - denies

### Por Tenant

1. Todas as entidades são tenant-scoped (exceto Permission)
2. Permission é global (catálogo compartilhado)
3. ProfilePermission e UserPermissionOverride são tenant-scoped
4. Filtragem por TenantId em todas as queries

### Por Usuário

1. Filtra por UserId em UserProfile e UserPermissionOverride
2. Valida usuário ativo (Status = "active", DeletedAt = null)
3. Valida usuário existe

---

## Como /auth/permissions/my Funciona

### Fluxo

1. Frontend chama `GET /auth/permissions/my`
2. AuthController extrai userId e tenantId do JWT
3. Chama `PermissionService.GetUserPermissionsAsync(userId, tenantId)`
4. PermissionService:
   - Valida usuário ativo
   - Busca perfis do usuário
   - Admin bypass: se Admin, retorna TODAS as permissões do catálogo
   - Coleta permissões dos perfis
   - Aplica overrides (grants/denies)
   - Remove denies (retorna apenas permissões efetivas)
5. Retorna Dictionary<string, bool> onde key = PermissionCode, value = true
6. AuthController filtra onde value = true e extrai keys
7. Retorna `{ data: { permissions: ["module.action", ...] } }`

### Admin Bypass

```csharp
foreach (var up in userProfiles)
{
    if (up.Profile != null && IsAdminProfile(up.Profile))
    {
        var allPermissions = await _context.Permissions
            .AsNoTracking()
            .Where(p => !string.IsNullOrEmpty(p.Code))
            .ToListAsync();

        foreach (var perm in allPermissions)
        {
            result[perm.Code] = true;
        }

        return result;
    }
}
```

---

## Como HasPermissionAttribute Funciona

### Status: LEGACY_RBAC - Desativado

**Comportamento Atual:**
- **Apenas verifica autenticação básica (userId e tenantId)**
- **Não valida mais permissões**
- Se não autenticado, retorna 401
- Se autenticado, permite (não valida permissão)

**Código Comentado:**
```csharp
// LEGACY_RBAC - Não valida mais permissões, apenas autenticação
// Comentado: var hasPermission = await permissionService.HasPermissionAsync(...)
// Comentado: if (!hasPermission) { context.Result = 403; }
```

**Uso:** NENHUM controller usa HasPermissionAttribute

---

## PermissionMiddleware Está Realmente Desativado?

### Status: SIM ❌

**Program.cs:**
```csharp
app.UseAuthentication();
// app.UseMiddleware<PermissionMiddleware>();  // COMENTADO
app.UseAuthorization();
```

**Confirmado:** PermissionMiddleware está comentado e não é usado no fluxo ativo

---

## Riscos de Regressão

### Alto Risco 🔴

1. **PermissionService**
   - **Risco:** ALTO
   - **Motivo:** Usado por AuthController para /auth/permissions/my
   - **Impacto Frontend:** ALTO (guards, sidebar, menus dependem disso)
   - **Acesso Direto DbContext:** SIM
   - **Recomendação:** Isolar em repository antes de refatorar

2. **/auth/permissions/my**
   - **Risco:** ALTO
   - **Motivo:** Endpoint crítico para frontend
   - **Impacto Frontend:** ALTO (usado em login, guards, sidebar, menus)
   - **Recomendação:** Não alterar contrato de resposta

### Médio Risco 🟡

3. **PERMISSION_CATALOG (permissions.json)**
   - **Risco:** MÉDIO
   - **Motivo:** Frontend depende deste arquivo local
   - **Impacto Frontend:** MÉDIO (usado em admin de permissões)
   - **Recomendação:** Migrar para backend endpoint ou manter sincronizado

4. **UserPermissionOverride**
   - **Risco:** MÉDIO
   - **Motivo:** Gerenciado via PermissionService.SetUserPermissionOverrideAsync
   - **Impacto Frontend:** BAIXO (só via admin)
   - **Recomendação:** Criar endpoint público para listar/deletar overrides

### Baixo Risco 🟢

5. **PermissionsController (LEGACY_RBAC)**
   - **Risco:** BAIXO
   - **Motivo:** Endpoint desativado
   - **Impacto Frontend:** NENHUM
   - **Recomendação:** Pode ser removido

6. **AdminPermissionsController (LEGACY_RBAC)**
   - **Risco:** BAIXO
   - **Motivo:** Endpoints desativados
   - **Impacto Frontend:** BAIXO (frontend usa fallback local)
   - **Recomendação:** Pode ser removido

7. **AdminPermissionChangesController (LEGACY_RBAC)**
   - **Risco:** BAIXO
   - **Motivo:** Endpoints desativados
   - **Impacto Frontend:** NENHUM
   - **Recomendação:** Pode ser removido

8. **PermissionMiddleware (LEGACY_RBAC)**
   - **Risco:** BAIXO
   - **Motivo:** Não é usado (comentado)
   - **Impacto Frontend:** NENHUM
   - **Recomendação:** Pode ser removido

9. **HasPermissionAttribute (LEGACY_RBAC)**
   - **Risco:** BAIXO
   - **Motivo:** Não é usado em nenhum controller
   - **Impacto Frontend:** NENHUM
   - **Recomendação:** Pode ser removido

---

## Recomendações

### Sprint 10B.1 - PermissionService Interno (Recomendado)

**Objetivo:** Refatorar PermissionService seguindo padrão CQRS

**Componentes:**
- Criar DTOs: PermissionDto, UserPermissionOverrideDto
- Criar Queries: GetUserPermissionsQuery, HasPermissionQuery
- Criar Commands: SetUserPermissionOverrideCommand
- Criar Handlers: GetUserPermissionsQueryHandler, HasPermissionQueryHandler, SetUserPermissionOverrideCommandHandler
- Criar Repository: PermissionRepository, UserPermissionOverrideRepository
- Isolar DbContext em repositories

**Risco:** MÉDIO
**Impacto Frontend:** BAIXO (contrato mantido)

---

### Sprint 10B.2 - Controllers Administrativos de Permissões (Opcional)

**Objetivo:** Reativar ou remover AdminPermissionsController e AdminPermissionChangesController

**Opções:**
1. **Reativar com CQRS:** Criar endpoints para gerenciar permissões e overrides
2. **Remover completamente:** Deletar controllers legados

**Risco:** BAIXO
**Impacto Frontend:** BAIXO (frontend usa fallback local)

---

### Sprint 10B.3 - Remoção/Documentação de Legado (Recomendado)

**Objetivo:** Remover componentes legados desativados

**Componentes a Remover:**
- PermissionsController
- AdminPermissionsController
- AdminPermissionChangesController
- PermissionMiddleware
- HasPermissionAttribute

**Documentação:**
- Atualizar documentação para explicar que RBAC por permissões foi desativado
- Documentar que PermissionService é o único mecanismo ativo

**Risco:** BAIXO
**Impacto Frontend:** NENHUM

---

## Proposta de Sprint 10B-Refactor em Etapas

### Etapa 1: PermissionService Interno (Sprint 10B.1)

**Prioridade:** ALTA

**Tarefas:**
1. Criar PermissionRepository (isolar DbContext)
2. Criar UserPermissionOverrideRepository (isolar DbContext)
3. Criar DTOs (PermissionDto, UserPermissionOverrideDto)
4. Criar Queries (GetUserPermissionsQuery, HasPermissionQuery)
5. Criar Commands (SetUserPermissionOverrideCommand)
6. Criar Handlers
7. Atualizar PermissionService para usar repositories
8. Atualizar AuthController para usar queries
9. Testar /auth/permissions/my
10. Validar login, guards, sidebar

**Critério de Aceite:**
- PermissionService não usa DbContext diretamente
- AuthController usa IQueryDispatcher
- /auth/permissions/my mantém contrato
- Build verde
- Frontend funcional

---

### Etapa 2: Reativar ou Remover AdminPermissionsController (Sprint 10B.2)

**Prioridade:** MÉDIA

**Opção A: Reativar com CQRS**
1. Criar Queries (ListPermissionsQuery, GetPermissionQuery)
2. Criar Commands (CreatePermissionCommand, UpdatePermissionCommand, DeletePermissionCommand)
3. Criar Handlers
4. Criar Repository: PermissionCatalogRepository
5. Refatorar AdminPermissionsController
6. Atualizar frontend para usar backend em vez de fallback local

**Opção B: Remover**
1. Deletar AdminPermissionsController
2. Documentar que frontend usa PERMISSION_CATALOG local

**Critério de Aceite:**
- Build verde
- Frontend funcional
- Documentação atualizada

---

### Etapa 3: Remover Legado (Sprint 10B.3)

**Prioridade:** BAIXA

**Tarefas:**
1. Deletar PermissionsController
2. Deletar AdminPermissionsController (se opção B escolhida)
3. Deletar AdminPermissionChangesController
4. Deletar PermissionMiddleware
5. Deletar HasPermissionAttribute
6. Remover DI registrations no Program.cs
7. Atualizar documentação

**Critério de Aceite:**
- Build verde
- Legado removido
- Documentação atualizada

---

## Conclusão

Sprint 10B - Permissions/RBAC Assessment foi **COMPLETADA COM SUCESSO**.

**Resultados:**
- ✅ PermissionService mapeado (ATIVO)
- ✅ PermissionsController mapeado (LEGACY_RBAC, desativado)
- ✅ AdminPermissionsController mapeado (LEGACY_RBAC, desativado)
- ✅ AdminPermissionChangesController mapeado (LEGACY_RBAC, desativado)
- ✅ PermissionMiddleware mapeado (LEGACY_RBAC, desativado)
- ✅ HasPermissionAttribute mapeado (LEGACY_RBAC, desativado)
- ✅ /auth/permissions/my mapeado (ATIVO)
- ✅ /permissions/my mapeado (LEGACY_RBAC, desativado)
- ✅ /admin/permissions mapeado (ATIVO com fallback local)
- ✅ Entidades mapeadas
- ✅ Endpoints usados pelo frontend mapeados
- ✅ Riscos de regressão mapeados

**Status:** ✅ COMPLETADA
**Próximo Passo:** Aguardar aprovação para iniciar Sprint 10B.1 (PermissionService Interno) ou Sprint 10B.3 (Remoção de Legado)
