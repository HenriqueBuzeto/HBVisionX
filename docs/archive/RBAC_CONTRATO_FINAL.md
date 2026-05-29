# RBAC_CONTRATO_FINAL.md

## Entidades Reais do Sistema

| Conceito | Entidade Real | Tabela Real |
|----------|---------------|-------------|
| Tipo de Usuário | `Profile` | `profiles` |
| Vínculo Usuário > Tipo | `UserProfile` | `user_profiles` |
| Permissões do Tipo | `ProfilePermission` | `profile_permissions` |
| Permissões Individuais | `UserPermissionOverride` | `user_permission_overrides` |
| Catálogo de Permissões | `Permission` | `permissions` |
| Usuário | `User` | `users` |
| Tenant | `Tenant` | `tenants` |

## Relacionamentos

```
Tenant (1) --> (N) Profile
Tenant (1) --> (N) User
Tenant (1) --> (N) ProfilePermission
Tenant (1) --> (N) UserPermissionOverride
Tenant (1) --> (N) UserProfile

User (1) --> (N) UserProfile
Profile (1) --> (N) UserProfile
Profile (1) --> (N) ProfilePermission
Permission (1) --> (N) ProfilePermission
Permission (1) --> (N) UserPermissionOverride
User (1) --> (N) UserPermissionOverride
```

## Regra de Cálculo

```
effectivePermissions =
  profilePermissions(rolePermissions)
  + userGrantedOverrides
  - userDeniedOverrides
```

## Admin

Identificado por: `Profile.Name == "Admin" || Profile.Name == "Admin Master"`
Regra: Admin recebe TODAS as permissões ativas do catálogo, independente de seed.

## Exemplo

```
Tenant: "Ótica HB"
Profile: "Vendedor"
ProfilePermissions: [dashboard.view, customers.view, sales.view, sales.create]
User: "João"
UserOverrides: [finance.cash.view (grant), customers.edit (deny)]
Effective: [dashboard.view, customers.view, sales.view, sales.create, finance.cash.view]
```
