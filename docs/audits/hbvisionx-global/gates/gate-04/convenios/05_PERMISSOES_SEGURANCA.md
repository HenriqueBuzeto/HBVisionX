# Permissões e Segurança Multi-Tenant — Convênios Comerciais (Gate Global 04-D)

## 1. Modelo de Autorização Canônica

### 1.1 Chaves Canônicas Utilizadas
O acesso aos convênios comerciais e de cadastros é regulado pelas seguintes chaves do catálogo `Permissions.cs`:

1. `customers.agreements.view` (`Permissions.Customers.AgreementsView`):
   - Concede visualização das regras de convênio, beneficiários e indicadores do cockpit comercial.
2. `customers.view` (`Permissions.Customers.View`):
   - Chave canônica de leitura do módulo de clientes.
3. `sales.view` (`Permissions.Sales.View`):
   - Autorização para leitura de histórico de vendas e descontos corporativos.
4. `customers.create` e `customers.edit`:
   - Concedem permissão para criação e edição de convênios e vínculos de beneficiários.
5. `customers.delete`:
   - Concede permissão para soft-delete e inativação de convênios.

### 1.2 Atributo `RequirePermission` no Backend
Os controladores `CustomerAgreementsController` e `CustomerAgreementLinksController` foram decorados exclusivamente com a assinatura canônica de `RequirePermission(permissionCode)`, vinculando à política `perm:{permissionCode}` sem aceitar cargos hardcoded (`Admin`, `Owner`, etc.).

---

## 2. Isolamento Multi-Tenant e Fail-Closed

1. **Resolução de Tenant (`TenantUserResolver`):**
   - Todos os endpoints backend extraem o `tenantId` estritamente a partir das claims do JWT do usuário ou cabeçalhos validados.
   - Qualquer requisição sem tenant context ou com token forjado é rejeitada com HTTP 401 Unauthorized ou HTTP 403 Forbidden.
2. **Consultas com Filtro de Tenant Obrigatório:**
   - Todas as queries EF Core filtram impreterivelmente `x.TenantId == tenantId && x.DeletedAt == null`.
   - Vínculos de clientes e convênios cruzados entre tenants são impossibilitados por chave composta e restrições no banco de dados PostgreSQL.

