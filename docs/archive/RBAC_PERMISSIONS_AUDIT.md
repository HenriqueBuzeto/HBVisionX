# RBAC_PERMISSIONS_AUDIT.md

Auditoria completa do sistema de permissões/RBAC.

====================================================================
FASE 1 — ESTRUTURA DO BANCO E ENTIDADES
====================================================================

## 1.1 Tabelas/Entidades relacionadas a usuários

### 1.1.1 Users
- **Entidade C#:** `User`
- **Tabela:** `users`
- **Campos principais:**
  - `Id` (Guid, PK)
  - `TenantId` (Guid, FK)
  - `Email` (string)
  - `Name` (string)
  - `FirstName` (string?)
  - `LastName` (string?)
  - `SecondaryEmail` (string?)
  - `Username` (string?)
  - `DisplayName` (string?)
  - `Phone` (string?)
  - `Cpf` (string?)
  - `InternalCode` (string?)
  - `AvatarUrl` (string?)
  - `JobTitle` (string?)
  - `Department` (string?)
  - `PrimaryBranchId` (Guid?)
  - `IsPdvUser` (bool)
  - `IsBackofficeUser` (bool)
  - `PasswordHash` (string)
  - `MustChangePassword` (bool)
  - `PasswordExpiresAt` (DateTimeOffset?)
  - `MfaEnabled` (bool)
  - `PinHash` (string?)
  - `SupervisorCodeHash` (string?)
  - `IsLocked` (bool)
  - `LockedReason` (string?)
  - `LastLoginAt` (DateTimeOffset?)
  - `InvalidLoginAttempts` (int)
  - `Status` (string) - ex: "active"
  - `CreatedAt` (DateTimeOffset)
  - `CreatedBy` (Guid?)
  - `UpdatedAt` (DateTimeOffset)
  - `UpdatedBy` (Guid?)
  - `DeletedAt` (DateTimeOffset?) - soft delete
- **Relação com tenant_id:** Sim (herda de TenantEntity)
- **Relação com user_id:** N/A (é a tabela de usuários)
- **Soft delete:** Sim (DeletedAt)
- **Active/inactive:** Sim (Status field)
- **Global ou por tenant:** Por tenant (TenantEntity)

### 1.1.2 Tenants
- **Entidade C#:** `Tenant`
- **Tabela:** `tenants`
- **Campos principais:**
  - `Id` (Guid, PK)
  - `Name` (string)
  - `Status` (string) - ex: "active"
  - `CnpjRoot` (string?)
  - `BillingEmail` (string?)
  - `DomainSlug` (string?)
  - `InternalEmailDomain` (string?)
  - `PlanCode` (string?)
  - `SubscriptionStatus` (string) - ex: "trialing"
  - `TrialStartedAt` (DateTimeOffset?)
  - `TrialEndsAt` (DateTimeOffset?)
  - `NextBillingAt` (DateTimeOffset?)
  - `CreatedAt` (DateTimeOffset)
  - `UpdatedAt` (DateTimeOffset)
- **Relação com tenant_id:** N/A (é a tabela de tenants)
- **Relação com user_id:** N/A
- **Soft delete:** Não observado
- **Active/inactive:** Sim (Status field)
- **Global ou por tenant:** Global (tabela raiz de tenants)

### 1.1.3 Branches
- **Entidade C#:** `Branch`
- **Tabela:** `branches`
- **Campos principais:**
  - `Id` (Guid, PK)
  - `TenantId` (Guid, FK)
  - `Name` (string)
  - `Code` (string?)
  - `Cnpj` (string?)
  - `Address` (string?)
  - `CreatedAt` (DateTimeOffset)
  - `UpdatedAt` (DateTimeOffset)
  - `DeletedAt` (DateTimeOffset?) - soft delete
- **Relação com tenant_id:** Sim
- **Relação com user_id:** N/A
- **Soft delete:** Sim (DeletedAt)
- **Active/inactive:** Não observado (provavelmente usa soft delete)
- **Global ou por tenant:** Por tenant

### 1.1.4 Profiles/Roles
- **Entidade C#:** `Profile`
- **Tabela:** `profiles`
- **Campos principais:**
  - `Id` (Guid, PK)
  - `TenantId` (Guid, FK)
  - `Status` (string) - ex: "active"
  - `Type` (string) - ex: "mixed"
  - `HierarchyLevel` (int)
  - `IsSystem` (bool)
  - `RequiresApprovalForSensitiveActions` (bool)
  - `InheritsProfileId` (Guid?) - herança de perfil
  - `Name` (string)
  - `Description` (string?)
  - `Notes` (string?)
  - `CreatedAt` (DateTimeOffset)
  - `UpdatedAt` (DateTimeOffset)
- **Relação com tenant_id:** Sim (herda de TenantEntity)
- **Relação com user_id:** N/A (relacionado via UserProfile)
- **Soft delete:** Não observado
- **Active/inactive:** Sim (Status field)
- **Global ou por tenant:** Por tenant
- **Herança:** Sim (InheritsProfileId)

### 1.1.5 Permissions
- **Entidade C#:** `Permission`
- **Tabela:** `permissions`
- **Campos principais:**
  - `Id` (Guid, PK)
  - `Code` (string) - ex: "dashboard.view"
  - `Description` (string?)
  - `Module` (string?) - ex: "dashboard"
  - `Resource` (string?) - ex: null
  - `Action` (string?) - ex: "view"
  - `DisplayName` (string?)
  - `SortOrder` (int)
- **Relação com tenant_id:** Não (herda de BaseEntity, não TenantEntity)
- **Relação com user_id:** N/A
- **Soft delete:** Não observado
- **Active/inactive:** Não observado
- **Global ou por tenant:** Global (catálogo de permissões do sistema)

### 1.1.6 ProfilePermissions
- **Entidade C#:** `ProfilePermission`
- **Tabela:** `profile_permissions`
- **Campos principais:**
  - `TenantId` (Guid, FK)
  - `ProfileId` (Guid, FK)
  - `PermissionId` (Guid, FK)
  - `AccessMode` (string) - ex: "allow"
  - `LimitValue` (decimal?)
  - `LimitPayload` (string?)
