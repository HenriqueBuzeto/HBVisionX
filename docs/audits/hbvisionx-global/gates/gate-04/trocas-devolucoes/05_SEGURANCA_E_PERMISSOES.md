# HBVisionX — Gate Global 04-A: Segurança, Permissões e Isolamento Multi-Tenant
## Módulo: Comercial / Trocas e Devoluções

---

### 1. Princípios de Segurança e Modelo de Autorização

O módulo de Trocas e Devoluções obedece rigorosamente às diretrizes enterprise de segurança estabelecidas nos Gates 01, 02 e 03.1:

1. **Agnóstico a Cargos (Role-Agnostic):** Nenhuma autorização é concedida com base em nomes fixos de perfis ou cargos no código (como `Director`, `Admin` ou `Owner`).
2. **Autorização Canônica Declarativa:** O acesso aos recursos é concedido exclusivamente através da posse explícita das chaves de permissão canônicas (`PermissionKeys`).
3. **Fail-Closed (Segurança por Padrão):** Caso o token JWT não contenha a permissão necessária ou o usuário pertença a outro tenant, o acesso é negado imediatamente com HTTP 401 ou HTTP 403.

---

### 2. Matriz de Permissões Canônicas do Módulo

As permissões estão consolidadas no catálogo enterprise em `backend/src/OticaSaas.Api/Security/Permissions.cs`:

| Permissão Canônica | Código Canônico | Endpoint / Ação Protegida | Nível de Risco |
| :--- | :--- | :--- | :--- |
| `Permissions.Returns.View` | `returns.view` | `GET /api/returns`<br>`GET /api/returns/{id}`<br>`GET /api/returns/sales/lookup` | Baixo (Leitura e consulta) |
| `Permissions.Returns.Create` | `returns.create` | `POST /api/returns` | Médio (Registro de solicitação) |
| `Permissions.Returns.Process` | `returns.process` | `POST /api/returns/{id}/process` | Alto (Movimentação física de estoque e estorno financeiro) |
| `Permissions.Returns.Cancel` | `returns.cancel` | `POST /api/returns/{id}/cancel` | Médio (Cancelamento e estorno de solicitação) |

---

### 3. Isolamento Estrito de Tenant e Filial

#### 3.1. Isolamento Multi-Tenant (Tenant Boundary)
- O `TenantId` **nunca** é recebido como parâmetro livre pelo corpo da requisição nem pela query string do cliente.
- O `TenantUserResolver` extrai o `TenantId` validado e autenticado a partir dos claims criptográficos do JWT do usuário logado.
- Todas as queries do EF Core (`ReturnQueriesHandler`, `CreateReturnCommandHandler`, `ProcessReturnCommandHandler`, `CancelReturnCommandHandler`) injetam explicitamente `WHERE r.TenantId == request.TenantId`.
- **Garantia Técnica:** É impossível para um usuário do Tenant A visualizar, criar, processar ou cancelar devoluções pertencentes ao Tenant B, mesmo manipulando identificadores de vendas ou devoluções na URL.

#### 3.2. Isolamento e Filtragem por Filial (`BranchId`)
- A requisição encaminha a filial de trabalho através do cabeçalho `X-Branch-Id`.
- Na listagem de devoluções (`GetReturnsListQuery`), quando o `BranchId` é fornecido, a consulta filtra exclusivamente as operações da respectiva filial.
- Caso o usuário possua escopo consolidado multi-filial (permissão global), ele pode alternar entre filiais ou visualizar o consolidado, sem jamais violar a fronteira do seu próprio `TenantId`.

---

### 4. Trilha de Auditoria e Imutabilidade

Todas as mutações relevantes no ciclo de vida de uma devolução são auditadas de forma indelével:
- A entidade `ReturnEventLog` persiste o `ActorId` (GUID do usuário), `ActorName`, `EventType` e um carimbo UTC `CreatedAtUtc`.
- O payload de contexto (`MetadataJson`) armazena os parâmetros da decisão (ex: motivo do cancelamento, justificativa de avaria ou valores de comissão estornados).
- Logs de evento são somente-inserção (*append-only*), sem possibilidade de edição ou exclusão via API.

