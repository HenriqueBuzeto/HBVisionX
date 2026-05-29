# AUTH_RBAC_DIAGNOSTICO.md

**Data:** 22/05/2026  
**Fase:** 1 - Diagnóstico Completo  
**Status:** Em andamento  
**Objetivo:** Mapear fluxo atual de autenticação, sessão, multi-tenant e permissões RBAC antes de alterar código

---

## FLUXO ATUAL ENCONTRADO

### Fluxo de Login

```
Frontend:
POST /api/auth/login
  → Backend: POST /auth/login
  → Gera JWT (accessToken) e Refresh Token
  → Salva cookies: access_token, refresh_token, permissions, csrf
  → Busca permissões: GET /permissions/my
  → Salva permissões em cookie
  → Retorna user para frontend

Frontend:
AuthProvider
  → Chama GET /api/auth/me ao montar
  → Define estado: user, loading, authenticated
  → Se não autenticado: redireciona para /access?mode=login
```

### Fluxo de Navegação

```
Middleware (middleware.ts):
  → Verifica cookies: access_token ou refresh_token
  → Se não tiver: redireciona para /access?mode=login
  → Se tiver: permite a página carregar

AuthProvider (AuthProvider.tsx):
  → Chama GET /api/auth/me
  → Define estado: user, loading, authenticated
  → Se loading=false e authenticated=false: redireciona para /access?mode=login
```

---

## ARQUIVOS ENVOLVIDOS

### BACKEND

#### 1. AuthController.cs
**Caminho:** `backend/src/OticaSaas.Api/Controllers/AuthController.cs`

**Endpoints:**
- `POST /auth/login` - Login
- `POST /auth/refresh` - Refresh token
- `POST /auth/logout` - Logout
- `GET /auth/me` - Obter usuário autenticado
- `GET /auth/permissions/my` - Obter permissões do usuário
- `POST /auth/signup-v2` - Criar conta (signup)

**Formato de Retorno - POST /auth/login:**
```json
{
  "data": {
    "accessToken": "...",
    "accessTokenExpiresInSeconds": 900,
    "refreshToken": "...",
    "refreshTokenExpiresInSeconds": 1209600,
    "user": {
      "id": "...",
      "email": "...",
      "name": "...",
      "tenantId": "..."
    }
  }
}
```

**Formato de Retorno - GET /auth/me:**
```json
{
  "data": {
    "id": "...",
    "email": "...",
    "name": "...",
    "tenantId": "...",
    "role": "...",
    "branchId": "...",
    "branchScopeMode": "local",
    "allowedBranchIds": ["..."],
    "isPortalOwner": false
  }
}
```

**Observações:**
- TODO: Validar senha (hash) no login (linha 56)
- Busca perfis do usuário para determinar role (linhas 172-219)
- Usa BCrypt para hash de senha (linha 309)

#### 2. PermissionsController.cs
**Caminho:** `backend/src/OticaSaas.Api/Controllers/PermissionsController.cs`

**Endpoints:**
- `GET /permissions/my` - Obter permissões do usuário

**Formato de Retorno:**
```json
{
  "data": {
    "permissions": [
      "dashboard.view",
      "customers.view",
      "customers.manage"
    ]
  }
}
```

**Observações:**
- Usa PermissionService para buscar permissões
- Busca permissões dos perfis do usuário

#### 3. PermissionService.cs
**Caminho:** `backend/src/OticaSaas.Api/Services/PermissionService.cs`

**Métodos:**
- `HasPermissionAsync(userId, tenantId, module, resource, action)` - Verifica se usuário tem permissão
- `GetUserPermissionsAsync(userId, tenantId)` - Retorna permissões do usuário
- `SetUserPermissionOverrideAsync(...)` - Define override de permissão

**Observações:**
- Verifica overrides específicos do usuário primeiro
- Depois verifica permissões dos perfis do usuário
- Log de debug adicionado temporariamente (linhas 20, 34, 46, 50, 55, 60, 65)

