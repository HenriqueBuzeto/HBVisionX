# REMOVE_RBAC_PLANO.md
Auditoria para desativação controlada de RBAC/permissões/bloqueios de acesso

**Objetivo:** Desativar RBAC do fluxo ativo mantendo código legado marcado e banco intacto para futuro refazimento do zero.

**Estratégia:** Não deletar, apenas desativar e marcar como LEGACY_RBAC.

**Data:** 26/05/2026

---

## 1. Backend — Arquivos que usam permissão

### 1.1 Atributos e Policies
| Arquivo | Função Atual | Recomendação |
|---------|-------------|--------------|
| `backend/src/OticaSaas.Api/Attributes/HasPermissionAttribute.cs` | Atributo de autorização que verifica permissões antes de executar endpoints | **MARCAR COMO LEGACY_RBAC** - Comentar validação, manter arquivo |
| `backend/src/OticaSaas.Api/Security/PermissionAuthorizationHandler.cs` | Handler de autorização para políticas de permissão | **MARCAR COMO LEGACY_RBAC** - Comentar uso, manter arquivo |
| `backend/src/OticaSaas.Api/Security/PermissionAuthorizationResultHandler.cs` | Result handler para autorização de permissão | **MARCAR COMO LEGACY_RBAC** - Comentar uso, manter arquivo |
| `backend/src/OticaSaas.Api/Security/PermissionEvaluator.cs` | Avaliador de permissões | **MARCAR COMO LEGACY_RBAC** - Comentar uso, manter arquivo |
| `backend/src/OticaSaas.Api/Security/PermissionPolicyProvider.cs` | Provider de políticas de permissão | **MARCAR COMO LEGACY_RBAC** - Comentar uso, manter arquivo |
| `backend/src/OticaSaas.Api/Security/PermissionRequirement.cs` | Requisito para autorização de permissão | **MARCAR COMO LEGACY_RBAC** - Comentar uso, manter arquivo |

### 1.2 Services
| Arquivo | Função Atual | Recomendação |
|---------|-------------|--------------|
| `backend/src/OticaSaas.Api/Services/IPermissionService.cs` | Interface do serviço de permissões | **MANTER (LEGACY_RBAC)** - Não usar no fluxo ativo |
| `backend/src/OticaSaas.Api/Services/PermissionService.cs` | Implementação do serviço de permissões (cálculo de permissões efetivas) | **MANTER (LEGACY_RBAC)** - Não usar no fluxo ativo |
| `backend/src/OticaSaas.Api/Middleware/PermissionMiddleware.cs` | Middleware para verificação de permissões | **MARCAR COMO LEGACY_RBAC** - Comentar registro no Program.cs |
| `backend/src/OticaSaas.Api/Constants/PermissionConstants.cs` | Constantes de permissões | **MANTER (LEGACY_RBAC)** - Não usar no fluxo ativo |