- **Relação com tenant_id:** Sim
- **Relação com user_id:** N/A
- **Soft delete:** Não observado
- **Active/inactive:** Não observado
- **Global ou por tenant:** Por tenant
- **Função:** Relaciona Profile com Permission

### 1.1.7 UserProfiles
- **Entidade C#:** `UserProfile`
- **Tabela:** `user_profiles`
- **Campos principais:**
  - `TenantId` (Guid, FK)
  - `UserId` (Guid, FK)
  - `ProfileId` (Guid, FK)
  - `CreatedAt` (DateTimeOffset)
- **Relação com tenant_id:** Sim
- **Relação com user_id:** Sim
- **Soft delete:** Não observado
- **Active/inactive:** Não observado
- **Global ou por tenant:** Por tenant
- **Função:** Relaciona User com Profile

### 1.1.8 UserPermissionOverrides
- **Entidade C#:** `UserPermissionOverride`
- **Tabela:** `user_permission_overrides`
- **Campos principais:**
  - `TenantId` (Guid, FK)
  - `UserId` (Guid, FK)
  - `PermissionId` (Guid, FK)
  - `AccessMode` (string) - ex: "deny"
  - `LimitValue` (decimal?)
  - `LimitPayload` (string?)
  - `Reason` (string?)
  - `CreatedAt` (DateTimeOffset)
  - `CreatedBy` (Guid?)
  - `UpdatedAt` (DateTimeOffset)
  - `UpdatedBy` (Guid?)
- **Relação com tenant_id:** Sim
- **Relação com user_id:** Sim
- **Soft delete:** Não observado
- **Active/inactive:** Não observado
- **Global ou por tenant:** Por tenant
- **Função:** Override individual de permissão (deny ou allow)

### 1.1.9 UserScope
- **Entidade C#:** `UserScope`
- **Tabela:** `user_scopes`
- **Campos principais:**
  - `Id` (Guid, PK)
  - `TenantId` (Guid, FK)
  - `UserId` (Guid, FK)
  - `ScopeType` (string) - ex: "branch"
  - `ScopeKey` (string) - ex: branch_id
  - `Status` (string) - ex: "active"
  - `CreatedAt` (DateTimeOffset)
  - `CreatedBy` (Guid?)
  - `UpdatedAt` (DateTimeOffset)
  - `UpdatedBy` (Guid?)
  - `DeletedAt` (DateTimeOffset?) - soft delete
- **Relação com tenant_id:** Sim (herda de TenantEntity)
- **Relação com user_id:** Sim
- **Soft delete:** Sim (DeletedAt)
- **Active/inactive:** Sim (Status field)
- **Global ou por tenant:** Por tenant
- **Função:** Define escopos de acesso do usuário (ex: quais branches pode acessar)

### 1.1.10 UserSession
- **Entidade C#:** `UserSession`
- **Tabela:** `user_sessions`
- **Campos principais:**
  - `Id` (Guid, PK)
  - `TenantId` (Guid, FK)
  - `UserId` (Guid, FK)
  - `RefreshTokenId` (Guid?)
  - `CreatedAt` (DateTimeOffset)
  - `LastSeenAt` (DateTimeOffset)
  - `RevokedAt` (DateTimeOffset?)
  - `Ip` (string?)
  - `UserAgent` (string?)
  - `DeviceName` (string?)
- **Relação com tenant_id:** Sim (herda de TenantEntity)
- **Relação com user_id:** Sim
- **Soft delete:** Não observado (usa RevokedAt)
- **Active/inactive:** Sim (RevokedAt)
- **Global ou por tenant:** Por tenant
- **Função:** Controle de sessões do usuário

### 1.1.11 PermissionChangeLog
- **Entidade C#:** `PermissionChangeLog`
- **Tabela:** `permission_change_logs`
- **Campos principais:**
  - `Id` (Guid, PK)
  - `TenantId` (Guid, FK)
  - `OccurredAt` (DateTimeOffset)
  - `ActorUserId` (Guid?)
  - `TargetUserId` (Guid?)
  - `TargetProfileId` (Guid?)
  - `Action` (string)
  - `Reason` (string?)
  - `Before` (string?)
  - `After` (string?)
  - `CreatedAt` (DateTimeOffset)
  - `CreatedBy` (Guid?)
  - `UpdatedAt` (DateTimeOffset)
  - `UpdatedBy` (Guid?)
  - `DeletedAt` (DateTimeOffset?) - soft delete
- **Relação com tenant_id:** Sim (herda de TenantEntity)
- **Relação com user_id:** N/A (mas tem ActorUserId e TargetUserId)
- **Soft delete:** Sim (DeletedAt)
- **Active/inactive:** Não observado
- **Global ou por tenant:** Por tenant
- **Função:** Audit log de mudanças de permissões

### 1.1.12 SellerProfile
- **Entidade C#:** `SellerProfile`
- **Tabela:** `seller_profiles`
- **Campos principais:**
  - `Id` (Guid, PK)
  - `TenantId` (Guid, FK)
  - `UserId` (Guid, FK)
  - `CommissionPercent` (decimal)
  - `MonthlyGoalAmount` (decimal)
  - `Notes` (string?)
  - `Avatar` (string?)
  - `Role` (string?) - ex: "Vendedor", "Gerente"
  - `SupervisorId` (Guid?) - auto-referência para SellerProfile
  - `Status` (string?) - ex: "active", "inactive"
  - `Color` (string?) - hex code
  - `Ranking` (int?)
  - `KpiMonthlySales` (decimal?)
  - `KpiMonthlyCommission` (decimal?)
  - `KpiMonthlyDeals` (int?)
  - `KpiGoalAchievedPercent` (decimal?)
  - `CreatedAt` (DateTimeOffset)
  - `UpdatedAt` (DateTimeOffset)
- **Relação com tenant_id:** Sim (herda de TenantEntity)
- **Relação com user_id:** Sim
- **Soft delete:** Não observado
- **Active/inactive:** Sim (Status field)
- **Global ou por tenant:** Por tenant
- **Função:** Perfil específico para vendedores (não RBAC, mas funcional)