#### 4. HasPermissionAttribute.cs
**Caminho:** `backend/src/OticaSaas.Api/Attributes/HasPermissionAttribute.cs`

**Atributo:** `[HasPermission(module, action, resource)]`

**Observações:**
- Usa PermissionService para verificar permissão
- Retorna 403 se não tiver permissão
- Retorna 401 se não estiver autenticado

#### 5. TenantUserResolver.cs
**Caminho:** `backend/src/OticaSaas.Api/Security/TenantUserResolver.cs`

**Métodos:**
- `GetUserId(ClaimsPrincipal user)` - Obtém userId do claim sub ou NameIdentifier
- `GetTenantId(ClaimsPrincipal user, IHeaderDictionary headers)` - Obtém tenantId do claim tenant_id

**Observações:**
- Para requisições autenticadas, usa claim tenant_id
- Em desenvolvimento, permite header X-Tenant-Id
- Lança exceção se claim ausente ou inválido

#### 6. Program.cs (JWT Configuration)
**Caminho:** `backend/src/OticaSaas.Api/Program.cs`

**Configuração JWT:**
```csharp
builder.Services
  .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
  .AddJwtBearer(options =>
  {
    options.TokenValidationParameters = new TokenValidationParameters
    {
      ValidateIssuer = false,
      ValidateAudience = false,
      ValidateIssuerSigningKey = true,
      ValidateLifetime = true,
      ClockSkew = TimeSpan.FromSeconds(30)
    };
  });
```

**Observações:**
- ValidateIssuer e ValidateAudience estão false (risco)
- ClockSkew de 30 segundos
- Logs de debug em todos os eventos JWT

#### 7. JwtTokenService.cs
**Caminho:** `backend/src/OticaSaas.Api/Common/JwtTokenService.cs`

**Claims do JWT:**
- `sub` = userId
- `tenant_id` = tenantId
- `email` = email

**Observações:**
- Token expira em 15 minutos
- Refresh token expira em 14 dias

#### 8. Entidades do Banco

**User.cs:**
- `Id`, `TenantId`, `Email`, `Name`, `FirstName`, `LastName`
- `PrimaryBranchId`, `IsPdvUser`, `IsBackofficeUser`
- `PasswordHash`, `MustChangePassword`, `MfaEnabled`
- `IsLocked`, `InvalidLoginAttempts`, `Status`
- `CreatedAt`, `UpdatedAt`, `DeletedAt`
- `UserProfiles` (ICollection)

**Profile.cs:**
- `Id`, `TenantId`, `Name`, `Description`
- `Status`, `Type`, `HierarchyLevel`
- `IsSystem`, `RequiresApprovalForSensitiveActions`
- `InheritsProfileId`
- `ProfilePermissions` (ICollection)
- `UserProfiles` (ICollection)

**Permission.cs:**
- `Id`, `Code`, `Description`
- `Module`, `Resource`, `Action`
- `DisplayName`, `SortOrder`
- `ProfilePermissions` (ICollection)

**UserProfile.cs:**
- `TenantId`, `UserId`, `ProfileId`
- `CreatedAt`
- `User`, `Profile`

**ProfilePermission.cs:**
- `TenantId`, `ProfileId`, `PermissionId`
- `AccessMode`, `LimitValue`, `LimitPayload`
- `Profile`, `Permission`

**UserPermissionOverride.cs:**
- `TenantId`, `UserId`, `PermissionId`
- `AccessMode` (default: "deny")
- `Reason`, `CreatedAt`, `UpdatedAt`, `CreatedBy`, `UpdatedBy`
- `User`, `Permission`

---

### FRONTEND

#### 1. /api/auth/login
**Caminho:** `app/api/auth/login/route.ts`

**Função:**
- Chama backend POST /auth/login
- Salva cookies: access_token, refresh_token, permissions, csrf
- Busca permissões: GET /permissions/my
- Salva permissões em cookie
- Retorna user para frontend