### 1.3 Controllers com [HasPermission]
| Arquivo | Função Atual | Recomendação |
|---------|-------------|--------------|
| `backend/src/OticaSaas.Api/Controllers/AdminPermissionsController.cs` | CRUD de permissões (admin) | **MARCAR COMO LEGACY_RBAC** - Comentar endpoints |
| `backend/src/OticaSaas.Api/Controllers/AdminPermissionChangesController.cs` | Log de mudanças de permissões | **MARCAR COMO LEGACY_RBAC** - Comentar endpoints |
| `backend/src/OticaSaas.Api/Controllers/AdminUsersController.cs` | Gerenciamento de usuários | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/AdminGroupsController.cs` | Gerenciamento de grupos | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/AdminSellerProfilesController.cs` | Perfis de vendedor | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/AdminSessionsController.cs` | Gerenciamento de sessões | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/AdminSecurityPoliciesController.cs` | Políticas de segurança | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/AdminAuditController.cs` | Auditoria | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/AdminDataMigrationsController.cs` | Migrações de dados | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/AdminDataMigrationTemplatesController.cs` | Templates de migração | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/BranchesController.cs` | Gerenciamento de filiais | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/CompanyProfileController.cs` | Perfil da empresa | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/CrmController.cs` | CRM | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/DashboardController.cs` | Dashboard | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/FinanceCashSessionsController.cs` | Sessões de caixa | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/FinanceSubscriptionInvoicesController.cs` | Faturas de assinatura | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/FinanceSubscriptionsController.cs` | Assinaturas | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/FiscalCertificatesController.cs` | Certificados fiscais | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/FiscalDashboardController.cs` | Dashboard fiscal | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/FiscalDocumentCancelController.cs` | Cancelamento de documentos fiscais | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/FiscalDocumentDownloadsController.cs` | Download de documentos fiscais | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/FiscalDocumentsController.cs` | Documentos fiscais | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/FiscalFilesController.cs` | Arquivos fiscais | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/FiscalJobsController.cs` | Jobs fiscais | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/FiscalNfceController.cs` | NFC-e | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/FiscalProviderSettingsController.cs` | Configurações de provider fiscal | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/FiscalSeriesController.cs` | Séries fiscais | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/FiscalSettingsController.cs` | Configurações fiscais | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/PdvOperatorsController.cs` | Operadores de PDV | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/SalesController.cs` | Vendas | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/SettingsBranchesController.cs` | Configurações de filiais | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/SettingsEffectiveController.cs` | Configurações efetivas | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/SettingsCompanyController.cs` | Configurações da empresa | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/StockController.cs` | Estoque | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/UsersController.cs` | Usuários | **REMOVER ATRIBUTO** - Remover [HasPermission] |
| `backend/src/OticaSaas.Api/Controllers/CustomersController.cs` | Clientes | **REMOVER ATRIBUTO** - Remover [HasPermission] |

### 1.4 Controllers de Permissões
| Arquivo | Função Atual | Recomendação |
|---------|-------------|--------------|
| `backend/src/OticaSaas.Api/Controllers/PermissionsController.cs` | Endpoint `/permissions/my` para buscar permissões do usuário | **MARCAR COMO LEGACY_RBAC** - Comentar endpoint |
| `backend/src/OticaSaas.Api/Controllers/AuthController.cs` | Auth (login/me/refresh/logout) | **MANTER** - Não depende de permissões |

### 1.5 Program.cs
| Item | Função Atual | Recomendação |
|------|-------------|--------------|
| Registro de PermissionService | Injeção de dependência | **MANTER (LEGACY_RBAC)** - Não remover para não quebrar build |
| Registro de policies de permissão | Configuração de autorização | **COMENTAR (LEGACY_RBAC)** - Marcar como desativado |

---

## 2. Frontend — Arquivos que usam permissão

### 2.1 Hooks e Providers
| Arquivo | Função Atual | Recomendação |
|---------|-------------|--------------|
| `hooks/usePermissions.ts` | Hook para verificar permissões no frontend | **MARCAR COMO LEGACY_RBAC** - Comentar uso, retornar sempre true |
| `components/providers/AuthProvider.tsx` | Provider de autenticação que carrega permissões | **MODIFICAR** - Remover chamada para `/api/permissions/my` |
| `components/withPermission.tsx` | HOC para proteger componentes por permissão | **MARCAR COMO LEGACY_RBAC** - Comentar uso, retornar children sempre |

### 2.2 Layout e Menu
| Arquivo | Função Atual | Recomendação |
|---------|-------------|--------------|
| `components/layout/Sidebar.tsx` | Sidebar que usa permissões para mostrar/ocultar itens | **MODIFICAR** - Mostrar todos os itens independentemente de permissão |
| `app/(app)/administracao/permissoes/page.tsx` | Página de administração de permissões | **MARCAR COMO LEGACY_RBAC** - Comentar página |

### 2.3 Serviços
| Arquivo | Função Atual | Recomendação |
|---------|-------------|--------------|
| `services/permissionsService.ts` | Serviço para buscar permissões | **MANTER (LEGACY_RBAC)** - Não usar no fluxo ativo |
| `app/api/permissions/my/route.ts` | Proxy para `/permissions/my` do backend | **MARCAR COMO LEGACY_RBAC** - Comentar endpoint |

