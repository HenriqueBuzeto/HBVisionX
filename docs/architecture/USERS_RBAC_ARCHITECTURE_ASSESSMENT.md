# Users/RBAC Architecture Assessment

**Created:** 2026-06-02  
**Sprint:** 10 - Users/RBAC Architecture Assessment  
**Type:** Architecture Assessment  
**Status:** READY FOR REFACTORING PLANNING  

---

## Objective

Mapear completamente Users/RBAC antes de qualquer refatoração. Nenhuma alteração funcional nesta etapa.

---

## Escopo

### Incluído ✅
- AuthController (login, refresh, logout, me, permissions, signup-v2)
- AdminUsersController (list, get users)
- AdminSecurityPoliciesController (list, update, delete policies)
- AdminSessionsController (list, revoke sessions)
- AdminSellerProfilesController (list, get, create, update, delete seller profiles)
- PermissionService (has permission, get user permissions, set override)
- JwtTokenService (create access token, create refresh token)
- HasPermissionAttribute (LEGACY_RBAC - desativado)
- PermissionMiddleware (LEGACY_RBAC - desativado)
- AdminPermissionsController (LEGACY_RBAC - desativado)
- AdminPermissionChangesController (LEGACY_RBAC - desativado)
- PermissionsController (LEGACY_RBAC - desativado)

### Excluído ❌
- Sales
- Stock
- Customers
- Fiscal emissão
- Finance
- CRM
- Billing
- Branches (já refatorado na Sprint 9B)
- Settings (já refatorado na Sprint 9A)

---

## Controllers Mapeados

### 1. AuthController ⚠️ CRÍTICO

**Endpoints:**
- `POST /auth/test` - Test endpoint (AllowAnonymous)
- `POST /auth/login` - Login (AllowAnonymous)
- `POST /auth/refresh` - Refresh token (AllowAnonymous)
- `POST /auth/logout` - Logout (Authorize)
- `GET /auth/me` - Get current user info (Authorize)
- `GET /auth/permissions/my` - Get user permissions (Authorize)
- `POST /auth/signup-v2` - Signup with tenant creation (AllowAnonymous)

**Problemas:**
- Acesso direto a AppDbContext
- Lógica de role hardcoded em 3 endpoints (login, refresh, me)
- Determina role baseado em UserProfile.Profile.Name (hardcoded: Admin, Admin Master, Gerente, Financeiro, Fiscal, Vendedor, Caixa, Balconista, Supervisor, Auditor, Leitura)
- Usa TenantUserResolver (deveria usar ICurrentTenant)
- DTOs inline (LoginRequest, RefreshRequest, LogoutRequest, SignupV2Request)
- Signup-v2 cria Tenant, Branch, User, RefreshToken em transação não atômica (múltiplos SaveChangesAsync)
- CNPJ validation inline (deveria ser service/validator)
- Phone/CNPJ/CPF normalization inline (deveria ser service)

**Dependências:**
- AppDbContext
- JwtTokenService
- IServiceProvider (para PermissionService)
- PermissionService (via IServiceProvider)
- PasswordHasher (BCrypt)

**Tenant/Branch Scope:**
- Login: usa User.TenantId do banco
- Refresh: usa RefreshToken.TenantId
- Me: usa claims (sub, tenant_id)
- Permissions/my: usa claims (sub, tenant_id)
- Signup-v2: cria Tenant e Branch Matriz

**PrimaryBranchId:**
- Login: retorna user.PrimaryBranchId?.ToString() ?? "Matriz"
- Me: retorna user.PrimaryBranchId?.ToString() ?? "Matriz"
- Signup-v2: define user.PrimaryBranchId = branch.Id (Branch Matriz)

**Impacto Frontend:**
- **ALTO** - Login é o primeiro endpoint chamado pelo frontend
- **ALTO** - /auth/me é usado para sidebar, guards, routing
- **ALTO** - /auth/permissions/my é usado para guards, menus
- **MÉDIO** - /auth/refresh é usado para auto-refresh de token
- **BAIXO** - /auth/logout é usado para logout

---

### 2. AdminUsersController

**Endpoints:**
- `GET /admin/users` - List users (Authorize)
- `GET /admin/users/{id}` - Get user by ID (Authorize)

**Problemas:**
- Acesso direto a AppDbContext
- Usa TenantUserResolver (deveria usar ICurrentTenant)
- DTOs inline (retorna User entity diretamente)
- Paginação inline (page, pageSize)
- Search inline (q, status)
- Sem validação de entrada

