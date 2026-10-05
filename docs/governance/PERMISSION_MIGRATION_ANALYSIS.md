# Análise de Migração e Arquitetura de Permissões (ERP Ótica SaaS)

> [!NOTE]
> **STATUS DO DOCUMENTO: HISTÓRICO DE MIGRAÇÃO — PARTE DAS DECISÕES INICIAIS FOI SUPERADA PELA ARQUITETURA FINAL HOMOLOGADA.**  
> Este documento possui finalidade estrita de rastreabilidade de migração e histórico de transição.  
> A arquitetura final e vigente em **ARCHITECTURE FREEZE** encontra-se definida em:
> * [`Permissions.cs`](file:///backend/src/OticaSaas.Api/Security/Permissions.cs)
> * [`PermissionCatalogSeed.cs`](file:///backend/src/OticaSaas.Api/Security/PermissionCatalogSeed.cs)
> * [PERMISSION_FINAL_HOMOLOGATION_REPORT.md](file:///PERMISSION_FINAL_HOMOLOGATION_REPORT.md)
> * [PERMISSION_CATALOG.md](file:///PERMISSION_CATALOG.md)
> * [PERMISSION_COVERAGE_MATRIX.md](file:///PERMISSION_COVERAGE_MATRIX.md)
>
> **Decisões Iniciais Superadas (SUPERSEDED):**
> 1. *Baseline de 142 Permissões:* Superada pela expansão canônica final de **153 PermissionKeys**.
> 2. *Atualização O(N) de `auth_revision` em membros de grupo:* Substituída pela invalidação eficiente em **$O(1)$** via `Profile.GroupRevision` no snapshot do cache.
> 3. *L1 TTL como garantia de invalidação:* Substituída pelo mecanismo transacional de chave de cache combinada (`auth_revision` + `group_revision`).

---

## 1. Mapeamento de Estruturas: Estado Atual vs. Futuro

```
[Legado]                                                [Novo Modelo Enterprise]
---------------------------------------------------------------------------------------------------------
Permission (Code, Description)                     ->   Permission (Code, DisplayName, RiskLevel, Module, SupportsScope, SupportsPolicy, Dependencies, SortOrder)
Profile (Name, Hierarchy, IsSystem)                ->   Profile / AccessGroup (TenantId, Name, Description, HierarchyLevel, ConcurrencyVersion, IsSystem)
ProfilePermission (AccessMode: allow/deny/limited) ->   ProfilePermission (TenantId, ProfileId, PermissionId) [Somente ALLOW]
UserPermissionOverride (AccessMode: allow/deny)    ->   UserPermissionOverride (TenantId, UserId, PermissionId, AccessMode: 'allow'|'deny', Reason, ConcurrencyVersion)
UserScope (ScopeType: global/branch/group)         ->   UserBranchAccess (TenantId, UserId, BranchId) + DataScopeResolver por recurso
N/A (Limites numéricos hardcoded)                  ->   PolicyDefinitions / GroupPolicyValues / UserPolicyOverrides
N/A (Revogação JWT)                                ->   UserAuthorizationRevision (users.auth_revision) + Invalidação de Cache por Versão
PermissionEvaluator (Desativado)                   ->   Enterprise PermissionEngine + Shadow Mode Audit Logger
```

---

## 2. Decisões Arquiteturais Críticas Homologadas

### A. Mecanismo Canônico do Diretor do Tenant
* **Fonte Única de Verdade:** Identificado exclusivamente pelo campo de sistema `User.IsTenantDirector = true` (com papel reservado imutável `TENANT_DIRECTOR`).
* **Isolamento Absoluto:** O Diretor tem concessão automática a todas as permissões do seu próprio `TenantId`, mas as queries obrigatoriamente aplicam `WHERE TenantId == CurrentTenantId`.
* **Proteção do Último Diretor:** A API de administração bloqueia exclusão ou desativação via transação isolada (`SERIALIZABLE` ou lock com `SELECT ... FOR UPDATE`), garantindo que nenhum tenant fique sem diretor.
* **Imunidade de Edição:** Gerentes ou outros operadores não-diretores não podem alterar, rebaixar ou resetar credenciais de um usuário com `IsTenantDirector == true`.

### B. Revogação Imediata e Versionamento de Autorização (`auth_revision`)
* **Problema:** Mutações em grupos afetam múltiplos usuários simultaneamente; apenas colocar versão no JWT não invalida sessões ativas se o backend não checar server-side.
* **Solução:**
  1. A tabela `users` possui `auth_revision (int)` e a tabela `profiles` possui `group_revision (int)`.
  2. O cache de autorização do usuário tem a chave: `perm_snapshot:{TenantId}:{UserId}:{UserAuthRevision}:{GroupRevisionsHash}`.
  3. Quando um grupo é modificado pelo gestor:
     * O backend executa `UPDATE profiles SET group_revision = group_revision + 1 WHERE id = @ProfileId;`
     * E atualiza `UPDATE users SET auth_revision = auth_revision + 1 WHERE id IN (SELECT user_id FROM user_profiles WHERE profile_id = @ProfileId);`
  4. O token JWT carrega o `uid` e `tenant_id`. Em cada requisição protegida, o servidor busca a revisão rápida (via cache L1 em memória com TTL de 30s ou Redis) e descarta o snapshot de permissões instantaneamente se a revisão mudou.

### C. Desacoplamento entre Data Scope e RBAC
* O **PermissionEngine** avalia se o usuário possui a capacidade (ex: `sales.view`).
* O **IDataScopeResolver<TResource>** aplica o filtro de visibilidade sobre os registros:
  * `Vendas`: `OWN` filtra `SellerUserId == CurrentUserId`; `BRANCH` filtra `BranchId == CurrentBranchId`; `MULTI_BRANCH` filtra `BranchId IN (AllowedBranches)`.
  * `Clientes`: Compartilhado no tenant (com proteção para dados sensíveis).
  * `Estoque`: Filtrado por filial.

### D. Teto de Gestão Delegada (Management Ceiling)
* Um gestor com `admin.users.manage` só pode atribuir grupos e permissões pertencentes ao seu próprio conjunto de permissões delegáveis (`GrantablePermissions`).
* É terminantemente proibido um usuário editar seu próprio perfil de segurança.

---

## 3. Estratégia de Transição em Shadow Mode (Rollout Seguro)

Como a baseline atual possui 173 endpoints com `[Authorize]` genérico e o frontend está em `return true`, a ativação súbita de `Default DENY` bloquearia os operadores. O cronograma de rollout será:

1. **Fase A (Fundação & Seed):** Schema atualizado, catálogo de 142 permissões populado, grupos padrão criados e associados aos usuários existentes conforme seus cargos atuais.
2. **Fase B (Permission Engine em Shadow Mode):** O backend avalia as permissões em todas as requisições. Se uma ação for negada pelo motor de autorização, a requisição **não é bloqueada**, mas grava um evento em `security_audit_events` com status `SHADOW_DENIED`.
3. **Fase C (Validação & Ajuste de Perfis):** Análise dos logs de Shadow Mode para garantir que nenhum vendedor ou caixa esteja sofrendo falsos positivos de negação.
4. **Fase D (Enforcement Progressivo):**
   * Lote 1: Endpoints Críticos (Cancelamento de Venda, DRE, Fiscal, Administração).
   * Lote 2: Financeiro e Estoque.
   * Lote 3: Vendas, PDV e Cadastros.
5. **Fase E (Default DENY Global):** Desativação do Shadow Mode e ativação do bloqueio rigoroso server-side e client-side.