### 1.1.13 TenantFeatures
- **Entidade C#:** `TenantFeatures`
- **Tabela:** `tenant_features`
- **Campos principais:**
  - `Id` (Guid, PK)
  - `TenantId` (Guid, FK)
  - `CrmAiEnabled` (bool)
  - `CrmAutomationEnabled` (bool)
  - `CrmWhatsappEnabled` (bool)
  - `CrmAgentEnabled` (bool)
  - `AllowedStartTime` (string?) - HH:mm
  - `AllowedEndTime` (string?) - HH:mm
  - `AllowSunday` (bool)
  - `AllowHolidays` (bool)
  - `CreatedAt` (DateTimeOffset)
  - `UpdatedAt` (DateTimeOffset?)
  - `UpdatedBy` (Guid?)
- **Relação com tenant_id:** Sim
- **Relação com user_id:** N/A
- **Soft delete:** Não observado
- **Active/inactive:** Não observado
- **Global ou por tenant:** Por tenant
- **Função:** Feature flags por tenant

## 1.2 Hierarquia de entidades

```
BaseEntity (Id)
├── TenantEntity (TenantId, Id, soft delete)
│   ├── User
│   ├── Profile
│   ├── UserScope
│   ├── UserSession
│   ├── PermissionChangeLog
│   └── SellerProfile
├── Permission (Id, Module, Resource, Action, Code)
└── Tenant (Id, Status, PlanCode, etc.)
    └── Branch (TenantId, soft delete)

Relacionamentos:
User (1) <-> (N) UserProfile (N) <-> (1) Profile
Profile (1) <-> (N) ProfilePermission (N) <-> (1) Permission
User (1) <-> (N) UserPermissionOverride (N) <-> (1) Permission
User (1) <-> (N) SellerProfile (1)
User (1) <-> (N) UserScope
User (1) <-> (N) UserSession
Profile (1) <-> (1) InheritsProfileId (self-reference)
```

## 1.3 Catálogo de permissões

- **Tabela:** `permissions`
- **Global:** Sim (não tem TenantId)
- **Formato de código:** `module.action` (ex: "dashboard.view")
- **Campos estruturados:**
  - `Module` (string?) - ex: "dashboard"
  - `Resource` (string?) - ex: null
  - `Action` (string?) - ex: "view"
  - `Code` (string) - ex: "dashboard.view"
- **Observação:** Resource é nullable, o que indica que o formato esperado é `module.action` (sem resource)

## 1.4 Permissões por tenant

- **Tabela:** `profile_permissions`
- **Relação:** Profile ↔ Permission
- **Por tenant:** Sim (tem TenantId)
- **AccessMode:** "allow" ou "deny"
- **LimitValue/LimitPayload:** Para permissões com limites

## 1.5 Permissões individuais do usuário

- **Tabela:** `user_permission_overrides`
- **Relação:** User ↔ Permission
- **Por tenant:** Sim (tem TenantId)
- **AccessMode:** "deny" (padrão) ou "allow"
- **Função:** Override de permissões do perfil

## 1.6 Overrides positivos e negativos

- **Positivos:** UserPermissionOverride com AccessMode = "allow"
- **Negativos:** UserPermissionOverride com AccessMode = "deny"
- **Prioridade:** Override deve ter prioridade sobre perfil

## 1.7 Herança de perfil

- **Campo:** `Profile.InheritsProfileId`
- **Tipo:** Self-reference
- **Função:** Perfil pode herdar permissões de outro perfil
- **Uso:** Para criar hierarquias (ex: Gerente herda de Vendedor + permissões adicionais)

====================================================================
FASE 2 — ESTRUTURA BACKEND RBAC
====================================================================

## 2.1 PermissionService

**Localização:** `backend/src/OticaSaas.Api/Services/PermissionService.cs`

**Como calcula permissões:**
1. Primeiro verifica overrides específicos do usuário (`UserPermissionOverrides`)
2. Se não há override, verifica permissões do perfil do usuário (`ProfilePermissions`)
3. Retorna `true` se AccessMode == "allow", `false` caso contrário

**Lógica de cálculo:**
```csharp
HasPermissionAsync(userId, tenantId, module, resource, action):
  1. Buscar UserPermissionOverride onde:
     - UserId == userId
     - TenantId == tenantId
     - Permission.Module == module
     - Permission.Action == action
     - Resource match (null ou igual ou vazio)
  2. Se override encontrado, retorna override.AccessMode == "allow"
  3. Se não, buscar UserProfiles do usuário
  4. Para cada UserProfile, buscar ProfilePermissions
  5. Se profile permission encontrado, retorna profilePermission.AccessMode == "allow"
  6. Se não encontrado em nenhum perfil, retorna false
```

**GetUserPermissionsAsync:**
- Retorna `Dictionary<string, bool>` onde key = permission code, value = hasPermission
- Formato da key:
  - Se Resource é null ou igual ao Module: `module.action`
  - Caso contrário: `module.resource.action`
- Override do usuário tem precedência sobre perfil

**Uso de perfil/tipo de usuário:**
- Sim, usa UserProfile para buscar Profile
- Profile tem ProfilePermissions
- Não usa role do JWT para cálculo de permissões (role é apenas informativo)

**Uso de overrides individuais:**
- Sim, UserPermissionOverride tem precedência sobre ProfilePermission
- AccessMode pode ser "allow" ou "deny"

**Uso de tenant:**
- Sim, todas as consultas filtram por TenantId

**Admin recebe acesso total:**
- **NÃO** - Não há tratamento especial para admin
- Admin deve ter permissões configuradas via ProfilePermission ou UserPermissionOverride
- Se admin não tiver permissões no banco, não terá acesso

**Permissões deletadas/inativas:**
- Não há verificação de soft delete em PermissionService
- Não há verificação de status em PermissionService
- Isso pode ser um problema se permissões foram deletadas mas ainda estão referenciadas

**Cache:**
- Não há cache implementado
- Cada chamada consulta o banco

**Pode retornar lista vazia indevidamente:**
- Sim, se usuário não tiver perfis ou perfis não tiverem permissões
- Sim, se todas as permissões tiverem AccessMode == "deny"

## 2.2 PermissionsController

**Localização:** `backend/src/OticaSaas.Api/Controllers/PermissionsController.cs`

**Rota real:** `GET /permissions/my`

**Formato retornado:**
```json
{
  "data": {
    "permissions": ["dashboard.view", "customers.view", ...]
  }
}
```

**Retorna permissões efetivas ou apenas permissões diretas:**
- Retorna permissões efetivas (com overrides aplicados)
- Usa `GetUserPermissionsAsync` que aplica precedência de overrides