### 2.4 Features de RBAC
| Arquivo | Função Atual | Recomendação |
|---------|-------------|--------------|
| `features/admin/rbac/hooks.ts` | Hooks para RBAC admin | **MANTER (LEGACY_RBAC)** - Não usar no fluxo ativo |
| `features/registry/security/permissionCatalog.ts` | Catálogo de permissões | **MANTER (LEGACY_RBAC)** - Não usar no fluxo ativo |
| `features/registry/security/permissions.ts` | Definições de permissões | **MANTER (LEGACY_RBAC)** - Não usar no fluxo ativo |

### 2.5 Cookies e Cache
| Item | Função Atual | Recomendação |
|------|-------------|--------------|
| Cookie `user_permissions` | Armazena permissões do usuário | **REMOVER** - Não setar mais no AuthProvider |
| LocalStorage/SessionStorage de permissões | Cache de permissões | **LIMPAR** - Documentar para limpar manualmente |

---

## 3. Banco de Dados

### 3.1 Tabelas Relacionadas a Permissões
| Tabela | Função | Recomendação |
|--------|--------|--------------|
| `permissions` | Catálogo de permissões | **MANTER (LEGACY_RBAC)** - Não dropar, pode ser usado futuramente |
| `profile_permissions` | Permissões por perfil | **MANTER (LEGACY_RBAC)** - Não dropar, pode ser usado futuramente |
| `user_permission_overrides` | Overrides de permissões por usuário | **MANTER (LEGACY_RBAC)** - Não dropar, pode ser usado futuramente |
| `permission_change_logs` | Log de mudanças de permissões | **MANTER (LEGACY_RBAC)** - Não dropar, pode ser usado futuramente |
| `profiles` | Perfis de usuário (RBAC) | **MANTER (LEGACY_RBAC)** - Não dropar, pode ser usado futuramente |
| `user_profiles` | Vínculo usuário-perfil | **MANTER (LEGACY_RBAC)** - Não dropar, pode ser usado futuramente |

### 3.2 Migrations
| Migration | Função | Recomendação |
|----------|--------|--------------|
| `20260519100000_SeedRbacPermissionsAndProfiles.cs` | Seed de permissões e perfis RBAC | **MANTER (LEGACY_RBAC)** - Não apagar |
| `20260525135139_UpdateDashboardPermissionResource.cs` | Atualização de permissão dashboard | **MANTER (LEGACY_RBAC)** - Não apagar |
| `20260525140050_UpdateDashboardPermissionResourceBack.cs` | Rollback de permissão dashboard | **MANTER (LEGACY_RBAC)** - Não apagar |
| `20260525160000_FixPermissionLanguageToEnglish.cs` | Correção de linguagem (PT → EN) | **MANTER (LEGACY_RBAC)** - Não apagar |

### 3.3 Seeds
| Arquivo | Função | Recomendação |
|---------|--------|--------------|
| `backend/seed_rbac_permissions.sql` | Seed de permissões RBAC | **MANTER (LEGACY_RBAC)** - Não apagar |

### 3.4 Configurações de Entity
| Arquivo | Função | Recomendação |
|---------|--------|--------------|
| `backend/src/OticaSaas.Infrastructure/Persistence/Configurations/PermissionConfiguration.cs` | Configuração da entidade Permission | **MANTER (LEGACY_RBAC)** - Não apagar |
| `backend/src/OticaSaas.Infrastructure/Persistence/Configurations/ProfilePermissionConfiguration.cs` | Configuração da entidade ProfilePermission | **MANTER (LEGACY_RBAC)** - Não apagar |
| `backend/src/OticaSaas.Infrastructure/Persistence/Configurations/UserPermissionOverrideConfiguration.cs` | Configuração da entidade UserPermissionOverride | **MANTER (LEGACY_RBAC)** - Não apagar |
| `backend/src/OticaSaas.Infrastructure/Persistence/Configurations/PermissionChangeLogConfiguration.cs` | Configuração da entidade PermissionChangeLog | **MANTER (LEGACY_RBAC)** - Não apagar |

---

## 4. Documentos Antigos