**Observações:**
- Usa setAuthCookies para salvar tokens
- Usa setPermissionsCookie para salvar permissões

#### 2. /api/auth/me
**Caminho:** `app/api/auth/me/route.ts`

**Função:**
- Chama backend GET /auth/me
- Retorna payload do backend

**Observações:**
- Usa fetchBackendJson para chamar backend

#### 3. /api/auth/refresh
**Status:** NÃO EXISTE

#### 4. /api/auth/logout
**Status:** NÃO EXISTE

#### 5. fetchBackendJson
**Caminho:** `app/api/_proxy/backendFetch.ts`

**Função:**
- Lê access_token do cookie
- Envia Authorization: Bearer <token>
- Se receber 401, tenta refresh uma vez
- Repete request usando o NOVO token
- Se refresh falhar, limpa sessão

**Observações:**
- Logs de debug removidos recentemente
- Lógica de refresh implementada em tryRefreshTokens

#### 6. middleware.ts
**Caminho:** `middleware.ts`

**Função:**
- Verifica cookies: access_token ou refresh_token
- Se não tiver: redireciona para /access?mode=login
- Se tiver: permite a página carregar

**Observações:**
- Não valida permissão complexa
- Apenas protege ausência clara de sessão

#### 7. AuthProvider.tsx
**Caminho:** `components/providers/AuthProvider.tsx`

**Função:**
- Chama GET /api/auth/me ao montar
- Define estado: user, loading, authenticated
- Se loading=false e authenticated=false: redireciona para /access?mode=login

**Estado Esperado:**
```typescript
{
  userId: string,
  name: string,
  role: UserRole,
  branchId: string,
  branchScopeMode: BranchScopeMode,
  allowedBranchIds: string[],
  isPortalOwner: boolean,
  extraPermissions: PermissionKey[],
  deniedPermissions: PermissionKey[]
}
```

**Observações:**
- NUNCA redireciona enquanto loading=true
- Usa isAuthRoute para evitar redirect em rotas de auth

#### 8. AppShellProviders.tsx
**Caminho:** `components/providers/AppShellProviders.tsx`

**Função:**
- Verifica permissão admin.access para rota /administracao
- Se não tiver permissão: redireciona para /dashboard com toast
- Renderiza Sidebar, Topbar, children

**Observações:**
- Verifica permissão no frontend (deveria ser no backend também)
- Usa can(auth.user, "admin.access")

#### 9. permissions.ts
**Caminho:** `features/registry/security/permissions.ts`

**Tipos Definidos:**
- `UserRole`: administrador, gerente, financeiro, fiscal, vendedor, caixa, recepcao, atendimento, supervisor, auditor, leitura, portal_cliente
- `BranchScopeMode`: local, group, global
- `AuthUserContext`: userId, name, role, branchId, branchScopeMode, allowedBranchIds, isPortalOwner, extraPermissions, deniedPermissions
- `CustomerPermission`: customer.view, customer.create, customer.edit, etc.
- `AdminPermission`: admin.access, admin.users.manage, etc.
- `StockPermission`: stock.adjustments.create, etc.

**ROLE_PERMISSIONS:**
- Mapeia cada role para suas permissões padrão

**Observações:**
- Permissões estão hardcoded no frontend (risco)
- Deveriam vir do backend

#### 10. policyEngine.ts
**Caminho:** `features/registry/security/policyEngine.ts`

**Funções:**
- `hasPermission(user, permission)` - Verifica se usuário tem permissão
- `can(user, permission, customerCtx)` - Verifica permissão com contexto
- `getFieldAccess(user, fieldPath, customerCtx)` - Verifica acesso a campo
- `requiresApprovalForChangedFields(changedFields)` - Verifica se requer aprovação

**Observações:**
- Usa ROLE_PERMISSIONS hardcoded (risco)
- Usa extraPermissions e deniedPermissions do user
- Não consulta permissões do backend