**Retorna 200 com [] quando sem permissão:**
- Sim, retorna 200 com array vazio
- Não retorna 403 quando sem permissão

**Retorna 401/403 corretamente:**
- 401 se userId ou tenantId ausente do JWT
- Não retorna 403 (retorna 200 com array vazio)

## 2.3 HasPermissionAttribute

**Localização:** `backend/src/OticaSaas.Api/Attributes/HasPermissionAttribute.cs`

**Onde está implementado:**
- Attribute que implementa `IAsyncAuthorizationFilter`
- Usado como `[HasPermission("module", "action", "resource")]`

**Quais controllers usam:**
- UsersController
- StockController
- SettingsEffectiveController
- SettingsCompanyController
- SettingsBranchesController
- SalesController
- PdvOperatorsController
- FiscalSettingsController
- FiscalSeriesController
- FiscalProviderSettingsController
- FiscalNfceController
- FiscalJobsController
- FiscalFilesController
- FiscalDocumentsController
- FiscalDocumentDownloadsController
- FiscalDocumentCancelController
- FiscalDashboardController
- FiscalCertificatesController
- FinanceSubscriptionsController
- FinanceSubscriptionInvoicesController
- FinanceCashSessionsController
- DashboardController
- CustomersController
- CrmController
- CompanyProfileController
- BranchesController
- AdminUsersController
- AdminSessionsController
- AdminSecurityPoliciesController
- AdminSellerProfilesController
- AdminPermissionsController
- AdminPermissionChangesController
- AdminGroupsController
- AdminDataMigrationTemplatesController
- AdminDataMigrationsController
- AdminAuditController

**Como valida permission code:**
- Usa `PermissionService.HasPermissionAsync(userId, tenantId, module, resource, action)`
- Valida module, resource e action separadamente

**Retorna 401 ou 403:**
- 401 se userId ou tenantId ausente
- 403 se `HasPermissionAsync` retorna false

**Exige resource:**
- Não obrigatório, pode ser null
- Se null, busca permissões onde Resource é null ou vazio

**Formato:**
- Usa formato `module.action` (resource é opcional)
- PermissionService aceita resource null ou string

## 2.4 Controllers Protegidos

**Lista de controllers protegidos com HasPermission:**

| Controller | Endpoint | Permissão | Status |
|------------|----------|-----------|--------|
| DashboardController | GET /dashboard | HasPermission("dashboard", "view") | OK |
| CustomersController | GET /customers | HasPermission("crm", "view") | OK |
| SalesController | POST /sales | HasPermission("sales", "create") | OK |
| StockController | GET /stock | HasPermission("stock", "view") | OK |
| FinanceSubscriptionsController | GET /finance/subscriptions | HasPermission("finance", "view") | OK |
| FiscalSettingsController | GET /fiscal/settings | HasPermission("fiscal", "edit") | OK |
| UsersController | GET /users | HasPermission("users", "view") | OK |
| AdminUsersController | GET /admin/users | HasPermission("admin", "users") | OK |
| AdminPermissionsController | GET /admin/permissions | HasPermission("admin", "permissions") | OK |

**Status geral:**
- A maioria dos controllers está protegida com HasPermission
- Formato consistente: `HasPermission("module", "action")`
- Resource raramente usado (geralmente null)

====================================================================
FASE 3 — AUTH, JWT E TENANT
====================================================================

## 3.1 AuthController

**Localização:** `backend/src/OticaSaas.Api/Controllers/AuthController.cs`

**Endpoints:**
- `POST /auth/login` - Login
- `POST /auth/refresh` - Refresh token
- `POST /auth/logout` - Logout
- `GET /auth/me` - Informações do usuário atual
- `GET /auth/permissions/my` - Permissões do usuário atual
- `POST /auth/signup-v2` - Cadastro de novo tenant

## 3.2 Login

**Fluxo:**
1. Valida email e senha
2. Valida Status == "active"
3. Valida IsLocked == false
4. Buscar perfis do usuário (`UserProfile`)
5. Determinar role baseado no nome do perfil:
   - "Admin Master" ou "Admin" → "administrador"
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
6. Gerar JWT com role

## 3.3 JWT Claims

**Claims geradas:**
- `sub` (userId)
- `tenant_id`
- `email`
- `role` (opcional)

**Issuer/Audience:**
- Issuer: "OticaSaas" (configurável)
- Audience: "OticaSaas" (configurável)

**Expiração:**
- Access token: 15 minutos
- Refresh token: 14 dias

**Refresh token:**
- Salvo em banco (`RefreshTokens`)
- Tem `RevokedAt` para invalidação

## 3.4 TenantUserResolver

**Localização:** `backend/src/OticaSaas.Api/Security/TenantUserResolver.cs`

**Como lê userId:**
1. Tenta `sub` (JwtRegisteredClaimNames.Sub)
2. Tenta `NameIdentifier` (ClaimTypes.NameIdentifier)
3. Tenta `user_id`
4. Se não encontrar, lança exceção

**Como lê tenantId:**
1. Se autenticado, lê do claim `tenant_id`
2. Se não autenticado, lê do header `X-Tenant-Id`
3. Se não encontrar, lança exceção

**Validação:**
- Valida se userId é Guid válido
- Valida se tenantId é Guid válido
- Lança exceção se inválido

**Valida usuário no banco:**
- Não valida (apenas lê do JWT)

**Valida tenant:**
- Não valida (apenas lê do JWT)

**Valida vínculo usuário/tenant:**
- Não valida (apenas lê do JWT)

## 3.5 Identificação de Admin

**Como o sistema identifica usuário admin:**
- Por nome do perfil: "Admin Master" ou "Admin"
- Busca em `UserProfile` → `Profile.Name`
- Não há flag `IsAdmin` em User
- Não há permissão especial para admin
- Não há tenant master

**Seed:**
- Admin é criado via seed (SQL scripts)
- Perfil "Admin" é criado via seed
- Permissões do perfil "Admin" são criadas via seed

**Problema identificado:**
- Admin não tem tratamento especial em PermissionService
- Admin precisa ter todas as permissões configuradas manualmente no banco
- Se seed não configurar permissões corretamente, admin fica sem acesso