**Dependências:**
- AppDbContext
- TenantUserResolver

**Tenant/Branch Scope:**
- Usa TenantUserResolver para filtrar por TenantId
- Filtra por DeletedAt == null

**PrimaryBranchId:**
- Retorna User entity com PrimaryBranchId

**Impacto Frontend:**
- **MÉDIO** - Usado em admin/users para listagem de usuários
- **BAIXO** - Não afeta login/sidebar/guards

---

### 3. AdminPermissionsController ❌ LEGACY_RBAC

**Status:** DESATIVADO (26/05/2026)
**Comentário:** "Sistema desativou RBAC por permissões. Controller mantido para compatibilidade mas endpoints estão desativados. Futuramente refazer RBAC do zero com nova arquitetura."

**Endpoints (comentados):**
- `GET /admin/permissions` - List permissions
- `GET /admin/permissions/{id}` - Get permission by ID
- `POST /admin/permissions` - Create permission
- `PUT /admin/permissions/{id}` - Update permission
- `DELETE /admin/permissions/{id}` - Delete permission

**Problemas:**
- DESATIVADO - não afeta fluxo atual
- Acesso direto a AppDbContext
- DTOs inline (CreatePermissionRequest, UpdatePermissionRequest)

**Dependências:**
- AppDbContext
- TenantUserResolver (não usado, controller comentado)

**Impacto Frontend:**
- **NENHUM** - desativado

---

### 4. AdminPermissionChangesController ❌ LEGACY_RBAC

**Status:** DESATIVADO (26/05/2026)
**Comentário:** "Sistema desativou RBAC por permissões. Controller mantido para compatibilidade mas endpoints estão desativados. Futuramente refazer RBAC do zero com nova arquitetura."

**Endpoints (comentados):**
- `GET /admin/permission-changes` - List permission overrides
- `DELETE /admin/permission-changes` - Delete permission override

**Problemas:**
- DESATIVADO - não afeta fluxo atual
- Acesso direto a AppDbContext
- Usa TenantUserResolver

**Dependências:**
- AppDbContext
- TenantUserResolver

**Impacto Frontend:**
- **NENHUM** - desativado

---

### 5. AdminSecurityPoliciesController

**Endpoints:**
- `GET /admin/security-policies` - List security policies (Authorize)
- `PUT /admin/security-policies` - Update security policy (Authorize)
- `DELETE /admin/security-policies` - Delete security policy (Authorize)

**Problemas:**
- Acesso direto a AppDbContext
- Usa TenantUserResolver (deveria usar ICurrentTenant)
- DTOs inline (UpdateSecurityPolicyRequest)
- Sem validação de entrada
- Delete endpoint remove policy sem criar nova (deveria reset para defaults)

**Dependências:**
- AppDbContext
- TenantUserResolver

**Tenant/Branch Scope:**
- Usa TenantUserResolver para filtrar por TenantId

**PrimaryBranchId:**
- Não usa

**Impacto Frontend:**
- **BAIXO** - Usado em admin/security-policies para configuração
- **BAIXO** - Não afeta login/sidebar/guards

---

### 6. AdminSessionsController

**Endpoints:**
- `GET /admin/sessions` - List refresh tokens (Authorize)
- `DELETE /admin/sessions/{id}` - Revoke session (Authorize)

**Problemas:**
- Acesso direto a AppDbContext
- Usa TenantUserResolver (deveria usar ICurrentTenant)
- DTOs inline (retorna RefreshToken entity diretamente)
- Paginação inline (page, pageSize)

**Dependências:**
- AppDbContext
- TenantUserResolver

**Tenant/Branch Scope:**
- Usa TenantUserResolver para filtrar por TenantId
- Filtra por RevokedAt == null

**PrimaryBranchId:**
- Não usa

**Impacto Frontend:**
- **BAIXO** - Usado em admin/sessions para gerenciar sessões
- **BAIXO** - Não afeta login/sidebar/guards

---

### 7. AdminSellerProfilesController

**Endpoints:**
- `GET /admin/seller-profiles` - List seller profiles (Authorize)
- `GET /admin/seller-profiles/{id}` - Get seller profile by ID (Authorize)
- `POST /admin/seller-profiles` - Create seller profile (Authorize)
- `PUT /admin/seller-profiles/{id}` - Update seller profile (Authorize)
- `DELETE /admin/seller-profiles/{id}` - Delete seller profile (Authorize)

