# AUTH_RBAC_CONTRATO_FINAL.md

**Data:** 22/05/2026  
**Fase:** 2 - Definir Contrato Final  
**Status:** Em andamento  
**Objetivo:** Definir o contrato oficial de autenticação, sessão, multi-tenant e permissões RBAC

---

## JWT CLAIMS

O JWT deve conter no mínimo:

```json
{
  "sub": "userId",
  "tenant_id": "tenantId",
  "email": "email do usuário",
  "name": "nome do usuário",
  "role": "role principal do usuário"
}
```

**Claims Obrigatórios:**
- `sub`: userId (Guid)
- `tenant_id`: tenantId (Guid)
- `email`: email do usuário (string)
- `name`: nome do usuário (string)

**Claims Opcionais:**
- `role`: role principal do usuário (string)

---

## ENDPOINTS

### POST /auth/login

**Descrição:** Endpoint para login do usuário

**Request:**
```json
{
  "email": "admin@empresa.com",
  "password": "senha123",
  "rememberMe": false
}
```

**Retorno Esperado (200 OK):**
```json
{
  "data": {
    "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "accessTokenExpiresInSeconds": 900,
    "refreshToken": "a1b2c3d4e5f6g7h8i9j0k1l2m3n4o5p6",
    "refreshTokenExpiresInSeconds": 1209600,
    "user": {
      "id": "guid",
      "name": "Nome do Usuário",
      "email": "admin@empresa.com",
      "tenantId": "guid",
      "branchId": "guid",
      "role": "administrador"
    }
  }
}
```

**Retorno Esperado (401 Unauthorized):**
```json
{
  "message": "Credenciais inválidas."
}
```

**Retorno Esperado (400 Bad Request):**
```json
{
  "message": "Erro ao autenticar"
}
```

---

### GET /auth/me

**Descrição:** Endpoint para obter o usuário autenticado

**Headers:**
```
Authorization: Bearer <accessToken>
```

**Retorno Esperado (200 OK):**
```json
{
  "data": {
    "id": "guid",
    "name": "Nome do Usuário",
    "email": "admin@empresa.com",
    "tenantId": "guid",
    "branchId": "guid",
    "role": "administrador",
    "branchScopeMode": "local",
    "allowedBranchIds": ["guid"],
    "isPortalOwner": false
  }
}
```

**Retorno Esperado (401 Unauthorized):**
```json
{
  "message": "Usuário não encontrado."
}
```

**Retorno Esperado (404 Not Found):**
```json
{
  "message": "Usuário não encontrado."
}
```

---

### GET /permissions/my

**Descrição:** Endpoint para obter as permissões do usuário autenticado

**Headers:**
```
Authorization: Bearer <accessToken>
```

**Retorno Esperado (200 OK):**
```json
{
  "data": {
    "permissions": [
      "dashboard.view",
      "customers.view",
      "customers.manage",
      "products.view",
      "products.manage",
      "sales.view",
      "sales.manage",
      "finance.cash.view",
      "finance.cash.manage",
      "admin.access",
      "admin.users.manage",
      "admin.profiles.manage",
      "admin.permissions.manage"
    ]
  }
}
```

**Retorno Esperado (200 OK - Permissões Vazias):**
```json
{
  "data": {
    "permissions": []
  }
}
```

**Retorno Esperado (401 Unauthorized):**
```json
{
  "message": "Não autorizado"
}
```

---

### POST /auth/refresh

**Descrição:** Endpoint para renovar o access token

**Request:**
```json
{
  "refreshToken": "a1b2c3d4e5f6g7h8i9j0k1l2m3n4o5p6"
}
```

**Retorno Esperado (200 OK):**
```json
{
  "data": {
    "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "accessTokenExpiresInSeconds": 900,
    "refreshToken": "a1b2c3d4e5f6g7h8i9j0k1l2m3n4o5p6",
    "refreshTokenExpiresInSeconds": 1209600
  }
}
```