====================================================================
FASE 4 — ESTRUTURA FRONTEND DE PERMISSÕES
====================================================================

## 4.1 AuthProvider/AuthContext

**Localização:** `components/providers/AuthProvider.tsx`

**Como carrega usuário:**
- Faz fetch para `/api/auth/me`
- Se sucesso, popula `user` com dados do backend
- Se erro 401 ou outro, seta `user = null` e redireciona para `/access?mode=login` (comentado devido a RedirectErrorBoundary)

**Como carrega permissões:**
- Após carregar usuário, faz fetch para `/api/permissions/my`
- Se sucesso, salva permissões no cookie `user_permissions` (não httpOnly)
- Formato do cookie: `{"dashboard.view": true, "crm.view": true, ...}`
- Cookie expira em 86400 segundos (24 horas)

**Estados loading/authenticated/unauthenticated:**
- `loading`: true durante fetch inicial
- `authenticated`: true quando user != null
- `unauthenticated`: true quando user == null

**Redireciona indevidamente:**
- Há código de redirect comentado devido a RedirectErrorBoundary
- Se erro 401, chama `debugRedirect` mas não executa `router.replace` (comentado)
- Isso pode estar causando problemas de UX (usuário não é redirecionado para login)

**Usuário sem permissões tratado como logout:**
- Não, usuário sem permissões continua autenticado
- Permissões vazias não causam logout
- Apenas sidebar não mostra itens

## 4.2 usePermissions

**Localização:** `hooks/usePermissions.ts`

**Formato esperado:**
- Lê cookie `user_permissions`
- Cookie é um objeto `Record<string, boolean>` onde key = permission code
- Exemplo: `{"dashboard.view": true, "crm.view": false}`

**can(...):**
- Assinatura: `can(module: string, action: string): boolean`
- Constrói key como `${module}.${action}`
- Retorna `permissions[key] === true`
- Não usa resource (comentário no código indica que backend usa resource=null)

**hasAny(...):**
- Não implementado

**hasAll(...):**
- Não implementado

**Espera module.action ou module.resource.action:**
- Espera `module.action` (conforme comentário no código)
- Não espera `module.resource.action`

**Alinhado com backend:**
- **PARCIALMENTE** - Backend pode retornar `module.resource.action` se Resource != null
- Frontend sempre usa `module.action`
- Isso pode causar mismatch se backend retornar permissões com resource

## 4.3 Sidebar

**Localização:** `components/layout/Sidebar.tsx`

**Onde define menus:**
- Array `SIDEBAR_ITEMS` com estrutura hardcoded
- Agrupado por grupos: principal, operacao, optica, financeiro, relacionamento, sistema

**Como cada item verifica permissão:**
- Usa hook `usePermissions`
- Função `hasPermissionForItem(itemId)` verifica permissão
- Se item não tem mapeamento em `SIDEBAR_PERMISSIONS`, permite por padrão
- Se tem mapeamento, usa `can(perm.module, perm.action)`

**Lista hardcoded:**
- Sim, `SIDEBAR_ITEMS` é hardcoded
- `SIDEBAR_PERMISSIONS` é hardcoded
- Mapeamento de itemId → {module, action}

**Permissões antigas ainda existem:**
- Não há evidência de permissões antigas

**Admin consegue ver tudo:**
- Depende das permissões no banco
- Se admin não tiver permissões no banco, sidebar não mostra itens
- Não há tratamento especial para admin no sidebar

**Item sem permissão some corretamente:**
- Sim, se `can(perm.module, perm.action)` retorna false, item não é renderizado

## 4.4 Abas e botões

**Mapeamento de permissões em abas/botões:**
- Não há mapeamento sistemático documentado
- Alguns componentes usam `withPermission` HOC
- Alguns componentes usam `useRequirePermission` hook
- A maioria não usa verificação de permissão (depende apenas de sidebar)

**Páginas administrativas:**
- Usam `withPermission` ou `useRequirePermission`
- Redirecionam para `/sem-permissao` se sem permissão

**Financeiro/Fiscal/PDV:**
- Não há verificação sistemática documentada
- Dependem de sidebar para controle de acesso

## 4.5 Redirects

**Mapeamento de redirects:**

**AuthProvider.tsx:**
- `router.replace("/access?mode=login")` - comentado devido a RedirectErrorBoundary
- `debugRedirect` chamado mas redirect não executado

**withPermission.tsx:**
- `router.push("/sem-permissao")` - se usuário não tem permissão
- HOC `withPermission` redireciona para `/sem-permissao`
- Hook `useRequirePermission` redireciona para `/sem-permissao`

**CompanyOnboardingGuard.tsx:**
- `router.replace(ONBOARDING_PATH)` - comentado devido a RedirectErrorBoundary
- Se status == "pending", não redireciona

**BillingSuspensionGuard.tsx:**
- `router.replace(BILLING_PATH)` - comentado devido a RedirectErrorBoundary
- Se subscription suspensa, mostra modal mas não redireciona automaticamente
- Botão "Ir para mensalidades" redireciona manualmente

**Outros redirects:**
- `login/page.tsx`: `router.replace("/dashboard")` após login
- `signup/page.tsx`: `router.replace("/dashboard")` após signup
- `AuthSplitCard.tsx`: `router.push("/dashboard")` após login, `router.replace("/dashboard")` após signup

**Redirects por permissões vazias:**
- Não há redirect por permissions=[]
- usePermissions não redireciona se cookie ausente ou vazio

**Redirects por user null durante loading:**
- AuthProvider não redireciona se user null durante loading
- Apenas seta user=null e chama debugRedirect (mas não executa redirect)

**Redirects por erro temporário no /permissions/my:**
- Se erro ao carregar permissões, AuthProvider não redireciona
- Apenas loga erro no console
- Cookie pode ficar vazio ou desatualizado

**Redirects por falta de permissão:**
- withPermission redireciona para `/sem-permissao`
- useRequirePermission redireciona para `/sem-permissao`
- Sidebar apenas esconde itens (não redireciona)

====================================================================
FASE 5 — INCONSISTÊNCIAS ENCONTRADAS
====================================================================

## 5.1 Formato de permissão

**Backend retorna:**
- `module.action` se Resource é null ou igual ao Module
- `module.resource.action` se Resource != null e != Module
- Exemplo: `dashboard.view`, `crm.customer.view`

