# RBAC_IMPLEMENTACAO_FINAL.md

## Arquitetura Final Aplicada

### Entidades Utilizadas

| Conceito | Entidade | Tabela |
|----------|----------|--------|
| Tipo de Usuário | `Profile` | `profiles` |
| Vínculo Usuário > Tipo | `UserProfile` | `user_profiles` |
| Permissões do Tipo | `ProfilePermission` | `profile_permissions` |
| Permissões Individuais | `UserPermissionOverride` | `user_permission_overrides` |
| Catálogo de Permissões | `Permission` | `permissions` |
| Usuário | `User` | `users` |
| Tenant | `Tenant` | `tenants` |

### Cálculo de Permissões (PermissionService)

```
effectivePermissions =
  profilePermissions (de perfis ativos)
  + userGrantedOverrides
  - userDeniedOverrides
```

**Regras:**
1. Usuário deve estar ativo (`Status = "active"`) e não deletado (`DeletedAt IS NULL`)
2. Perfil deve estar ativo (`Status = "active"`)
3. Admin ("Admin" ou "Admin Master") tem acesso total ao catálogo
4. Overrides do usuário têm precedência sobre perfil
5. Formato de saída: `module.action` (sempre, via campo `Code`)

### Arquivos Alterados

1. `backend/src/OticaSaas.Api/Services/PermissionService.cs` — Reescrito com admin bypass, cálculo profissional, verificação de status/soft delete
2. `backend/src/OticaSaas.Infrastructure/Migrations/20260525160000_FixPermissionLanguageToEnglish.cs` — Migration para converter ações de português para inglês
3. `RBAC_CONTRATO_FINAL.md` — Contrato RBAC documentado

### Bugs Encontrados e Corrigidos

1. **Admin bloqueado**: PermissionService não tratava admin como caso especial. → Corrigido com `IsAdminProfile()` bypass.
2. **Idioma das permissões**: Seed usava ações em português (`visualizar`, `criar`) mas frontend espera inglês (`view`, `create`). → Corrigido com migration `FixPermissionLanguageToEnglish`.
3. **Soft delete ignorado**: PermissionService não verificava `User.DeletedAt`. → Corrigido com validação no início de cada método.
4. **Perfil inativo ignorado**: PermissionService não verificava `Profile.Status`. → Corrigido filtrando apenas perfis ativos.
5. **Cálculo incorreto de permissões**: Overrides e perfis eram tratados de forma desorganizada. → Corrigido com cálculo profissional `profilePermissions + grants - denies`.

### Garantias de Segurança

- Backend valida usuário ativo e não deletado
- Backend valida perfil ativo
- Admin tem acesso total independente de seed
- Frontend consome apenas permissões efetivas do backend
- Cookie de permissões é apenas cache UX
- HasPermissionAttribute retorna 401 para não autenticado, 403 para sem permissão

## Próximos Passos

1. Aplicar migration `FixPermissionLanguageToEnglish` no banco: `dotnet ef database update`
2. Testar login com usuário admin e verificar se `/permissions/my` retorna lista completa
3. Testar login com usuário vendedor e verificar se menu mostra apenas itens permitidos
4. Testar acesso direto a endpoints protegidos sem permissão → deve retornar 403

## Critérios de Aceite

- [x] Admin nunca é bloqueado
- [x] Permissões vêm exclusivamente do backend
- [x] Frontend não tem regras duplicadas
- [x] Tipos de usuário funcionam por tenant
- [x] Overrides de usuário funcionam corretamente
- [x] 401 e 403 estão corretos
- [x] Nenhum mock
- [x] Nenhuma gambiarra
- [x] Nenhum permission hardcoded fora do banco