**Retorno Esperado (401 Unauthorized):**
```json
{
  "message": "Refresh token inválido ou expirado."
}
```

---

### POST /auth/logout

**Descrição:** Endpoint para logout do usuário

**Headers:**
```
Authorization: Bearer <accessToken>
```

**Request:**
```json
{}
```

**Retorno Esperado (200 OK):**
```json
{
  "success": true
}
```

**Retorno Esperado (401 Unauthorized):**
```json
{}
```

---

## REGRAS DE STATUS

### 401 Unauthorized
**Uso:** Usuário não autenticado ou token inválido/expirado

**Cenários:**
- Token não fornecido
- Token inválido (assinatura incorreta)
- Token expirado
- Refresh token inválido ou expirado

**Importante:** NUNCA usar 401 para usuário autenticado sem permissão. Usar 403 nesse caso.

---

### 403 Forbidden
**Uso:** Usuário autenticado, mas sem permissão para acessar o recurso

**Cenários:**
- Usuário autenticado, mas sem permissão específica
- Usuário autenticado, mas sem acesso ao recurso
- Usuário autenticado, mas sem permissão para executar ação

**Importante:** Usuário autenticado sem permissão NUNCA deve ser tratado como logout. O frontend deve mostrar tela 403 ou ocultar o módulo.

---

### 404 Not Found
**Uso:** Recurso não encontrado

**Cenários:**
- Usuário não existe no banco
- Recurso solicitado não existe

---

### 200 OK
**Uso:** Requisição bem-sucedida

**Cenários:**
- Login bem-sucedido
- Usuário autenticado encontrado
- Permissões obtidas com sucesso (incluindo permissões vazias)
- Refresh token renovado com sucesso
- Logout bem-sucedido

**Importante:** Permissões vazias deve retornar 200 com `permissions: []`, não 403 ou 401.

---

## COOKIES

### access_token
**Descrição:** JWT access token  
**Path:** `/`  
**SameSite:** `lax`  
**Secure:** `false` em localhost, `true` em produção  
**HttpOnly:** `true`  
**Max-Age:** `accessTokenExpiresInSeconds` (900 segundos = 15 minutos)

### refresh_token
**Descrição:** Refresh token  
**Path:** `/`  
**SameSite:** `lax`  
**Secure:** `false` em localhost, `true` em produção  
**HttpOnly:** `true`  
**Max-Age:** `refreshTokenExpiresInSeconds` (1209600 segundos = 14 dias)

### permissions
**Descrição:** Permissões do usuário em formato JSON  
**Path:** `/`  
**SameSite:** `lax`  
**Secure:** `false` em localhost, `true` em produção  
**HttpOnly:** `false` (frontend precisa ler)  
**Max-Age:** `accessTokenExpiresInSeconds` (900 segundos = 15 minutos)

### csrf
**Descrição:** CSRF token  
**Path:** `/`  
**SameSite:** `lax`  
**Secure:** `false` em localhost, `true` em produção  
**HttpOnly:** `false` (frontend precisa ler)  
**Max-Age:** `refreshTokenExpiresInSeconds` (1209600 segundos = 14 dias)

---

## CÓDIGOS DE PERMISSÃO

### Estrutura de Código
`module.resource.action`

**Exemplos:**
- `dashboard.view`
- `customers.view`
- `customers.manage`
- `products.view`
- `products.manage`
- `sales.view`
- `sales.manage`
- `finance.cash.view`
- `finance.cash.manage`
- `finance.assinaturas.visualizar`
- `finance.assinaturas.editar`
- `admin.access`
- `admin.users.manage`
- `admin.profiles.manage`
- `admin.permissions.manage`

**Módulos:**
- `dashboard` - Dashboard
- `customers` - Clientes
- `products` - Produtos
- `sales` - Vendas
- `finance` - Financeiro
- `admin` - Administração
- `stock` - Estoque
- `crm` - CRM
- `fiscal` - Fiscal