#### 11. Sidebar
**Caminho:** `components/layout/Sidebar.tsx`

**Função:**
- Renderiza menu lateral
- Deveria respeitar permissões

**Observações:**
- Não verifiquei se usa permissões

---

## PONTOS QUEBRADOS

### 1. Endpoint /api/auth/refresh NÃO EXISTE no Frontend
**Impacto:** Alto  
**Descrição:** O frontend não tem endpoint para refresh token. A lógica de refresh está em fetchBackendJson, mas não há um endpoint dedicado.  
**Risco:** Se o access token expirar, o frontend pode não conseguir renová-lo corretamente.

### 2. Endpoint /api/auth/logout NÃO EXISTE no Frontend
**Impacto:** Alto  
**Descrição:** O frontend não tem endpoint para logout.  
**Risco:** Logout pode não limpar corretamente as sessões no backend (refresh tokens).

### 3. Permissões Hardcoded no Frontend
**Impacto:** Alto  
**Descrição:** As permissões ROLE_PERMISSIONS estão definidas no frontend (permissions.ts), não vêm do backend.  
**Risco:** Divergência entre permissões do frontend e do backend. Se o backend alterar as permissões, o frontend fica desincronizado.

### 4. JWT ValidateIssuer e ValidateAudience FALSE
**Impacto:** Médio  
**Descrição:** No Program.cs, ValidateIssuer e ValidateAudience estão false.  
**Risco:** Aceita tokens de qualquer issuer e audience, comprometendo a segurança.

### 5. TODO: Validar Senha no Login
**Impacto:** Alto  
**Descrição:** No AuthController.cs linha 56, há um TODO para validar senha (hash).  
**Risco:** A validação de senha pode não estar implementada corretamente.

### 6. Logs de Debug Excessivos
**Impacto:** Baixo  
**Descrição:** PermissionService tem logs de debug que foram adicionados temporariamente.  
**Risco:** Logs podem expor informações sensíveis em produção.

### 7. Inconsistência de Contrato entre Frontend e Backend
**Impacto:** Alto  
**Descrição:** O backend /auth/me foi corrigido para retornar role, branchId, branchScopeMode, allowedBranchIds, isPortalOwner, mas o frontend pode não estar usando todos esses campos corretamente.  
**Risco:** O frontend pode não estar usando as informações de role e branch corretamente.

### 8. CustomersController Usando Permissões Incorretas
**Impacto:** Alto  
**Descrição:** O CustomersController foi corrigido para usar permissões do banco (crm.customers.view, crm.customers.manage), mas outros controllers podem estar usando permissões incorretas.  
**Risco:** Erro 403 em endpoints que deveriam funcionar.

---

## DIVERGÊNCIA ENTRE FRONTEND E BACKEND

### 1. Formato de Permissões
**Frontend:** Usa permissões hardcoded em ROLE_PERMISSIONS (permissions.ts)  
**Backend:** Usa permissões do banco (ProfilePermission, UserPermissionOverride)  
**Divergência:** O frontend não consulta as permissões reais do banco

### 2. Role
**Frontend:** Usa role definida em UserRole (permissions.ts)  
**Backend:** Determina role baseado nos perfis do usuário (AuthController.cs linhas 172-219)  
**Divergência:** O backend determina role dinamicamente, o frontend tem roles hardcoded

### 3. Permissões do Usuário
**Frontend:** Usa extraPermissions e deniedPermissions do AuthUserContext  
**Backend:** Usa UserPermissionOverride para overrides  
**Divergência:** O frontend não consulta os overrides do banco

### 4. Refresh Token
**Frontend:** Não tem endpoint /api/auth/refresh  
**Backend:** Tem endpoint POST /auth/refresh  
**Divergência:** O frontend não usa o endpoint de refresh do backend

### 5. Logout
**Frontend:** Não tem endpoint /api/auth/logout  
**Backend:** Tem endpoint POST /auth/logout  
**Divergência:** O frontend não usa o endpoint de logout do backend

---