**Problemas:**
- Acesso direto a AppDbContext
- Usa TenantUserResolver (deveria usar ICurrentTenant)
- DTOs inline (CreateSellerProfileRequest, UpdateSellerProfileRequest)
- Retorna SellerProfile entity diretamente
- Sem validação de entrada
- Verifica se já existe profile para usuário (deveria ser validator)

**Dependências:**
- AppDbContext
- TenantUserResolver

**Tenant/Branch Scope:**
- Usa TenantUserResolver para filtrar por TenantId

**PrimaryBranchId:**
- Não usa

**Impacto Frontend:**
- **MÉDIO** - Usado em admin/seller-profiles para gerenciar vendedores
- **BAIXO** - Não afeta login/sidebar/guards

---

### 8. PermissionsController ❌ LEGACY_RBAC

**Status:** DESATIVADO (26/05/2026)
**Comentário:** "Sistema desativou RBAC por permissões. Controller mantido para compatibilidade mas endpoint /permissions/my está desativado. Futuramente refazer RBAC do zero com nova arquitetura."

**Endpoints (comentados):**
- `GET /permissions/my` - Get user permissions (Authorize)

**Problemas:**
- DESATIVADO - não afeta fluxo atual
- Acesso direto a AppDbContext
- Usa IPermissionService

**Dependências:**
- AppDbContext
- IPermissionService

**Impacto Frontend:**
- **NENHUM** - desativado (frontend usa /auth/permissions/my)

---

## Services Mapeados

### 1. PermissionService ⚠️ COMPLEXO

**Métodos:**
- `HasPermissionAsync(userId, tenantId, module, resource, action)` - Verifica permissão específica
- `GetUserPermissionsAsync(userId, tenantId)` - Retorna todas as permissões do usuário
- `SetUserPermissionOverrideAsync(userId, tenantId, permissionId, granted, grantedBy, reason)` - Define override de permissão

**Problemas:**
- Acesso direto a AppDbContext
- Lógica complexa de permissões:
  - Admin bypass (se perfil for "Admin" ou "Admin Master", permite tudo)
  - Perfis ativos apenas
  - Permissões dos perfis (ProfilePermission)
  - Overrides do usuário (UserPermissionOverride)
  - Combinação: perfis + grants - denies
- Hardcoded: "Admin", "Admin Master" como admin profiles
- Usa AuditLogService para log de overrides
- Sem CQRS
- Sem validação de entrada

**Dependências:**
- AppDbContext
- AuditLogService

**Tenant/Branch Scope:**
- Filtra por UserId e TenantId
- Não usa BranchId

**PrimaryBranchId:**
- Não usa

**Impacto Frontend:**
- **ALTO** - Usado por /auth/permissions/my
- **ALTO** - Frontend depende de permissões para guards, menus
- **MÉDIO** - HasPermissionAttribute usa (mas está desativado)

---

### 2. JwtTokenService ⚠️ CRÍTICO

**Métodos:**
- `CreateAccessToken(userId, tenantId, email, role)` - Cria JWT access token
- `CreateRefreshToken()` - Cria refresh token (static)

**Problemas:**
- Configuration inline (Jwt:Issuer, Jwt:Audience, Jwt:SigningKey)
- Access token expira em 15 minutos (hardcoded)
- Refresh token não tem validação de formato
- Sem CQRS
- Sem validação de entrada

**Claims do Token:**
- sub (userId)
- tenant_id (tenantId)
- email (email)
- role (role, se fornecido)

**Dependências:**
- IConfiguration

**Tenant/Branch Scope:**
- Usa TenantId do token

**PrimaryBranchId:**
- Não incluído no token

**Impacto Frontend:**
- **CRÍTICO** - Frontend depende de JWT para autenticação
- **CRÍTICO** - Claims (sub, tenant_id, role) são usados por guards, routing
- **CRÍTICO** - Refresh token é usado para auto-refresh

---

## Middleware/Attributes Mapeados

### 1. PermissionMiddleware ❌ LEGACY_RBAC

**Status:** DESATIVADO (26/05/2026)
**Comentário:** "Sistema desativou RBAC por permissões. Middleware mantido para compatibilidade mas não é usado no fluxo ativo. Futuramente refazer RBAC do zero com nova arquitetura."