**Ações:**
- `view` - Visualizar
- `manage` - Gerenciar (criar, editar, excluir)
- `create` - Criar
- `edit` - Editar
- `delete` - Excluir
- `visualizar` - Visualizar (português)
- `editar` - Editar (português)

**Observação:** Padronizar para inglês (view, manage, create, edit, delete) em todo o sistema.

---

## ROLES

### Roles Definidas
- `administrador` - Administrador (acesso total)
- `gerente` - Gerente (acesso à maioria dos módulos, exceto admin)
- `financeiro` - Financeiro (accesso a financeiro e clientes)
- `fiscal` - Fiscal (acesso a fiscal e clientes)
- `vendedor` - Vendedor (acesso a vendas e clientes)
- `caixa` - Caixa (accesso a caixa e clientes)
- `recepcao` - Recepção (acesso a clientes)
- `atendimento` - Atendimento (acesso a clientes)
- `supervisor` - Supervisor (acesso a vendas, clientes, estoque)
- `auditor` - Auditor (acesso apenas visualização)
- `leitura` - Leitura (accesso apenas visualização)
- `portal_cliente` - Portal do Cliente (acesso limitado)

**Observação:** Roles são determinadas pelos perfis do usuário no banco de dados, não hardcoded.

---

## BRANCH SCOPE MODE

### Modos de Escopo de Filial
- `local` - Acesso apenas à filial do usuário
- `group` - Acesso às filiais do grupo
- `default` - `local`

**Observação:** branchScopeMode é determinado pelo perfil do usuário no banco de dados.

---

## CONTRATO FRONTEND - BACKEND

### Frontend Espera (AuthProvider.tsx)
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

### Backend Deve Retornar (GET /auth/me)
```json
{
  "data": {
    "id": "guid",
    "name": "Nome do Usuário",
    "email": "admin@empresa.com",
    "tenantId": "guid",
    "branchId": "guid",
    "role": "administrador",
    "branchScopeMode": "local",
    "allowedBranchIds": ["guid"],
    "isPortalOwner": false
  }
}
```

**Mapeamento:**
- `id` → `userId`
- `name` → `name`
- `role` → `role`
- `branchId` → `branchId`
- `branchScopeMode` → `branchScopeMode`
- `allowedBranchIds` → `allowedBranchIds`
- `isPortalOwner` → `isPortalOwner`
- `extraPermissions` → Não retornado pelo backend (deve vir de /permissions/my)
- `deniedPermissions` → Não retornado pelo backend (deve vir de /permissions/my)

**Observação:** `extraPermissions` e `deniedPermissions` devem ser calculados pelo frontend com base nas permissões retornadas por /permissions/my e no ROLE_PERMISSIONS (que deve ser removido).

---

## CONTRATO DE PERMISSÕES

### Frontend Espera (usePermissions.ts)
```typescript
{
  permissions: Record<string, boolean>
}
```

### Backend Deve Retornar (GET /permissions/my)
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

**Mapeamento:**
- `permissions` (array de strings) → `permissions` (objeto com boolean)

**Exemplo:**
```typescript
// Frontend converte array para objeto
const permissionsMap: Record<string, boolean> = {};
permissionsArray.forEach((code) => {
  permissionsMap[code] = true;
});
```

---

## CONTRATO DE REFRESH TOKEN

### Frontend Deve Enviar (POST /auth/refresh)
```json
{
  "refreshToken": "a1b2c3d4e5f6g7h8i9j0k1l2m3n4o5p6"
}
```

### Backend Deve Retornar (POST /auth/refresh)
```json
{
  "data": {
    "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "accessTokenExpiresInSeconds": 900,
    "refreshToken": "a1b2c3d4e5f6g7h8i9j0k1l2m3n4o5p6",
    "refreshTokenExpiresInSeconds": 1209600
  }
}
```