### 4.1 Documentos Temporários de RBAC/QA
| Arquivo | Classificação | Recomendação |
|---------|---------------|--------------|
| `AUTH_RBAC_DIAGNOSTICO.md` | Relatório temporário de diagnóstico | **MOVER PARA /docs/archive** |
| `AUTH_RBAC_CONTRATO_FINAL.md` | Contrato RBAC final | **MOVER PARA /docs/archive** |
| `AUTH_RBAC_VALIDACAO_FINAL.md` | Validação RBAC final | **MOVER PARA /docs/archive** |
| `AUTH_RBAC_QA_FINAL.md` | QA RBAC final | **MOVER PARA /docs/archive** |
| `AUTH_RBAC_QA_RESULTADO.md` | Resultado QA RBAC | **MOVER PARA /docs/archive** |
| `RBAC_PERMISSIONS_AUDIT.md` | Auditoria de permissões | **MOVER PARA /docs/archive** |
| `RBAC_IMPLEMENTACAO_FINAL.md` | Implementação RBAC final | **MOVER PARA /docs/archive** |
| `RBAC_CONTRATO_FINAL.md` | Contrato RBAC final | **MOVER PARA /docs/archive** |
| `QA_E2E_RESULTADO.md` | Resultado QA E2E | **MOVER PARA /docs/archive** |
| `VALIDACAO_CONTRATO_FRONTEND_BACKEND.md` | Validação contrato frontend/backend | **MOVER PARA /docs/archive** |
| `REDIRECT_DIAGNOSTICO.md` | Diagnóstico de redirecionamento | **MOVER PARA /docs/archive** |

### 4.2 Documentos a Manter
| Arquivo | Motivo |
|---------|--------|
| `DEV_COMMANDS.md` | Comandos oficiais do projeto |
| `README.md` | Documentação principal |
| `TECHNICAL_DEBT.md` | Dívida técnica (pode conter itens não relacionados a RBAC) |
| `backend/SEED_README.md` | Documentação de seed |

---

## 5. Plano de Execução Seguro

### Etapa 1: Marcar RBAC como LEGACY no backend
1. Adicionar comentário `// LEGACY_RBAC - Desativado em 26/05/2026` no topo dos arquivos:
   - `HasPermissionAttribute.cs`
   - `PermissionAuthorizationHandler.cs`
   - `PermissionAuthorizationResultHandler.cs`
   - `PermissionEvaluator.cs`
   - `PermissionPolicyProvider.cs`
   - `PermissionRequirement.cs`
   - `PermissionMiddleware.cs`
   - `PermissionConstants.cs`
2. Comentar validação em `HasPermissionAttribute` para sempre retornar `true`
3. Comentar registro de policies de permissão no `Program.cs` com marca `// LEGACY_RBAC`
4. Comentar endpoints em `AdminPermissionsController` e `AdminPermissionChangesController`
5. Comentar endpoint `/permissions/my` em `PermissionsController`
6. Build e testar backend

### Etapa 2: Marcar RBAC como LEGACY no frontend
1. Adicionar comentário `// LEGACY_RBAC - Desativado em 26/05/2026` no topo dos arquivos:
   - `usePermissions.ts`
   - `withPermission.tsx`
   - `permissionsService.ts`
   - `permissionCatalog.ts`
   - `permissions.ts`
   - `app/api/permissions/my/route.ts`
2. Modificar `usePermissions.ts` para retornar sempre `true`
3. Modificar `withPermission.tsx` para sempre renderizar children
4. Modificar `AuthProvider.tsx` para remover chamada para `/api/permissions/my`
5. Remover set de cookie `user_permissions`
6. Build e testar frontend

### Etapa 3: Restaurar sidebar completa
1. Modificar `Sidebar.tsx` para mostrar todos os itens independentemente de permissão
2. Remover verificação de `can()` nos itens do menu
3. Testar sidebar com usuário admin e usuário vendedor

### Etapa 4: Remover atributos [HasPermission] dos controllers
1. Remover `[HasPermission]` de todos os controllers listados na seção 1.3
2. Substituir por `[Authorize]` onde fizer sentido para autenticação básica
3. Build e testar backend