**Funcionalidade:**
- Adiciona permissões como claims no contexto HTTP
- Usa IPermissionService.GetUserPermissionsAsync

**Problemas:**
- DESATIVADO - não afeta fluxo atual
- Não registrado em Program.cs

**Dependências:**
- IPermissionService

**Impacto Frontend:**
- **NENHUM** - desativado

---

### 2. HasPermissionAttribute ❌ LEGACY_RBAC

**Status:** DESATIVADO (26/05/2026)
**Comentário:** "Sistema desativou RBAC por permissões. Atributo mantido para compatibilidade mas não executa validação. Futuramente refazer RBAC do zero com nova arquitetura."

**Funcionalidade:**
- Atributo para validar permissões em controllers/actions
- Verifica autenticação básica (userId e tenantId)
- **NÃO** valida mais permissões (comentado)

**Problemas:**
- DESATIVADO - não afeta fluxo atual
- IPermissionService injetado mas não usado

**Dependências:**
- IPermissionService (não usado)

**Impacto Frontend:**
- **NENHUM** - desativado

---

## Entidades Mapeadas

### 1. User

**Campos:**
- Id, TenantId (herdado de TenantEntity)
- Email, Name, FirstName, LastName, SecondaryEmail, Username, DisplayName
- Phone, Cpf, InternalCode, AvatarUrl
- JobTitle, Department
- **PrimaryBranchId** ⚠️
- IsPdvUser, IsBackofficeUser
- PasswordHash, MustChangePassword, PasswordExpiresAt
- MfaEnabled, PinHash, SupervisorCodeHash
- IsLocked, LockedReason
- LastLoginAt, InvalidLoginAttempts
- Status, CreatedAt, CreatedBy, UpdatedAt, UpdatedBy, DeletedAt
- UserProfiles (ICollection)

**Relações:**
- UserProfile (ICollection)

**Tenant/Branch Scope:**
- TenantId (herdado de TenantEntity)
- PrimaryBranchId (opcional)

**PrimaryBranchId:**
- Usado para determinar filial principal do usuário
- Retornado em /auth/login e /auth/me

---

### 2. Profile

**Campos:**
- Id, TenantId (herdado de TenantEntity)
- Status, Type, HierarchyLevel, IsSystem, RequiresApprovalForSensitiveActions
- InheritsProfileId
- Name, Description, Notes
- CreatedAt, UpdatedAt
- ProfilePermissions (ICollection)
- UserProfiles (ICollection)

**Relações:**
- ProfilePermission (ICollection)
- UserProfile (ICollection)

**Tenant/Branch Scope:**
- TenantId (herdado de TenantEntity)

**PrimaryBranchId:**
- Não usa

---

### 3. UserProfile

**Campos:**
- TenantId, UserId, ProfileId
- CreatedAt
- User, Profile

**Relações:**
- User
- Profile

**Tenant/Branch Scope:**
- TenantId

**PrimaryBranchId:**
- Não usa

---

### 4. Permission

**Campos:**
- Id (BaseEntity)
- Code, Description
- Module, Resource, Action, DisplayName, SortOrder
- ProfilePermissions (ICollection)

**Relações:**
- ProfilePermission (ICollection)

**Tenant/Branch Scope:**
- Global (sem TenantId)

**PrimaryBranchId:**
- Não usa

---

### 5. ProfilePermission

**Campos:**
- TenantId, ProfileId, PermissionId
- AccessMode (default "allow"), LimitValue, LimitPayload
- Profile, Permission

**Relações:**
- Profile
- Permission

**Tenant/Branch Scope:**
- TenantId

**PrimaryBranchId:**
- Não usa

---

### 6. UserPermissionOverride

**Campos:**
- TenantId, UserId, PermissionId
- AccessMode (default "deny"), LimitValue, LimitPayload, Reason
- CreatedAt, CreatedBy, UpdatedAt, UpdatedBy
- User, Permission

**Relações:**
- User
- Permission

**Tenant/Branch Scope:**
- TenantId, UserId

**PrimaryBranchId:**
- Não usa

---

### 7. SellerProfile

**Campos:**
- Id, TenantId (herdado de TenantEntity)
- UserId
- CommissionPercent, MonthlyGoalAmount, Notes
- Avatar, Role, SupervisorId, Status, Color
- Ranking, KpiMonthlySales, KpiMonthlyCommission, KpiMonthlyDeals, KpiGoalAchievedPercent
- CreatedAt, UpdatedAt
- User, Supervisor

