# Users/Admin Refactoring Scope

**Created:** 2026-06-02  
**Sprint:** 10A - Users/Admin Refactoring  
**Type:** Refactoring Scope  
**Status:** READY FOR REFACTORING  

---

## Objective

Refatorar apenas os controllers administrativos de usuários seguindo o padrão arquitetural validado, sem alterar Auth, JWT ou RBAC core.

---

## Escopo Permitido

### Incluído ✅
- AdminSessionsController
- AdminSecurityPoliciesController
- AdminSellerProfilesController
- AdminUsersController

### Excluído ❌
- AuthController
- JwtTokenService
- PermissionService
- PermissionsController
- AdminPermissionsController (LEGACY_RBAC - desativado)
- AdminPermissionChangesController (LEGACY_RBAC - desativado)
- PermissionMiddleware (LEGACY_RBAC - desativado)
- HasPermissionAttribute (LEGACY_RBAC - desativado)
- AuthProvider/frontend
- guards/sidebar/frontend

---

## Regras Obrigatórias

- ✅ Não criar novas features
- ✅ Não alterar contratos dos endpoints
- ✅ Não alterar login
- ✅ Não alterar JWT
- ✅ Não alterar refresh token
- ✅ Não alterar permissões
- ✅ Não alterar profiles/roles
- ✅ Não alterar frontend
- ✅ Preservar tenant isolation, branch, logs e validações
- ✅ Fazer refatoração incremental

---

## Mapeamento por Controller

### 1. AdminSessionsController (Ordem 1 - Menor Risco)

**Endpoints:**
- `GET /admin/sessions` - List refresh tokens (Authorize)
- `DELETE /admin/sessions/{id}` - Revoke session (Authorize)

**DbContext Direto:**
- ✅ Sim - usa AppDbContext diretamente

**DTOs Inline:**
- ✅ Sim - retorna RefreshToken entity diretamente

**Regras de Tenant:**
- Usa TenantUserResolver.GetTenantId(User, Request.Headers)
- Filtra por TenantId

**Regras de Branch:**
- Não usa BranchId

**Risco:**
- **BAIXO** - não afeta login, sidebar, guards, routing
- Impacto Frontend: BAIXO - admin/sessions

**Padrão Alvo:**
- Controller fino → Command/Query → Handler → Validator → Repository → DbContext

---

### 2. AdminSecurityPoliciesController (Ordem 2 - Baixo Risco)

**Endpoints:**
- `GET /admin/security-policies` - List security policies (Authorize)
- `PUT /admin/security-policies` - Update security policy (Authorize)
- `DELETE /admin/security-policies` - Delete security policy (Authorize)

**DbContext Direto:**
- ✅ Sim - usa AppDbContext diretamente

**DTOs Inline:**
- ✅ Sim - UpdateSecurityPolicyRequest inline

**Regras de Tenant:**
- Usa TenantUserResolver.GetTenantId(User, Request.Headers)
- Filtra por TenantId

**Regras de Branch:**
- Não usa BranchId

**Risco:**
- **BAIXO** - não afeta login, sidebar, guards, routing
- Impacto Frontend: BAIXO - admin/security-policies

**Padrão Alvo:**
- Controller fino → Command/Query → Handler → Validator → Repository → DbContext

---

### 3. AdminSellerProfilesController (Ordem 3 - Médio Risco)

**Endpoints:**
- `GET /admin/seller-profiles` - List seller profiles (Authorize)
- `GET /admin/seller-profiles/{id}` - Get seller profile by ID (Authorize)
- `POST /admin/seller-profiles` - Create seller profile (Authorize)
- `PUT /admin/seller-profiles/{id}` - Update seller profile (Authorize)
- `DELETE /admin/seller-profiles/{id}` - Delete seller profile (Authorize)

**DbContext Direto:**
- ✅ Sim - usa AppDbContext diretamente

**DTOs Inline:**
- ✅ Sim - CreateSellerProfileRequest, UpdateSellerProfileRequest inline
- ✅ Sim - retorna SellerProfile entity diretamente

