# HBVisionX — Gate Global 04-B: Permissões, Segurança e Isolamento Multi-Tenant
## Módulo: Comercial / Comissões de Vendedores

---

### 1. Modelo de Autorização Enterprise

O módulo de Comissões aplica as diretrizes de segurança enterprise consolidadas no HBVisionX:

1. **Role-Agnostic (Agnóstico a Nomes Fixos de Cargos):**
   - Nenhuma decisão de autorização utiliza strings de cargo como `"Director"`, `"Gerente"` ou `"Admin"`.
   - Todas as operações exigem a posse explícita de chaves de permissão canônicas (`PermissionKeys`).
2. **Princípio do Menor Privilégio:**
   - Visualização de relatórios e extratos de comissão é segregada da permissão de aprovação e liquidação financeira.
3. **Fail-Closed (Segurança por Padrão):**
   - Requisições sem permissão correspondente são rejeitadas imediatamente no pipeline HTTP com `HTTP 403 Forbidden`.

---

### 2. Catálogo de Permissões Canônicas

Consolidadas em `Permissions.Commissions` (`backend/src/OticaSaas.Api/Security/Permissions.cs`):

| Permissão Canônica | Código Canônico | Endpoint / Ação Protegida |
| :--- | :--- | :--- |
| `Permissions.Commissions.View` | `commissions.view` | `GET /api/commissions`<br>`GET /api/commissions/{id}` |
| `Permissions.Commissions.Settle` | `commissions.settle` | `POST /api/commissions/generate/{saleId}`<br>`POST /api/commissions/reverse`<br>`POST /api/commissions/approve`<br>`POST /api/commissions/settle` |

---

### 3. Isolamento de Tenant e Resolução de Escopo de Filial

#### 3.1. Isolamento Multi-Tenant
- O `TenantId` é extraído criptograficamente do token JWT do usuário autenticado via `TenantUserResolver`.
- Todas as consultas às tabelas `commission_entries`, `commission_rules` e `commission_adjustments` contêm a cláusula mandatória `WHERE TenantId == tenantId`.
- Nenhum usuário pode visualizar ou manipular comissões de outro inquilino (*tenant*).

#### 3.2. Escopo de Filial (`BranchScopeResolver`)
- O `CommissionsController` submete o usuário logado e os cabeçalhos recebidos ao `BranchScopeResolver`:
  - **Modo Local:** O usuário está restrito à sua filial primária (`user.primaryBranchId`). Se tentar enviar `X-Branch-Id` de outra loja, a consulta é travada em sua filial local.
  - **Modo Grupo:** O usuário possui acesso a uma lista explícita de filiais (`UserScopes`). Se o `X-Branch-Id` solicitado não constar na lista autorizada, a API retorna `HTTP 403 Forbidden`.
  - **Modo Global:** O usuário possui escopo global (`*`) e pode alternar livremente entre as filiais da sua organização.

