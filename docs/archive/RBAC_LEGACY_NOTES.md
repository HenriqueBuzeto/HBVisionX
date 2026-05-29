# RBAC LEGACY NOTES

**Data de desativação:** 26/05/2026  
**Motivo:** Sistema desativou RBAC por permissões para simplificação temporária.  
**Objetivo:** Manter código e estruturas para referência futura, mas sem uso ativo.

---

## O que foi desativado

### Backend

#### Atributos e Middleware
- `HasPermissionAttribute.cs` - Atributo de autorização por permissão. Mantido para compatibilidade mas não executa validação de permissão, apenas verifica autenticação básica (userId e tenantId).
- `PermissionMiddleware.cs` - Middleware que adicionava claims de permissões ao HttpContext. Desativado, não é usado no fluxo ativo.
- `PermissionEvaluator.cs` - Avaliador de permissões do usuário. Desativado, não é usado no fluxo ativo.

#### Security (Authorization Handlers)
- `PermissionAuthorizationHandler.cs` - Handler para requisitos de autorização por permissão. Desativado, não é usado no fluxo ativo.
- `PermissionAuthorizationResultHandler.cs` - Handler para resultados de autorização. Desativado, não é usado no fluxo ativo.
- `PermissionPolicyProvider.cs` - Provider de políticas de autorização baseadas em permissões. Desativado, não é usado no fluxo ativo.
- `PermissionRequirement.cs` - Requisito de autorização para permissões. Desativado, não é usado no fluxo ativo.

#### Serviços e Controllers
- `PermissionService.cs` - Serviço de verificação de permissões. Mantido para compatibilidade (não quebrar build), mas não é usado no fluxo ativo.
- `AdminPermissionsController.cs` - Controller para gerenciamento de permissões. Endpoints desativados (todo o controller comentado).
- `AdminPermissionChangesController.cs` - Controller para histórico de alterações de permissões. Endpoints desativados (todo o controller comentado).
- `PermissionsController.cs` - Controller para permissões do usuário. Endpoint `/permissions/my` desativado.

#### Constants
- `PermissionConstants.cs` - Constantes de permissões e códigos do sistema. Mantido para compatibilidade mas não é usado no fluxo ativo.

#### Program.cs
- Registro de serviços RBAC comentados:
  - `PermissionEvaluator`
  - `PermissionPolicyProvider`
  - `PermissionAuthorizationHandler`
  - `PermissionAuthorizationResultHandler`
- `PermissionService` mantido registrado para compatibilidade (não quebrar build).

#### Controllers (HasPermission removidos)
Todos os atributos `[HasPermission]` foram removidos dos controllers:
- UsersController
- StockController
- SettingsEffectiveController
- SettingsCompanyController
- SettingsBranchesController
- SalesController
- FiscalSettingsController
- PdvOperatorsController
- FiscalSeriesController
- FiscalProviderSettingsController
- FiscalNfceController
- FiscalJobsController
- FiscalFilesController
- FiscalDocumentsController
- FiscalDocumentDownloadsController
- FiscalDashboardController
- FiscalDocumentCancelController
- FiscalCertificatesController
- FinanceSubscriptionsController
- FinanceSubscriptionInvoicesController
- FinanceCashSessionsController
- CustomersController
- DashboardController
- CrmController
- CompanyProfileController
- BranchesController
- AdminUsersController
- AdminSessionsController
- AdminSellerProfilesController
- AdminSecurityPoliciesController
- AdminGroupsController
- AdminDataMigrationTemplatesController
- AdminDataMigrationsController
- AdminAuditController

### Frontend

#### Hooks e HOCs
- `usePermissions.ts` - Hook para verificar permissões. Modificado para sempre retornar `true` (sem verificação de permissão).
- `withPermission.tsx` - HOC para proteger componentes baseados em permissões. Modificado para sempre renderizar children (sem verificação de permissão).

#### Providers
- `AuthProvider.tsx` - Provider de autenticação. Removida chamada para `/api/permissions/my`. `extraPermissions` sempre vazio.