**Regras de Tenant:**
- Usa TenantUserResolver.GetTenantId(User, Request.Headers)
- Filtra por TenantId

**Regras de Branch:**
- Não usa BranchId

**Risco:**
- **MÉDIO** - não afeta login, sidebar, guards, routing
- Impacto Frontend: MÉDIO - admin/seller-profiles

**Padrão Alvo:**
- Controller fino → Command/Query → Handler → Validator → Repository → DbContext

---

### 4. AdminUsersController (Ordem 4 - Maior Risco)

**Endpoints:**
- `GET /admin/users` - List users (Authorize)
- `GET /admin/users/{id}` - Get user by ID (Authorize)

**DbContext Direto:**
- ✅ Sim - usa AppDbContext diretamente

**DTOs Inline:**
- ✅ Sim - retorna User entity diretamente

**Regras de Tenant:**
- Usa TenantUserResolver.GetTenantId(User, Request.Headers)
- Filtra por TenantId

**Regras de Branch:**
- Não usa BranchId (mas User entity tem PrimaryBranchId)

**Risco:**
- **MÉDIO** - não afeta login, sidebar, guards, routing
- Impacto Frontend: MÉDIO - admin/users
- **ATENÇÃO:** User entity tem PrimaryBranchId - preservar

**Padrão Alvo:**
- Controller fino → Command/Query → Handler → Validator → Repository → DbContext

---

## Ordem de Refatoração

### 1. AdminSessionsController (Ordem 1)
**Motivo:** Menor risco, endpoints simples (GET list, DELETE revoke)

### 2. AdminSecurityPoliciesController (Ordem 2)
**Motivo:** Baixo risco, endpoints simples (GET list, PUT update, DELETE delete)

### 3. AdminSellerProfilesController (Ordem 3)
**Motivo:** Médio risco, endpoints CRUD completos (GET list, GET by id, POST create, PUT update, DELETE delete)

### 4. AdminUsersController (Ordem 4)
**Motivo:** Maior risco, User entity tem PrimaryBranchId - deve ser o último

---

## Padrão Alvo

```
Controller Fino
    ↓
Command/Query
    ↓
Handler
    ↓
Validator
    ↓
Repository
    ↓
DbContext Isolado
```

**Componentes por Controller:**
- DTOs (fora do controller)
- Commands (POST, PUT, DELETE)
- Queries (GET)
- Handlers (CommandHandler, QueryHandler)
- Validators (FluentValidation)
- Repository (classe concreta)
- DI registration (Program.cs)

**Tenant Isolation:**
- Substituir TenantUserResolver por ICurrentTenant
- Filtrar por TenantId em todos os queries/commands

---

## Testes Obrigatórios

### Build
- ✅ dotnet build OticaSaas.sln

### Endpoints Admin
- ✅ GET /admin/sessions
- ✅ DELETE /admin/sessions/{id}
- ✅ GET /admin/security-policies
- ✅ PUT /admin/security-policies
- ✅ DELETE /admin/security-policies
- ✅ GET /admin/seller-profiles
- ✅ GET /admin/seller-profiles/{id}
- ✅ POST /admin/seller-profiles
- ✅ PUT /admin/seller-profiles/{id}
- ✅ DELETE /admin/seller-profiles/{id}
- ✅ GET /admin/users
- ✅ GET /admin/users/{id}

### Auth Validation
- ✅ Endpoint sem JWT deve retornar 401
- ✅ Login continua funcionando (POST /auth/login)
- ✅ /auth/me continua funcionando (GET /auth/me)
- ✅ /auth/permissions/my continua funcionando (GET /auth/permissions/my)

---

## Critério de Aceite

- ✅ Users/Admin ≥ 9.0/10
- ✅ Build verde
- ✅ Login/Auth não quebrado
- ✅ Endpoints admin validados
- ✅ Nenhuma regressão em permissões/frontend

---

## Observação Importante

**Auth e PermissionService continuam congelados.** Primeiro limpa Users/Admin, depois pensa no RBAC core.