**Frontend espera:**
- Sempre `module.action`
- Não considera resource
- Exemplo: `dashboard.view`, `crm.view`

**Inconsistência:**
- Backend pode retornar `module.resource.action`
- Frontend sempre usa `module.action`
- Isso causa mismatch quando backend usa Resource != null
- Exemplo: Backend retorna `crm.customer.view`, Frontend busca `crm.view`

**Impacto:**
- Permissões com resource não funcionam no frontend
- Sidebar não mostra itens que dependem de permissões com resource
- Botões/abas que usam `can(module, action)` não funcionam

## 5.2 Admin bloqueado

**Causa raiz:**
1. Admin não tem tratamento especial em PermissionService
2. Admin precisa ter todas as permissões configuradas manualmente no banco
3. Seed pode não ter configurado todas as permissões necessárias
4. Se seed não configurar permissões, admin fica sem acesso

**Fluxo atual:**
- Login → AuthController determina role = "administrador" baseado em Profile.Name
- JWT tem claim `role = "administrador"`
- PermissionService ignora role, busca permissões no banco
- Se ProfilePermission não tem permissões, GetUserPermissionsAsync retorna {}
- Frontend recebe [] de /permissions/my
- Sidebar não mostra itens
- Admin fica bloqueado

**Problema:**
- Role no JWT não é usado para cálculo de permissões
- Admin é identificado por nome de perfil ("Admin" ou "Admin Master")
- Mas PermissionService não verifica se perfil é Admin
- PermissionService apenas busca permissões configuradas
- Se não há permissões configuradas, admin fica sem acesso

## 5.3 Usuários bloqueados

**Vendedor/Financeiro ficam sem acesso:**
- Causa: Perfil sem permissões configuradas
- Causa: Relação UserProfile ausente
- Causa: Permissões não seedadas
- Causa: TenantId divergente entre User e Profile/Permission

**Verificação necessária:**
- Seed cria perfis padrão por tenant?
- Seed cria ProfilePermissions para cada perfil?
- Seed cria UserProfile para usuários criados?
- TenantId está consistente entre todas as tabelas?

**Resource null vs resource obrigatório:**
- Backend aceita resource null
- Frontend não usa resource
- Inconsistência: Permission tem campo Resource mas não é usado consistentemente

**Códigos em português vs inglês:**
- Backend usa códigos em inglês: dashboard.view, crm.view
- Frontend usa códigos em inglês: dashboard.view, crm.view
- Nomes de perfis em português: Admin, Gerente, Vendedor
- Consistente

**Frontend usando permissão antiga:**
- Não há evidência de permissões antigas
- SIDEBAR_PERMISSIONS parece atual

## 5.4 Fonte duplicada

**Verificar se ainda existe:**
- **permissionCatalog hardcoded**: Não encontrado
- **rolePermissions hardcoded**: Não encontrado
- **SIDEBAR_PERMISSIONS conflitante**: Existe, mas é o único mapeamento
- **Permissões duplicadas em frontend e backend**: Não há duplicação

**Status:**
- Não há fonte duplicada significativa
- Sidebar tem mapeamento hardcoded, mas é necessário
- Backend é fonte de verdade para permissões

## 5.5 401 vs 403

**Backend:**
- HasPermissionAttribute retorna 401 se userId/tenantId ausente
- HasPermissionAttribute retorna 403 se permissão negada
- PermissionsController retorna 401 se userId/tenantId ausente
- PermissionsController retorna 200 com [] se sem permissão (não 403)

**Frontend:**
- AuthProvider não redireciona se 401 (redirect comentado)
- AuthProvider não redireciona se erro ao carregar permissões
- withPermission redireciona para `/sem-permissao` se sem permissão (403)
- useRequirePermission redireciona para `/sem-permissao` se sem permissão (403)

**Inconsistência:**
- Backend retorna 200 com [] quando sem permissão
- Frontend trata [] como "sem permissão" mas não desloga usuário
- Isso está correto (401 = não autenticado, 403 = não autorizado)
- Mas AuthProvider não redireciona em 401 devido a RedirectErrorBoundary

**Problema:**
- Redirects de AuthProvider estão comentados devido a RedirectErrorBoundary
- Usuário pode ficar em estado inválido (user null mas não redirecionado)
- Isso pode causar problemas de UX

## 5.6 Outras inconsistências

**Herança de perfil não implementada:**
- Profile tem campo InheritsProfileId
- PermissionService não implementa herança
- Se perfil herda de outro, permissões não são herdadas
- Isso pode causar perfis incompletos

**Soft delete não verificado:**
- User tem DeletedAt
- PermissionService não verifica DeletedAt
- Usuários deletados podem ainda ter permissões
- Isso pode ser um problema de segurança

**Status não verificado:**
- Profile tem Status
- PermissionService não verifica Status
- Perfis inativos podem ainda ter permissões
- Isso pode ser um problema de segurança

**Cache ausente:**
- PermissionService não tem cache
- Cada chamada consulta o banco
- Isso pode causar problemas de performance
- Não é um problema de segurança, mas pode ser otimizado

**Cookie não httpOnly:**
- user_permissions cookie não é httpOnly
- Cookie pode ser manipulado pelo cliente
- Isso é um problema de segurança (cliente pode falsificar permissões)
- Frontend não deve decidir permissões sozinho, mas cookie pode ser usado para UX

====================================================================
FASE 6 — ARQUITETURA RECOMENDADA
====================================================================

## 6.1 Catálogo de permissões

**Estrutura:**
- Tabela `permissions` (global, sem TenantId)
- Código único: `module.action` (sem resource)
- Exemplos:
  - `dashboard.view`
  - `customers.view`
  - `customers.create`
  - `customers.edit`
  - `customers.delete`
  - `sales.view`
  - `sales.create`
  - `sales.complete`
  - `finance.view`
  - `finance.edit`
  - `users.view`
  - `users.create`
  - `users.edit`
  - `users.delete`
  - `settings.view`
  - `settings.edit`
  - `stock.view`
  - `stock.edit`
  - `fiscal.view`
  - `fiscal.edit`
  - `crm.view`
  - `crm.edit`
  - `admin.users`
  - `admin.permissions`
  - `admin.audit`