**Relações:**
- User
- Supervisor (SellerProfile)

**Tenant/Branch Scope:**
- TenantId (herdado de TenantEntity)

**PrimaryBranchId:**
- Não usa

---

### 8. RefreshToken

**Campos:**
- Id (BaseEntity)
- TenantId, UserId
- TokenHash, ExpiresAt, RevokedAt, CreatedAt
- User

**Relações:**
- User

**Tenant/Branch Scope:**
- TenantId, UserId

**PrimaryBranchId:**
- Não usa

---

### 9. SecurityPolicy

**Campos:**
- TenantId
- PasswordMinLength, PasswordRequireUpper, PasswordRequireLower, PasswordRequireDigit, PasswordRequireSpecial
- PasswordExpiryDays
- LockoutAttempts, SessionIdleMinutes, MfaRequired
- CreatedAt, UpdatedAt

**Relações:**
- Nenhuma

**Tenant/Branch Scope:**
- TenantId

**PrimaryBranchId:**
- Não usa

---

## JWT Rules

### Access Token
- **Expiration:** 15 minutos (hardcoded em JwtTokenService)
- **Claims:**
  - sub (userId)
  - tenant_id (tenantId)
  - email (email)
  - role (role, se fornecido)
- **Issuer:** Jwt:Issuer (config)
- **Audience:** Jwt:Audience (config)
- **SigningKey:** Jwt:SigningKey (config)

### Refresh Token
- **Expiration:** 14 dias (hardcoded em AuthController)
- **Format:** Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N")
- **Storage:** RefreshToken entity (TokenHash)
- **Revocation:** RevokedAt field

### Role Determination
**Hardcoded em AuthController (login, refresh, me):**
- "Admin" ou "Admin Master" → "administrador"
- "Gerente" → "gerente"
- "Financeiro" → "financeiro"
- "Fiscal" → "fiscal"
- "Vendedor" → "vendedor"
- "Caixa" → "caixa"
- "Balconista" → "recepcao"
- "Supervisor" → "supervisor"
- "Auditor" → "auditor"
- "Leitura" → "leitura"
- Default → "atendimento"

**Fonte:** UserProfile.Profile.Name

---

## Permissões por Profile

### ProfilePermissions
- Tabela de junção entre Profile e Permission
- AccessMode: "allow" (default) ou "deny"
- LimitValue, LimitPayload: para limites específicos
- Tenant-scoped (TenantId)

### UserPermissionOverrides
- Tabela de overrides por usuário
- AccessMode: "deny" (default) ou "allow"
- Reason: motivo do override
- Tenant-scoped (TenantId, UserId)
- Audit log obrigatório (via AuditLogService)

### PermissionService Logic
1. Admin bypass: se perfil for "Admin" ou "Admin Master", permite tudo
2. Perfis ativos apenas
3. Permissões dos perfis (ProfilePermission com AccessMode = "allow")
4. Overrides do usuário (UserPermissionOverride)
5. Combinação: perfis + grants - denies

---

## Tenant/Branch Scope

### Tenant Isolation
- **User:** Tenant-scoped (TenantId)
- **UserProfile:** Tenant-scoped (TenantId)
- **Profile:** Tenant-scoped (TenantId)
- **ProfilePermission:** Tenant-scoped (TenantId)
- **UserPermissionOverride:** Tenant-scoped (TenantId, UserId)
- **SellerProfile:** Tenant-scoped (TenantId)
- **RefreshToken:** Tenant-scoped (TenantId, UserId)
- **SecurityPolicy:** Tenant-scoped (TenantId)
- **Permission:** Global (sem TenantId)

### Branch Scope
- **User:** PrimaryBranchId (opcional)
- **UserProfile:** não usa BranchId
- **Profile:** não usa BranchId
- **ProfilePermission:** não usa BranchId
- **UserPermissionOverride:** não usa BranchId
- **SellerProfile:** não usa BranchId
- **RefreshToken:** não usa BranchId
- **SecurityPolicy:** não usa BranchId
- **Permission:** não usa BranchId

