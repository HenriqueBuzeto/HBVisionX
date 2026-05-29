# FUTURE RBAC REBUILD CHECKLIST

**Data de criação:** 26/05/2026  
**Objetivo:** Checklist para reconstruir o módulo RBAC do zero com nova arquitetura.

---

## Pré-requisitos

- [ ] Revisar `docs/archive/RBAC_LEGACY_NOTES.md` para entender o que foi desativado
- [ ] Revisar arquivos arquivados em `docs/archive/` para entender a arquitetura antiga
- [ ] Definir novos requisitos RBAC com stakeholders
- [ ] Definir nova arquitetura RBAC (diferente da antiga)

---

## Passo 1: Planejamento da nova arquitetura

- [ ] Definir modelo de permissões (role-based, attribute-based, híbrido?)
- [ ] Definir granularidade (module.action.resource ou outro formato?)
- [ ] Definir como permissões serão gerenciadas (UI, API, ambos?)
- [ ] Definir como permissões serão carregadas no frontend
- [ ] Definir como permissões serão validadas no backend
- [ ] Definir estratégia para overrides por usuário
- [ ] Definir estratégia para perfis/grupos de usuários
- [ ] Definir estratégia para auditoria de permissões

---

## Passo 2: Decisão sobre banco de dados

### Opção A: Reutilizar tabelas antigas
- [ ] Analisar estrutura das tabelas antigas (`permissions`, `profiles`, `profile_permissions`, `user_permission_overrides`, `permission_changes`)
- [ ] Verificar se a estrutura é compatível com nova arquitetura
- [ ] Se compatível, reutilizar tabelas existentes
- [ ] Se necessário, adicionar novas colunas/índices
- [ ] Criar migrations para alterações necessárias

### Opção B: Criar novas tabelas
- [ ] Criar novas migrations com nova estrutura
- [ ] Decidir o que fazer com tabelas antigas:
  - [ ] Manter para referência/histórico
  - [ ] Renomear com prefixo `legacy_`
  - [ ] Drop após migração de dados (se necessário)
- [ ] Criar seeds para novas tabelas

---

## Passo 3: Implementação Backend

### Novos serviços e componentes
- [ ] Criar novo `IPermissionService` (ou reutilizar antigo com nova implementação)
- [ ] Criar novo atributo de autorização (ou restaurar `HasPermissionAttribute` com nova lógica)
- [ ] Criar novo middleware (se necessário)
- [ ] Criar novos authorization handlers (se necessário)
- [ ] Criar novos controllers para gerenciamento de permissões (se necessário)

### Integração com Program.cs
- [ ] Registrar novos serviços de permissão
- [ ] Registrar novos handlers/requirements (se necessário)
- [ ] Configurar políticas de autorização (se necessário)

### Controllers
- [ ] Adicionar atributos de permissão nos controllers (nova sintaxe)
- [ ] Remover ou comentar atributos antigos (se ainda existirem)
- [ ] Testar endpoints com e sem permissões

---

## Passo 4: Implementação Frontend

### Novos hooks e componentes
- [ ] Criar novo `usePermissions` hook (ou restaurar lógica antiga)
- [ ] Criar novo HOC de proteção por permissão (ou restaurar `withPermission`)
- [ ] Atualizar `AuthProvider` para carregar permissões do backend
- [ ] Criar nova rota proxy para `/api/permissions/my` (se necessário)

### UI
- [ ] Atualizar Sidebar para filtrar itens por permissão
- [ ] Atualizar botões/menus para desabilitar baseado em permissões
- [ ] Criar UI para gerenciamento de permissões (se necessário)
- [ ] Criar UI para perfis/grupos (se necessário)

### Types
- [ ] Definir novos tipos de permissões (ou reutilizar antigos)
- [ ] Atualizar `permissionCatalog` se necessário
- [ ] Atualizar `permissions.ts` se necessário

---