## INCONSISTÊNCIA DE NOMES DE CLAIMS

### JWT Claims
**Backend (JwtTokenService.cs):**
- `sub` = userId
- `tenant_id` = tenantId
- `email` = email

**Frontend (fetchBackendJson):**
- Lê access_token do cookie
- Envia Authorization: Bearer <token>

**Consistência:** OK - Claims estão corretos

---

## DIVERGÊNCIA DE PAYLOADS

### POST /auth/login
**Backend Retorna:**
```json
{
  "data": {
    "accessToken": "...",
    "accessTokenExpiresInSeconds": 900,
    "refreshToken": "...",
    "refreshTokenExpiresInSeconds": 1209600,
    "user": {
      "id": "...",
      "email": "...",
      "name": "...",
      "tenantId": "..."
    }
  }
}
```

**Frontend Espera:**
```json
{
  "data": {
    "accessToken": "...",
    "refreshToken": "...",
    "accessTokenExpiresInSeconds": 900,
    "refreshTokenExpiresInSeconds": 1209600,
    "user": {
      "id": "...",
      "email": "...",
      "name": "...",
      "tenantId": "..."
    }
  }
}
```

**Consistência:** OK

### GET /auth/me
**Backend Retorna:**
```json
{
  "data": {
    "id": "...",
    "email": "...",
    "name": "...",
    "tenantId": "...",
    "role": "...",
    "branchId": "...",
    "branchScopeMode": "local",
    "allowedBranchIds": ["..."],
    "isPortalOwner": false
  }
}
```

**Frontend Espera (AuthProvider.tsx):**
```typescript
{
  userId: string,
  name: string,
  role: UserRole,
  branchId: string,
  branchScopeMode: BranchScopeMode,
  allowedBranchIds: string[],
  isPortalOwner: boolean,
  extraPermissions: PermissionKey[],
  deniedPermissions: PermissionKey[]
}
```

**Divergência:**
- Backend retorna `id`, frontend espera `userId`
- Backend não retorna `extraPermissions` e `deniedPermissions`
- Frontend usa `extraPermissions` e `deniedPermissions` em policyEngine.ts

### GET /permissions/my
**Backend Retorna:**
```json
{
  "data": {
    "permissions": [
      "dashboard.view",
      "customers.view",
      "customers.manage"
    ]
  }
}
```

**Frontend Espera:**
```json
{
  "data": {
    "permissions": [
      "dashboard.view",
      "customers.view",
      "customers.manage"
    ]
  }
}
```

**Consistência:** OK

---

## ENDPOINTS FALTANTES

### Frontend
1. `/api/auth/refresh` - Endpoint para refresh token
2. `/api/auth/logout` - Endpoint para logout

---

## RISCOS ENCONTRADOS

### 1. Permissões Hardcoded no Frontend
**Risco:** Alto  
**Descrição:** As permissões ROLE_PERMISSIONS estão definidas no frontend, não vêm do backend.  
**Impacto:** Divergência entre permissões do frontend e do backend.  
**Mitigação:** O frontend deve consultar as permissões do backend (/permissions/my) e usar essas permissões.

### 2. JWT ValidateIssuer e ValidateAudience FALSE
**Risco:** Médio  
**Descrição:** No Program.cs, ValidateIssuer e ValidateAudience estão false.  
**Impacto:** Aceita tokens de qualquer issuer e audience, comprometendo a segurança.  
**Mitigação:** Habilitar ValidateIssuer e ValidateAudience com valores corretos.

### 3. TODO: Validar Senha no Login
**Risco:** Alto  
**Descrição:** No AuthController.cs linha 56, há um TODO para validar senha (hash).  
**Impacto:** A validação de senha pode não estar implementada corretamente.  
**Mitigação:** Implementar validação de senha com BCrypt.