#### Components
- `Sidebar.tsx` - Sidebar de navegação. Modificado para mostrar todos os itens sem verificação de permissão. `hasPermissionForItem` sempre retorna `true`, `filterItem` não filtra itens.

#### Serviços e Rotas
- `permissionsService.ts` - Serviço de API para permissões. Marcado como LEGACY_RBAC, mantido para compatibilidade mas não é usado no fluxo ativo.
- `app/api/permissions/my/route.ts` - Rota proxy para `/permissions/my`. Desativada, retorna 404.

#### Features
- `permissionCatalog.ts` - Catálogo de permissões. Marcado como LEGACY_RBAC, `PERMISSION_CATALOG` vazio, não usado no fluxo ativo.
- `permissions.ts` - Tipos de permissões e roles. Marcado como LEGACY_RBAC, `ROLE_PERMISSIONS` vazio, não usado no fluxo ativo.

---

## O que foi mantido (sem uso ativo)

### Database
Todas as tabelas de permissões foram mantidas no banco:
- `permissions`
- `profiles` (grupos de usuários)
- `profile_permissions`
- `user_permission_overrides`
- `permission_changes`

**Importante:** Nenhuma tabela foi dropada. As migrations também foram mantidas.

### Migrations
Todas as migrations relacionadas a RBAC foram mantidas:
- `20250417114600_AddPermissions.cs`
- `20250417114601_AddProfiles.cs`
- `20250417114602_AddProfilePermissions.cs`
- `20250417114603_AddUserPermissionOverrides.cs`
- `20250417114604_AddPermissionChanges.cs`

### Seeds
Os seeds de permissões foram mantidos (não foram removidos).

---

## Pontos a ignorar ao refazer RBAC

1. **HasPermissionAttribute:** Este atributo foi modificado para não validar permissões. Ao refazer RBAC, você pode:
   - Reutilizar a estrutura mas restaurar a validação real
   - Ou criar um novo atributo do zero com nova arquitetura

2. **PermissionService:** Este serviço é mantido apenas para compatibilidade (não quebrar build). Ao refazer RBAC:
   - Decida se vai reutilizar ou criar um novo serviço
   - Se criar novo, pode remover este service antigo

3. **Frontend usePermissions:** Este hook agora sempre retorna `true`. Ao refazer RBAC:
   - Restaurar a lógica real de verificação de permissões
   - Ou criar um novo hook com nova arquitetura

4. **Sidebar permissions:** O sidebar agora mostra todos os itens. Ao refazer RBAC:
   - Restaurar a lógica de filtragem por permissão
   - Ou criar uma nova lógica com nova arquitetura

5. **AuthProvider:** Não chama mais `/api/permissions/my`. Ao refazer RBAC:
   - Restaurar a chamada para carregar permissões
   - Ou criar um novo mecanismo de carregamento

6. **Tabelas de banco:** As tabelas antigas podem ser:
   - Reutilizadas se a nova arquitetura for compatível
   - Ou dropadas e criadas novas tabelas com nova estrutura

7. **Migrations:** As migrations antigas podem ser:
   - Mantidas se a nova arquitetura for compatível
   - Ou ignoradas e criar novas migrations do zero

---

## Como identificar código LEGACY_RBAC

Todo código marcado com o comentário:
```
// LEGACY_RBAC - Desativado em 26/05/2026
```

Este comentário indica que o código foi desativado como parte da simplificação temporária do RBAC.

---

## Status do sistema após desativação

- **Autenticação:** Funcionando normalmente (JWT, AuthController, TenantUserResolver)
- **Multi-tenancy:** Funcionando normalmente (tenantId, branchId)
- **Autorização:** Apenas `[Authorize]` (verifica se usuário está autenticado)
- **Permissões:** Desativadas (nenhuma verificação de permissão granular)
- **Sidebar:** Mostra todos os módulos para todos os usuários
- **Botões:** Não são desabilitados por permissão
- **Redirecionamentos:** Não há redirecionamento por falta de permissão

---

## Próximos passos para futuro RBAC

Ver arquivo `FUTURE_RBAC_REBUILD_CHECKLIST.md` para checklist detalhado de como reconstruir o RBAC no futuro.