## Passo 5: Migração de dados (se necessário)

### Se reutilizar tabelas antigas
- [ ] Migrar dados de permissões antigas para novo formato (se necessário)
- [ ] Migrar perfis/grupos para nova estrutura (se necessário)
- [ ] Migrar overrides de usuários para nova estrutura (se necessário)

### Se criar novas tabelas
- [ ] Exportar dados de tabelas antigas
- [ ] Transformar dados para novo formato
- [ ] Importar dados para novas tabelas
- [ ] Validar integridade dos dados migrados

---

## Passo 6: Testes

### Backend
- [ ] Testar validação de permissões em endpoints
- [ ] Testar diferentes perfis de usuário
- [ ] Testar overrides por usuário
- [ ] Testar audit logging de permissões
- [ ] Testar performance de verificação de permissões

### Frontend
- [ ] Testar carregamento de permissões no login
- [ ] Testar filtragem de sidebar por permissão
- [ ] Testar desabilitamento de botões por permissão
- [ ] Testar redirecionamento por falta de permissão
- [ ] Testar performance de verificação de permissões

### E2E
- [ ] Testar fluxo completo de login com permissões
- [ ] Testar acesso a diferentes módulos com diferentes perfis
- [ ] Testar gerenciamento de permissões (se aplicável)

---

## Passo 7: Documentação

- [ ] Atualizar `docs/archive/RBAC_LEGACY_NOTES.md` com status final
- [ ] Criar documentação da nova arquitetura RBAC
- [ ] Documentar novos endpoints de permissões
- [ ] Documentar novos hooks/components frontend
- [ ] Criar guia de uso para desenvolvedores
- [ ] Criar guia de uso para administradores (se aplicável)

---

## Passo 8: Limpeza

### Remover código LEGACY_RBAC
- [ ] Remover comentários `// LEGACY_RBAC` do código ativo
- [ ] Remover arquivos antigos não mais utilizados (se aplicável)
- [ ] Remover imports não utilizados
- [ ] Limpar banco de dados (se decidido dropar tabelas antigas)

### Arquivar documentação antiga
- [ ] Mover documentação antiga para `docs/archive/` (se ainda não estiver)
- [ ] Manter `RBAC_LEGACY_NOTES.md` para referência histórica

---

## Passo 9: Deploy

- [ ] Deploy backend com nova implementação RBAC
- [ ] Deploy frontend com nova implementação RBAC
- [ ] Executar migrations de banco de dados
- [ ] Monitorar logs de erros
- [ ] Validar funcionamento em produção

---

## Passo 10: Pós-deploy

- [ ] Treinar usuários/administradores (se necessário)
- [ ] Coletar feedback
- [ ] Ajustar configurações se necessário
- [ ] Planejar melhorias futuras

---

## Checklist de Validação Final

- [ ] Build backend funciona sem erros
- [ ] Build frontend funciona sem erros
- [ ] Login funciona corretamente
- [ ] Permissões são carregadas corretamente
- [ ] Sidebar mostra apenas módulos permitidos
- [ ] Botões são desabilitados sem permissão
- [ ] Endpoints retornam 403 sem permissão
- [ ] Audit logging funciona
- [ ] Performance é aceitável
- [ ] Documentação está completa

---

## Notas Importantes

1. **Começar do zero:** Não tente reaproveitar código antigo sem revisão completa. A arquitetura antiga pode não ser ideal para os novos requisitos.

2. **Testes extensivos:** RBAC afeta todo o sistema. Testes extensivos são essenciais para evitar regressões.

3. **Performance:** Verificação de permissões pode impactar performance. Considere caching e otimizações.

4. **Segurança:** Permissões incorretas podem expor dados sensíveis. Revisão de segurança é essencial.

5. **Auditoria:** Mantenha audit logging de todas as alterações de permissões para compliance.

6. **Rollback:** Tenha plano de rollback caso algo dê errado em produção.