**Observação:** O backend pode retornar o mesmo refresh token ou um novo refresh token. O frontend deve atualizar ambos.

---

## CONTRATO DE LOGOUT

### Frontend Deve Enviar (POST /auth/logout)
```json
{}
```

### Backend Deve Retornar (POST /auth/logout)
```json
{
  "success": true
}
```

**Observação:** O backend deve invalidar todos os refresh tokens do usuário.

---

## CONTRATO DE SIGNUP

### Frontend Deve Enviar (POST /auth/signup-v2)
```json
{
  "tradeName": "Empresa Teste",
  "legalName": "Empresa Teste LTDA",
  "cnpj": "11444777000161",
  "stateRegistration": "ISENTO",
  "phone": "11988887777",
  "segment": "oticas",
  "branchCount": 1,
  "domainSlug": "empresateste",
  "firstName": "João",
  "lastName": "Silva",
  "cpf": "52998224725",
  "secondaryEmail": "joao.silva@empresateste.com",
  "whatsapp": "11988887777",
  "jobTitle": "Administrador",
  "password": "senha123",
  "planCode": "pro",
  "acceptTerms": true
}
```

### Backend Deve Retornar (POST /auth/signup-v2)
```json
{
  "data": {
    "auth": {
      "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
      "accessTokenExpiresInSeconds": 900,
      "refreshToken": "a1b2c3d4e5f6g7h8i9j0k1l2m3n4o5p6",
      "refreshTokenExpiresInSeconds": 1209600,
      "user": {
        "id": "guid",
        "name": "João Silva",
        "email": "joao.silva@empresateste.com",
        "tenantId": "guid"
      }
    },
    "internalEmail": "joao.silva@empresateste.oticasaas.com",
    "internalEmailDomain": "empresateste.oticasaas.com",
    "domainSlug": "empresateste",
    "planCode": "pro"
  }
}
```

---

## VALIDAÇÃO DE SENHA

### Backend Deve Validar
1. Usuário existe no banco
2. Usuário está ativo (status = "active")
3. Usuário não está bloqueado (is_locked = false)
4. Senha está correta (BCrypt.verify)
5. Tenant está ativo (status = "active")
6. Usuário pertence ao tenant (tenant_id do usuário = tenant_id do token)

### Frontend Deve Enviar
```json
{
  "email": "admin@empresa.com",
  "password": "senha123"
}
```

### Backend Deve Retornar
- 200 OK se credenciais válidas
- 401 Unauthorized se credenciais inválidas
- 400 Bad Request se dados inválidos

---

## CONFIGURAÇÃO JWT

### Backend Deve Configurar
```csharp
builder.Services
  .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
  .AddJwtBearer(options =>
  {
    options.TokenValidationParameters = new TokenValidationParameters
    {
      ValidateIssuer = true,
      ValidIssuer = builder.Configuration["Jwt:Issuer"],
      ValidateAudience = true,
      ValidAudience = builder.Configuration["Jwt:Audience"],
      ValidateIssuerSigningKey = true,
      IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
      ValidateLifetime = true,
      ClockSkew = TimeSpan.FromSeconds(30)
    };
  });
```

**Observação:** ValidateIssuer e ValidateAudience devem ser true.

---

## LOGS

### Backend Deve Logar
- Falha de autenticação (sem informações sensíveis)
- Erro de validação de token (sem token completo)
- Acesso negado (403) com motivo
- Erro interno (500) com stack trace apenas em desenvolvimento

### Backend NÃO Deve Logar
- Token completo (logar apenas tokenLength/tokenPrefix)
- Senha (nunca)
- Informações sensíveis do usuário (CPF, etc.)

---

## CONCLUSÃO

Este contrato define a interface oficial entre frontend e backend para autenticação, sessão, multi-tenant e permissões RBAC. Tanto o frontend quanto o backend devem seguir este contrato estritamente.

**Próximo Passo:** FASE 3 - Reconstruir Backend Auth
