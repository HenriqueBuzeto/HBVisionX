# ADR-004: Soft Delete Pattern

## Status
Accepted

## Contexto
Em sistemas SaaS multi-tenant, dados não devem ser removidos permanentemente por padrão. Precisamos de um padrão para exclusão lógica (soft delete) que preserve dados para auditoria, recuperação e compliance.

## Decisão
Adotar soft delete padrão usando campo `DeletedAt` com timestamp. Exclusões físicas apenas em casos específicos (ex: cleanup jobs).

## Motivo
- Preservar histórico de dados para auditoria
- Permitir recuperação de dados acidentais
- Cumprir requisitos de compliance (LGPD, SOX, etc.)
- Manter integridade referencial entre tabelas
- Facilitar análise de dados históricos

## Consequências

### Positivas
- Dados recuperáveis após exclusão acidental
- Histórico completo para auditoria
- Compliance com requisitos legais
- Integridade referencial mantida
- Análise de dados históricos possível

### Negativas
- Crescimento contínuo do banco de dados
- Queries precisam filtrar por `DeletedAt IS NULL`
- Necessário cleanup job periódico
- Complexidade adicional em queries

### Implementação

#### Interface
```csharp
public interface ISoftDeletable
{
    DateTimeOffset? DeletedAt { get; set; }
}
```

#### Entidade
```csharp
public class CustomerTag : ISoftDeletable
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTimeOffset? DeletedAt { get; set; }
}
```

#### Repository
```csharp
public class CustomerTagRepository
{
    public async Task<List<CustomerTag>> ListAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.CustomerTags
            .AsNoTracking()
            .Where(x => x.TenantId == currentTenant.TenantId && x.DeletedAt == null)
            .ToListAsync(cancellationToken);
    }
    
    public void Delete(CustomerTag entity)
    {
        entity.DeletedAt = DateTimeOffset.UtcNow;
        dbContext.CustomerTags.Update(entity);
    }
}
```

#### EF Core Configuration
```csharp
builder.HasQueryFilter(x => x.DeletedAt == null);
```

### Exclusão Física
Apenas em casos específicos:
- Cleanup jobs configurados
- Dados sensíveis que não podem ser mantidos
- Requisito explícito de compliance

## Testes Obrigatórios
- [ ] Exclusão marca DeletedAt (não remove registro)
- [ ] Registro não aparece em listagem após exclusão
- [ ] GetById retorna 404 para registro excluído
- [ ] Query filter aplica automaticamente DeletedAt IS NULL
- [ ] Cleanup job funciona corretamente (se implementado)

## Data
29/05/2026

## Referências
- CUSTOMERTAGS_PILOT_STATUS.md - Validação de Soft Delete
