# HBVisionX — Gate Global 04-C: Permissões, Segurança e Isolamento Multi-Tenant
## Módulo: Comercial / Metas de Vendedores

---

### 1. Modelo de Autorização Enterprise

O módulo de Metas de Vendas atende às diretrizes de governança de segurança do HBVisionX:

1. **Agnóstico a Cargos:** Nenhuma autorização é avaliada por strings fixas de perfil (`Admin`, `Gerente` ou `Owner`).
2. **Autorização Declarativa Canônica:** Concedida unicamente via catálogo oficial em `Permissions.Sales.*`.
3. **Fail-Closed:** Tentativas de acesso sem token ou sem os escopos autorizados são barradas imediatamente com `HTTP 401 Unauthorized` ou `HTTP 403 Forbidden`.

---

### 2. Catálogo de Permissões Canônicas do Módulo

As permissões estão consolidadas no catálogo enterprise em `backend/src/OticaSaas.Api/Security/Permissions.cs`:

| Permissão Canônica | Código Canônico | Endpoint / Ação Protegida | Nível de Risco |
| :--- | :--- | :--- | :--- |
| `Permissions.Sales.GoalsView` | `sales.goals.view` | `GET /api/sales-goals`<br>`GET /api/sales-goals/{id}` | Baixo (Consulta de metas e progresso) |
| `Permissions.Sales.GoalsManage` | `sales.goals.manage` | `POST /api/sales-goals`<br>`POST /api/sales-goals/progress` | Alto (Criação de alvos e ajustes manuais) |

---

### 3. Isolamento de Tenant e Resolução de Escopo de Filial

#### 3.1. Isolamento Multi-Tenant
- O `TenantId` é extraído criptograficamente dos claims do JWT autenticado através do `TenantUserResolver`.
- Todas as operações em `SalesGoalQueriesHandler`, `CreateSalesGoalCommandHandler` e `UpdateSalesGoalProgressCommandHandler` contêm `WHERE TenantId == tenantId`.
- Um tenant jamais visualiza nem atualiza metas de outro inquilino.

#### 3.2. Resolução de Escopo de Filial (`BranchScopeResolver`)
- O `SalesGoalsApi` valida o usuário autenticado através do `BranchScopeResolver`:
  - **Escopo Local:** Vendedores e operadores locais são restritos à sua filial de lotação (`user.primaryBranchId`). Se tentarem enviar `X-Branch-Id` pertencente a outra loja, a consulta é restrita à sua própria loja.
  - **Escopo Grupo:** Gerentes regionais autorizados em múltiplas lojas (`UserScopes`) podem alternar entre elas; se tentarem acessar filial não autorizada, a API retorna `HTTP 403 Forbidden`.
  - **Escopo Global:** Diretores com permissão corporativa podem consolidar as metas de toda a rede de lojas.