### TenantUserResolver vs ICurrentTenant
- **AuthController:** usa User.TenantId do banco (login), RefreshToken.TenantId (refresh), claims (me)
- **AdminUsersController:** usa TenantUserResolver
- **AdminSecurityPoliciesController:** usa TenantUserResolver
- **AdminSessionsController:** usa TenantUserResolver
- **AdminSellerProfilesController:** usa TenantUserResolver
- **Padrão estabelecido:** usar ICurrentTenant (já usado em Settings, Customers, Stock, Sales, Branches)

---

## PrimaryBranchId

### Usage
- **User.PrimaryBranchId:** filial principal do usuário
- **Auth/login:** retorna user.PrimaryBranchId?.ToString() ?? "Matriz"
- **Auth/me:** retorna user.PrimaryBranchId?.ToString() ?? "Matriz"
- **Auth/signup-v2:** define user.PrimaryBranchId = branch.Id (Branch Matriz)

### Preservation
- ✅ Preservado em Sprint 9B (Branches refactoring)
- ⚠️ Não incluído no JWT token (apenas tenant_id, sub, email, role)
- ⚠️ BranchScopeResolver usa PrimaryBranchId como fallback quando X-Branch-Id não está presente

### Future Considerations
- Possível necessidade de incluir PrimaryBranchId no JWT para evitar consultas ao banco
- Possível necessidade de validar PrimaryBranchId em endpoints que usam BranchScopeResolver

---

## Riscos de Regressão

### 1. AuthController ⚠️ CRÍTICO
- **Risco:** Quebrar login, refresh, logout
- **Impacto Frontend:** ALTO - sidebar, guards, routing dependem de /auth/me e /auth/permissions/my
- **Dependências:** JwtTokenService, PermissionService, AppDbContext
- **Recomendação:** NÃO refatorar nesta sprint. Deixar para Sprint 10C (Auth) se necessário

### 2. PermissionService ⚠️ ALTO
- **Risco:** Quebrar guards, menus, permissões
- **Impacto Frontend:** ALTO - guards dependem de /auth/permissions/my
- **Dependências:** AppDbContext, AuditLogService
- **Recomendação:** NÃO refatorar nesta sprint. Deixar para Sprint 10B (Permissions/RBAC)

### 3. JwtTokenService ⚠️ CRÍTICO
- **Risco:** Quebrar autenticação completa
- **Impacto Frontend:** CRÍTICO - todos os endpoints dependem de JWT
- **Dependências:** IConfiguration
- **Recomendação:** NÃO refatorar nesta sprint. Deixar para Sprint 10C (Auth) se necessário

### 4. AdminUsersController ⚠️ MÉDIO
- **Risco:** Quebrar listagem de usuários no admin
- **Impacto Frontend:** MÉDIO - admin/users
- **Dependências:** AppDbContext, TenantUserResolver
- **Recomendação:** Pode refatorar em Sprint 10A (Users)

### 5. AdminSecurityPoliciesController ⚠️ BAIXO
- **Risco:** Quebrar configuração de políticas de segurança
- **Impacto Frontend:** BAIXO - admin/security-policies
- **Dependências:** AppDbContext, TenantUserResolver
- **Recomendação:** Pode refatorar em Sprint 10A (Users) ou Sprint 10B (Permissions/RBAC)

### 6. AdminSessionsController ⚠️ BAIXO
- **Risco:** Quebrar gerenciamento de sessões
- **Impacto Frontend:** BAIXO - admin/sessions
- **Dependências:** AppDbContext, TenantUserResolver
- **Recomendação:** Pode refatorar em Sprint 10A (Users)

### 7. AdminSellerProfilesController ⚠️ MÉDIO
- **Risco:** Quebrar gerenciamento de vendedores
- **Impacto Frontend:** MÉDIO - admin/seller-profiles
- **Dependências:** AppDbContext, TenantUserResolver
- **Recomendação:** Pode refatorar em Sprint 10A (Users)

### 8. Legacy RBAC ⚠️ BAIXO
- **Status:** DESATIVADO
- **Risco:** NENHUM (não afeta fluxo atual)
- **Impacto Frontend:** NENHUM
- **Recomendação:** Deixar desativado. Remover em Sprint 10B (Permissions/RBAC) se necessário

---

## Classificação

### 1. Auth ⚠️ NÃO MEXER AGORA

**Componentes:**
- AuthController (login, refresh, logout, me, permissions/my, signup-v2)
- JwtTokenService (create access token, create refresh token)