**Decisão:**
- Abandonar campo `Resource` em Permission
- Usar apenas `module.action`
- Simplificar backend e frontend
- Evitar mismatch entre backend e frontend

## 6.2 Perfis/tipos por tenant

**Estrutura:**
- Cada tenant tem seus perfis (Profile com TenantId)
- Perfis padrão por tenant (criados via seed):
  - Admin
  - Gerente
  - Vendedor
  - Financeiro
  - Fiscal
  - Caixa
  - Balconista
  - Supervisor
  - Auditor
  - Leitura

**Permissões por perfil:**
- Tabela `profile_permissions` (com TenantId)
- Cada perfil tem permissões associadas
- AccessMode: "allow" (padrão)
- Perfil Admin tem todas as permissões do sistema

**Herança de perfil:**
- Campo `InheritsProfileId` pode ser usado para herança
- PermissionService deve implementar herança
- Exemplo: Gerente herda de Vendedor + permissões adicionais
- Opcional: pode ser implementado em fase posterior

## 6.3 Usuário

**Estrutura:**
- Cada usuário pertence a um tenant (User com TenantId)
- Cada usuário tem um perfil/tipo principal (UserProfile)
- Opcionalmente pode ter:
  - Permissões extras (UserPermissionOverride com AccessMode = "allow")
  - Permissões removidas (UserPermissionOverride com AccessMode = "deny")

**Relação:**
- User (1) <-> (N) UserProfile (N) <-> (1) Profile
- User (1) <-> (N) UserPermissionOverride (N) <-> (1) Permission

## 6.4 PermissionService

**Deve retornar permissões efetivas:**
```
GetUserPermissionsAsync(userId, tenantId):
  1. Buscar UserPermissionOverrides do usuário
  2. Buscar UserProfiles do usuário
  3. Para cada UserProfile, buscar ProfilePermissions
  4. Para cada Profile, aplicar herança (se InheritsProfileId)
  5. Calcular permissões efetivas:
     - Profile permissions
     + User grants (AccessMode = "allow")
     - User denials (AccessMode = "deny")
  6. Verificar soft delete (User.DeletedAt, Profile.Status)
  7. Retornar Dictionary<string, bool> onde key = module.action
```

**Admin:**
- Se Profile.Name == "Admin" ou "Admin Master", retornar todas as permissões do catálogo
- Não depender de ProfilePermission para admin
- Garantir que admin sempre tenha acesso total

**Cache:**
- Implementar cache em PermissionService
- Cache por (userId, tenantId)
- Invalidar cache quando permissões mudam
- Reduzir load no banco

## 6.5 Admin

**Identificação:**
- Por nome de perfil: "Admin" ou "Admin Master"
- Opcionalmente por flag `IsAdmin` em User (para performance)

**Acesso total:**
- Admin deve ter todas as permissões disponíveis do sistema
- PermissionService deve tratar admin como caso especial
- Se admin, retornar todas as permissões do catálogo global

**Implementação:**
```csharp
if (profile.Name == "Admin" || profile.Name == "Admin Master") {
  // Retornar todas as permissões do catálogo
  return allPermissions.ToDictionary(p => p.Code, _ => true);
}
```

## 6.6 Frontend

**Consumo de permissões:**
- Frontend consome `/permissions/my`
- Sidebar e botões usam somente esse resultado
- Frontend não decide regra de negócio sozinho

**Cookie de permissões:**
- Cookie `user_permissions` pode continuar existindo para UX
- Mas deve ser apenas cache, não fonte de verdade
- Backend deve validar todas as requisições
- Cookie não deve ser httpOnly (para UX)

**usePermissions:**
- Continuar lendo do cookie
- Mas também pode fazer fetch para `/permissions/my` se cookie ausente
- Garantir que cookie esteja sempre sincronizado com backend

**withPermission:**
- Continuar redirecionando para `/sem-permissao`
- Backend deve validar permissão na requisição

## 6.7 Backend

**Endpoints protegidos:**
- Continuar usando `[HasPermission("module", "action")]`
- Sem permissão = 403
- Não autenticado = 401

**HasPermissionAttribute:**
- Continuar usando PermissionService
- Validar module e action
- Não usar resource (abandonar)

**PermissionsController:**
- Continuar retornando 200 com [] se sem permissão
- Formato: `{ data: { permissions: ["dashboard.view", "crm.view", ...] } }`

## 6.8 Segurança

**Soft delete:**
- PermissionService deve verificar User.DeletedAt
- PermissionService deve verificar Profile.Status
- Usuários deletados não devem ter permissões
- Perfis inativos não devem conceder permissões

**Cache:**
- Implementar cache em PermissionService
- Invalidar cache quando permissões mudam
- Cache por (userId, tenantId)

**Cookie:**
- Cookie não httpOnly é aceitável para UX
- Mas backend sempre deve validar
- Frontend não deve confiar apenas no cookie

====================================================================
FASE 7 — PLANO DE CORREÇÃO SEGURO
====================================================================

## 7.1 Etapa 1: Corrigir formato único de permission code

**Objetivo:** Garantir que backend e frontend usem o mesmo formato `module.action`

**Ações:**
1. Verificar todas as permissões na tabela `permissions`
2. Se houver permissões com Resource != null, migrar para `module.action`
3. Atualizar seed para criar apenas permissões com Resource = null
4. Atualizar PermissionService para ignorar Resource (sempre usar module.action)
5. Atualizar GetUserPermissionsAsync para sempre retornar `module.action`

**Risco:** Baixo
- Permissões existentes podem precisar de migração
- Testar com usuário admin para garantir acesso total

**Validação:**
- Backend retorna apenas `module.action`
- Frontend recebe apenas `module.action`
- Sidebar mostra itens corretamente

## 7.2 Etapa 2: Corrigir PermissionService - Admin com acesso total

**Objetivo:** Garantir que admin sempre tenha acesso total independente de permissões configuradas

**Ações:**
1. Adicionar verificação em PermissionService.HasPermissionAsync:
   ```csharp
   if (isAdmin) return true;
   ```
2. Adicionar verificação em PermissionService.GetUserPermissionsAsync:
   ```csharp
   if (isAdmin) {
     return allPermissions.ToDictionary(p => p.Code, _ => true);
   }
   ```
3. isAdmin = Profile.Name == "Admin" ou "Admin Master"
4. Testar com usuário admin