### 4. Endpoint /api/auth/refresh NÃO EXISTE no Frontend
**Risco:** Alto  
**Descrição:** O frontend não tem endpoint para refresh token.  
**Impacto:** Se o access token expirar, o frontend pode não conseguir renová-lo corretamente.  
**Mitigação:** Implementar endpoint /api/auth/refresh no frontend.

### 5. Endpoint /api/auth/logout NÃO EXISTE no Frontend
**Risco:** Alto  
**Descrição:** O frontend não tem endpoint para logout.  
**Impacto:** Logout pode não limpar corretamente as sessões no backend (refresh tokens).  
**Mitigação:** Implementar endpoint /api/auth/logout no frontend.

### 6. Logs de Debug Excessivos
**Risco:** Baixo  
**Descrição:** PermissionService tem logs de debug que foram adicionados temporariamente.  
**Impacto:** Logs podem expor informações sensíveis em produção.  
**Mitigação:** Remover logs de debug do PermissionService.

---

## PLANO DE CORREÇÃO RECOMENDADO

### FASE 2 - Definir Contrato Final
1. Definir JWT claims (sub, tenant_id, email, name, role)
2. Definir formato de retorno dos endpoints:
   - POST /auth/login
   - GET /auth/me
   - GET /permissions/my
   - POST /auth/refresh
3. Definir regras de status (401, 403, 404)

### FASE 3 - Backend Auth Profissional
1. Implementar validação de senha com BCrypt no login
2. Habilitar ValidateIssuer e ValidateAudience no JWT
3. Adicionar logs seguros (sem informações sensíveis)
4. Verificar se todos os endpoints de auth estão corretos

### FASE 4 - Backend RBAC / Permissões
1. Verificar se PermissionService está calculando permissões corretamente
2. Verificar se /permissions/my está retornando permissões corretas
3. Verificar se HasPermission está funcionando corretamente
4. Padronizar códigos de permissão em todos os controllers

### FASE 5 - Frontend Auth / Session
1. Implementar endpoint /api/auth/refresh no frontend
2. Implementar endpoint /api/auth/logout no frontend
3. Verificar se fetchBackendJson está funcionando corretamente
4. Verificar se AuthProvider está funcionando corretamente
5. Verificar se middleware está funcionando corretamente

### FASE 6 - Frontend Permissões e Menus
1. Remover permissões hardcoded do frontend (ROLE_PERMISSIONS)
2. Usar permissões do backend (/permissions/my)
3. Verificar se Sidebar está usando permissões corretamente
4. Verificar se AppShellProviders está usando permissões corretamente
5. Verificar se policyEngine está usando permissões corretamente

### FASE 7 - Validação Obrigatória
1. Testar login com admin
2. Testar login com vendedor
3. Testar login com financeiro
4. Testar login com usuário sem permissões
5. Testar refresh da página
6. Testar token expirado
7. Testar logout

### FASE 8 - Critérios de Aceite
1. Login não redireciona indevidamente
2. /auth/me sempre funciona com token válido
3. /permissions/my retorna permissões reais do banco
4. Usuário sem permissão recebe 403, não logout
5. Menus respeitam permissões
6. Botões respeitam permissões
7. Refresh da página mantém sessão
8. Refresh token funciona
9. Logout funciona
10. Sem mocks
11. Sem tenant fixo
12. Sem permission hardcoded fora do seed/catálogo
13. dotnet build 0 erros
14. npm run build 0 erros
15. QA documentado

---

## CONCLUSÃO

O sistema foi corrompido e reconstruído parcialmente. O fluxo de autenticação + permissões + sessão foi reconstruído de forma fragmentada, causando inconsistência entre frontend e backend.

**Principais Problemas:**
1. Permissões hardcoded no frontend
2. Endpoint /api/auth/refresh não existe no frontend
3. Endpoint /api/auth/logout não existe no frontend
4. JWT ValidateIssuer e ValidateAudience false
5. TODO: Validar senha no login
6. Logs de debug excessivos
7. Inconsistência de contrato entre frontend e backend

**Próximo Passo:** FASE 2 - Definir Contrato Final