**Motivo:**
- CRÍTICO para funcionamento do sistema
- Impacto Frontend: CRÍTICO
- Quebrar Auth quebraria login, sidebar, guards, routing
- Lógica complexa de role determination (hardcoded)
- Lógica complexa de JWT (claims, expiration)

**Recomendação:**
- Sprint 10C (Auth) - somente se necessário
- Deixar para último após Users e Permissions/RBAC estarem refatorados
- Considerar refatorar role determination (hardcoded → dinâmico)
- Considerar incluir PrimaryBranchId no JWT

---

### 2. Users ✅ PODE REFACTORAR

**Componentes:**
- AdminUsersController (list, get users)
- AdminSessionsController (list, revoke sessions)
- AdminSellerProfilesController (list, get, create, update, delete seller profiles)
- User entity
- SellerProfile entity
- RefreshToken entity
- SecurityPolicy entity

**Motivo:**
- Impacto Frontend: BAIXO a MÉDIO
- Não afeta login, sidebar, guards, routing
- Padrão similar a Branches (Sprint 9B)
- Já tem TenantUserResolver → pode substituir por ICurrentTenant
- DbContext direto → pode usar CQRS

**Recomendação:**
- Sprint 10A (Users)
- Refatorar na ordem: AdminUsersController → AdminSessionsController → AdminSellerProfilesController
- Criar DTOs, Commands, Queries, Handlers, Validators, Repositories
- Substituir TenantUserResolver por ICurrentTenant
- Preservar PrimaryBranchId em User entity

---

### 3. Permissions/RBAC ⚠️ CUIDADO

**Componentes:**
- PermissionService (has permission, get user permissions, set override)
- Profile entity
- UserProfile entity
- Permission entity
- ProfilePermission entity
- UserPermissionOverride entity
- AdminSecurityPoliciesController (list, update, delete policies)
- Legacy RBAC (AdminPermissionsController, AdminPermissionChangesController, PermissionsController, PermissionMiddleware, HasPermissionAttribute)

**Motivo:**
- Impacto Frontend: ALTO
- Quebrar PermissionService quebraria guards, menus
- Lógica complexa de permissões (admin bypass, perfis, overrides)
- Legacy RBAC desativado mas mantido para compatibilidade

**Recomendação:**
- Sprint 10B (Permissions/RBAC)
- Refatorar PermissionService com CQRS
- Refatorar AdminSecurityPoliciesController com CQRS
- Remover Legacy RBAC (AdminPermissionsController, AdminPermissionChangesController, PermissionsController, PermissionMiddleware, HasPermissionAttribute)
- Preservar lógica de permissões (admin bypass, perfis, overrides)
- Considerar refatorar role determination (hardcoded → dinâmico)

---

### 4. Frontend Impact ⚠️ ALTO

**Contratos Frontend/Backend:**

**Auth/login:**
```typescript
POST /auth/login
Request: { email, password, rememberMe }
Response: {
  data: {
    accessToken,
    accessTokenExpiresInSeconds,
    refreshToken,
    refreshTokenExpiresInSeconds,
    user: { id, email, name, tenantId, branchId, role }
  }
}
```

**Auth/me:**
```typescript
GET /auth/me
Response: {
  data: {
    id, email, name, tenantId, role, branchId,
    branchScopeMode, allowedBranchIds, isPortalOwner
  }
}
```

**Auth/permissions/my:**
```typescript
GET /auth/permissions/my
Response: {
  data: { permissions: string[] }
}
```

**Impacto:**
- **CRÍTICO** - Login é o primeiro endpoint chamado pelo frontend
- **CRÍTICO** - /auth/me é usado para sidebar, guards, routing
- **CRÍTICO** - /auth/permissions/my é usado para guards, menus
- **MÉDIO** - /auth/refresh é usado para auto-refresh de token
- **BAIXO** - /auth/logout é usado para logout

**Recomendação:**
- Preservar contratos de endpoints Auth
- Preservar claims do JWT (sub, tenant_id, email, role)
- Preservar formato de resposta de /auth/me e /auth/permissions/my
- Considerar incluir PrimaryBranchId no JWT (futuro)
- Considerar incluir branchScopeMode e allowedBranchIds no JWT (futuro)

---

## Recomendação de Escopo

### Sprint 10A: Users ✅

**Objetivo:** Refatorar componentes de Users que não afetam Auth/Permissions