**Risco:** Baixo
- Admin sempre terá acesso total
- Não afeta outros usuários

**Validação:**
- Admin consegue acessar todos os menus
- Admin consegue acessar todos os endpoints
- Outros usuários não são afetados

## 7.3 Etapa 3: Garantir perfis padrão por tenant

**Objetivo:** Garantir que cada tenant tenha perfis padrão com permissões configuradas

**Ações:**
1. Verificar seed atual
2. Garantir que seed crie perfis padrão:
   - Admin
   - Gerente
   - Vendedor
   - Financeiro
   - Fiscal
   - Caixa
   - Balconista
   - Supervisor
   - Auditor
   - Leitura
3. Garantir que seed crie ProfilePermissions para cada perfil
4. Garantir que seed crie UserProfile para usuários criados
5. Testar com novo tenant

**Risco:** Médio
- Seed pode precisar de atualização
- Tenants existentes podem não ter perfis configurados
- Pode ser necessário migration para corrigir tenants existentes

**Validação:**
- Novo tenant tem perfis configurados
- Novo usuário tem perfil atribuído
- Novo usuário tem permissões funcionando

## 7.4 Etapa 4: Garantir /permissions/my correto

**Objetivo:** Garantir que endpoint /permissions/my retorne permissões corretas

**Ações:**
1. Verificar PermissionsController.GetMyPermissions
2. Garantir que retorna formato correto: `{ data: { permissions: [...] } }`
3. Garantir que retorna 200 com [] se sem permissão
4. Garantir que retorna 401 se não autenticado
5. Testar com diferentes usuários

**Risco:** Baixo
- Endpoint já está funcionando parcialmente
- Apenas garantir consistência

**Validação:**
- Admin recebe todas as permissões
- Vendedor recebe permissões de vendedor
- Usuário sem permissões recebe []

## 7.5 Etapa 5: Corrigir usePermissions/sidebar

**Objetivo:** Garantir que frontend use permissões corretamente

**Ações:**
1. Verificar usePermissions.can
2. Garantir que usa formato `module.action`
3. Verificar SIDEBAR_PERMISSIONS
4. Garantir que mapeamento está correto
5. Testar sidebar com diferentes usuários

**Risco:** Baixo
- Frontend já está funcionando parcialmente
- Apenas garantir consistência

**Validação:**
- Sidebar mostra itens corretamente para admin
- Sidebar mostra itens corretamente para vendedor
- Sidebar esconde itens sem permissão

## 7.6 Etapa 6: Corrigir soft delete e status

**Objetivo:** Garantir que PermissionService verifique soft delete e status

**Ações:**
1. Adicionar verificação em PermissionService:
   - User.DeletedAt != null → sem permissões
   - Profile.Status != "active" → sem permissões desse perfil
2. Testar com usuário deletado
3. Testar com perfil inativo

**Risco:** Baixo
- Melhoria de segurança
- Não afeta usuários ativos

**Validação:**
- Usuário deletado não tem permissões
- Perfil inativo não concede permissões

## 7.7 Etapa 7: Corrigir 401 vs 403

**Objetivo:** Garantir que redirects funcionem corretamente

**Ações:**
1. Descomentar redirects em AuthProvider (após corrigir RedirectErrorBoundary)
2. Garantir que 401 redireciona para /access?mode=login
3. Garantir que 403 redireciona para /sem-permissao
4. Testar com token expirado
5. Testar com usuário sem permissão

**Risco:** Alto
- Depende de corrigir RedirectErrorBoundary primeiro
- Pode causar loops de redirect se não implementado corretamente

**Validação:**
- Token expirado redireciona para login
- Usuário sem permissão redireciona para /sem-permissao
- Não há loops de redirect

## 7.8 Etapa 8: Implementar cache

**Objetivo:** Melhorar performance de PermissionService

**Ações:**
1. Implementar cache em PermissionService
2. Cache por (userId, tenantId)
3. Invalidar cache quando permissões mudam
4. Testar performance

**Risco:** Baixo
- Melhoria de performance
- Não afeta funcionalidade

**Validação:**
- Cache funciona corretamente
- Cache é invalidado quando permissões mudam
- Performance melhorou

## 7.9 Ordem de execução recomendada

1. **Etapa 2** (Admin com acesso total) - Prioridade alta, baixo risco
2. **Etapa 1** (Formato único) - Prioridade alta, baixo risco
3. **Etapa 3** (Perfis padrão) - Prioridade alta, risco médio
4. **Etapa 4** (/permissions/my) - Prioridade média, baixo risco
5. **Etapa 5** (usePermissions/sidebar) - Prioridade média, baixo risco
6. **Etapa 6** (Soft delete/status) - Prioridade baixa, baixo risco
7. **Etapa 8** (Cache) - Prioridade baixa, baixo risco
8. **Etapa 7** (401 vs 403) - Prioridade baixa, risco alto (depende de RedirectErrorBoundary)

====================================================================
RESUMO EXECUTIVO
====================================================================

## Problema principal

O sistema RBAC está bloqueando usuários indevidamente, incluindo o admin. O motivo raiz é que o PermissionService não trata admin como caso especial e depende de permissões configuradas manualmente no banco. Se as permissões não foram seedadas corretamente, o admin fica sem acesso.

## Inconsistências críticas identificadas

1. **Admin bloqueado:** PermissionService não tem tratamento especial para admin
2. **Formato de permissão:** Backend pode retornar `module.resource.action`, frontend espera apenas `module.action`
3. **Perfis sem permissões:** Seed pode não ter configurado ProfilePermissions para perfis padrão
4. **Soft delete não verificado:** PermissionService não verifica User.DeletedAt nem Profile.Status
5. **Herança não implementada:** Profile tem InheritsProfileId mas PermissionService não implementa herança

## Recomendação principal

Implementar **Etapa 2** (Admin com acesso total) como prioridade máxima. Isso é uma mudança simples e de baixo risco que resolverá imediatamente o problema do admin bloqueado.

## Próximos passos

1. Revisar este relatório com o usuário
2. Aprovar plano de correção
3. Implementar correções seguindo a ordem recomendada
4. Testar com diferentes usuários após cada etapa
5. Monitorar para garantir que não houve regressão

====================================================================
FIM DO RELATÓRIO
====================================================================
