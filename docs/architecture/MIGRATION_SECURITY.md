# Segurança e Multi-Tenancy no Pipeline de Migração

Este documento define as regras rígidas de segurança, isolamento lógico de dados entre empresas (Multi-tenancy) e o processo de auditoria de migrações.

---

## 🔒 1. Isolamento Multi-Tenant

Toda operação de escrita ou leitura no pipeline de migração obedece a um isolamento duplo no backend:

### Validação Hierárquica Obrigatória
Para qualquer Job de Migração iniciado, o backend realiza a seguinte checagem antes de alocar recursos:

```csharp
// Validação obrigatória de segurança contra vazamento de Tenants/Branches
var currentTenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
if (job.TargetTenantId != currentTenantId)
{
    throw new SecurityException("Acesso negado: Tentativa de migração inter-tenant detectada.");
}

// Garante que a branch alvo pertence de fato ao Tenant ativo
var branchExists = await _dbContext.Branches
    .AnyAsync(b => b.Id == job.TargetBranchId && b.TenantId == currentTenantId);
if (!branchExists)
{
    throw new SecurityException("Acesso negado: A filial informada não pertence ao Tenant ativo.");
}
```

> [!CAUTION]
> IDs enviados manualmente no Payload que divirjam das credenciais contidas no token JWT (ou headers de auth) são imediatamente abortados pelo gateway de APIs.

---

## 🔑 2. Proteção contra SQL Injection e Sanitização

Como o motor lê tabelas dinâmicas de sistemas legados, o pipeline adota as seguintes medidas:
1. **Parametrização Total**: Nenhuma query de inserção de dados legados é montada por concatenação de string.
2. **Whitelist de Esquema**: Nomes de colunas e tabelas de destino mapeadas são validadas contra o dicionário oficial de entidades do DbContext (evitando comandos arbitrários no Postgres).
3. **Limite de Upload**: Arquivos CSV são limitados ao tamanho máximo de **50MB** por upload na controller para mitigar vetores de negação de serviço (DoS).

---

## 📝 3. Log de Auditoria Detalhado (Audit Trail)

Toda migração registra um log imutável contendo:
* **Quem executou**: UserID, IP de origem e User Agent.
* **Dados do Job**: ID do Job, ID do Tenant de destino e ID da Filial.
* **Mapeamento de Template**: ID e versão do template utilizado.
* **Métricas**: Qtd. de registros lidos, importados, descartados e tempo de execução.