**Componentes:**
- AdminUsersController (list, get users)
- AdminSessionsController (list, revoke sessions)
- AdminSellerProfilesController (list, get, create, update, delete seller profiles)
- AdminSecurityPoliciesController (list, update, delete policies)

**Ordem:**
1. AdminUsersController
2. AdminSessionsController
3. AdminSellerProfilesController
4. AdminSecurityPoliciesController

**Padrão:**
- Controller fino → Command/Query → Handler → Validator → Repository → DbContext
- Substituir TenantUserResolver por ICurrentTenant
- Criar DTOs fora dos controllers
- Criar Commands/Queries
- Criar Handlers
- Criar Validators
- Criar Repositories (UserRepository, SellerProfileRepository, RefreshTokenRepository, SecurityPolicyRepository)

**Risco:** BAIXO a MÉDIO
**Impacto Frontend:** BAIXO a MÉDIO

---

### Sprint 10B: Permissions/RBAC ⚠️

**Objetivo:** Refatorar componentes de Permissions/RBAC com cuidado

**Componentes:**
- PermissionService (has permission, get user permissions, set override)
- AdminSecurityPoliciesController (se não refatorado em Sprint 10A)
- Legacy RBAC (AdminPermissionsController, AdminPermissionChangesController, PermissionsController, PermissionMiddleware, HasPermissionAttribute) - REMOVER

**Ordem:**
1. Refatorar PermissionService com CQRS
2. Refatorar AdminSecurityPoliciesController (se não refatorado em Sprint 10A)
3. Remover Legacy RBAC

**Padrão:**
- PermissionService → Command/Query → Handler → Validator → Repository → DbContext
- Substituir TenantUserResolver por ICurrentTenant
- Criar DTOs fora dos services
- Criar Commands/Queries
- Criar Handlers
- Criar Validators
- Criar Repositories (PermissionRepository, ProfileRepository, UserProfileRepository, ProfilePermissionRepository, UserPermissionOverrideRepository)

**Risco:** ALTO
**Impacto Frontend:** ALTO

**Atenção:**
- Preservar lógica de permissões (admin bypass, perfis, overrides)
- Preservar contrato de /auth/permissions/my
- Preservar lógica de role determination (hardcoded → considerar dinâmico no futuro)

---

### Sprint 10C: Auth ⚠️ SOMENTE SE NECESSÁRIO

**Objetivo:** Refatorar Auth somente se necessário após Users e Permissions/RBAC estarem refatorados

**Componentes:**
- AuthController (login, refresh, logout, me, permissions/my, signup-v2)
- JwtTokenService (create access token, create refresh token)

**Ordem:**
1. Refatorar JwtTokenService (se necessário)
2. Refatorar AuthController (se necessário)

**Padrão:**
- AuthController → Command/Query → Handler → Validator → Repository → DbContext
- JwtTokenService pode continuar como service (já está isolado)

**Risco:** CRÍTICO
**Impacto Frontend:** CRÍTICO

**Atenção:**
- Preservar contratos de endpoints Auth
- Preservar claims do JWT (sub, tenant_id, email, role)
- Preservar formato de resposta de /auth/me e /auth/permissions/my
- Considerar incluir PrimaryBranchId no JWT (futuro)
- Considerar incluir branchScopeMode e allowedBranchIds no JWT (futuro)
- Considerar refatorar role determination (hardcoded → dinâmico)

---

## Critério de Aceite

- ✅ Nenhuma alteração funcional
- ✅ Relatório completo
- ✅ Riscos claramente mapeados
- ✅ Ordem de refatoração recomendada
- ✅ Classificação Auth vs Users vs RBAC vs Frontend impact

---

## Conclusão

Sprint 10 - Users/RBAC Architecture Assessment foi **COMPLETADA COM SUCESSO**. Todos os componentes relacionados a Auth/Users/RBAC foram mapeados, classificados e os riscos foram identificados.

**Recomendação de Ordem:**
1. **Sprint 10A:** Users (AdminUsersController, AdminSessionsController, AdminSellerProfilesController, AdminSecurityPoliciesController)
2. **Sprint 10B:** Permissions/RBAC (PermissionService, remoção de Legacy RBAC)
3. **Sprint 10C:** Auth (AuthController, JwtTokenService) - somente se necessário

**Status:** ✅ COMPLETADA
**Próximo Passo:** Aguardar aprovação para iniciar Sprint 10A (Users)