### Etapa 5: Limpar cookies/cache antigos
1. Documentar instruções para limpar cookies `user_permissions`
2. Documentar instruções para limpar localStorage/sessionStorage
3. Testar login fresh sem cache

### Etapa 6: Arquivar .md antigos
1. Criar diretório `/docs/archive` se não existir
2. Mover documentos temporários de RBAC/QA para `/docs/archive`
3. Manter `DEV_COMMANDS.md`, `README.md`, `TECHNICAL_DEBT.md`

### Etapa 7: Criar documentação de LEGACY
1. Criar `docs/archive/RBAC_LEGACY_NOTES.md` explicando:
   - O que foi desativado
   - O que foi mantido apenas por compatibilidade
   - Quais arquivos não são mais usados no fluxo ativo
   - Quais tabelas ficaram no banco
   - Quais pontos devem ser ignorados quando o RBAC for refeito do zero

### Etapa 8: Criar checklist para futuro
1. Criar `FUTURE_RBAC_REBUILD_CHECKLIST.md` com:
   - Começar do zero usando nova arquitetura
   - Revisar tabelas antigas antes de reutilizar
   - Decidir se vai migrar ou dropar tabelas antigas
   - Criar novo contrato RBAC
   - Implementar depois com testes

### Etapa 9: Build e testes
1. Build backend: `dotnet build backend/src/OticaSaas.Api/OticaSaas.Api.csproj`
2. Typecheck frontend: `npm run typecheck`
3. Build frontend: `npm run build`
4. Testar login admin
5. Testar login vendedor
6. Testar acesso a todas as páginas
7. Testar PDV
8. Testar dashboard
9. Testar cadastros
10. Testar financeiro
11. Testar fiscal
12. Testar estoque

---

## 6. Critérios de Aceite

O sistema será considerado simplificado quando:

- ✅ Login funciona normalmente (usuário/senha corretos)
- ✅ Não há bloqueios por permissão em endpoints backend
- ✅ Não há bloqueios por permissão em páginas frontend
- ✅ Sidebar mostra todos os módulos para todos os usuários
- ✅ Botões não são desabilitados por permissão
- ✅ Não há redirecionamentos por falta de permissão
- ✅ Multi-tenant continua funcionando
- ✅ TenantId e BranchId continuam sendo validados
- ✅ PDV, dashboard, cadastros, financeiro, fiscal, estoque funcionam
- ✅ Cookies de sessão (JWT) continuam funcionando
- ✅ AuthController (login/me/refresh/logout) continua funcionando
- ✅ Tabelas de permissões não foram dropadas (mantidas para futuro)
- ✅ Documentos temporários arquivados
- ✅ Arquivos RBAC marcados com `// LEGACY_RBAC`
- ✅ `docs/archive/RBAC_LEGACY_NOTES.md` criado
- ✅ `FUTURE_RBAC_REBUILD_CHECKLIST.md` criado

---

## 7. Riscos e Mitigações

### Risco 1: Quebrar funcionalidades que dependem de permissões
**Mitigação:** Testar exaustivamente após cada etapa. Manter código de permissões marcado como LEGACY_RBAC, não deletado.

### Risco 2: Expor endpoints sensíveis sem proteção
**Mitigação:** O sistema é multi-tenant e continua validando TenantId. A autenticação JWT continua funcionando. Apenas a autorização por permissão é desativada. Usar `[Authorize]` onde fizer sentido para autenticação básica.

### Risco 3: Dificuldade em reativar RBAC no futuro
**Mitigação:** Manter todo o código de permissões marcado como LEGACY_RBAC, não deletado. Manter tabelas do banco. Manter migrations e seeds. Criar documentação clara em `RBAC_LEGACY_NOTES.md` e `FUTURE_RBAC_REBUILD_CHECKLIST.md`.

### Risco 4: Deixar chamadas quebradas ou dependências escondidas
**Mitigação:** Remover chamadas para `/permissions/my` do frontend. Não remover PermissionService se causar quebra de build. Marcar tudo claramente como LEGACY_RBAC.

---

## 8. Próximos Passos

Aguardar aprovação do usuário para executar:
- **FASE 2:** Execução do plano de remoção de RBAC
