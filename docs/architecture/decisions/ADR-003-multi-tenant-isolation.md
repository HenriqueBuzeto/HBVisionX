# ADR-003: Multi-Tenant Isolation

## Status
Accepted

## Contexto
O sistema OticaSaas é um SaaS multi-tenant onde múltiplas empresas (tenants) compartilham a mesma infraestrutura de banco de dados. É fundamental garantir que dados de um tenant nunca vazem para outro tenant, seja por acidente ou por vulnerabilidade de segurança.

## Decisão
Todo Repository deve filtrar por TenantId em todas as queries. Handlers e Controllers não devem ter acesso a dados de outros tenants.

## Motivo
- Evitar vazamento de dados entre empresas (crítico para SaaS)
- Garantir isolamento completo de dados entre tenants
- Prevenir vulnerabilidades de segurança onde um tenant possa acessar dados de outro
- Cumprir requisitos de compliance e privacidade de dados

## Consequências

### Positivas
- Isolamento garantido a nível de banco de dados
- Proteção contra vazamento de dados entre tenants
- Compliance com requisitos de segurança SaaS
- Arquitetura mais segura e confiável

### Negativas
- Requer filtragem obrigatória em todas as queries
- Possível impacto de performance em queries com muitos tenants
- Complexidade adicional em testes multi-tenant

### Requisitos de Implementação
- Todo Repository deve receber ICurrentTenant e filtrar por TenantId
- GetById, Update e Delete devem retornar 404 para recursos de outro tenant
- NUNCA retornar 403 (implica que o recurso existe mas não tem permissão)
- Handlers devem validar ICurrentTenant.IsAuthenticated antes de operações
- Controllers devem usar header X-Tenant-Id para contexto multi-tenant

## Exemplo de Implementação

### Repository
```csharp
public class CustomerTagRepository(AppDbContext dbContext, ICurrentTenant currentTenant)
{
    public async Task<CustomerTag?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.CustomerTags
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == currentTenant.TenantId && x.DeletedAt == null, cancellationToken);
    }
}
```

### Handler
```csharp
public class CreateCustomerTagCommandHandler(ICurrentTenant currentTenant, ...)
{
    public async Task<Result<Guid>> Handle(CreateCustomerTagCommand command, CancellationToken cancellationToken)
    {
        if (!currentTenant.IsAuthenticated)
            return Result.Failure<Guid>("Usuário não autenticado");
        
        // ... lógica de negócio
    }
}
```

## Testes Obrigatórios
- [ ] GET recurso de outro tenant retorna 404
- [ ] PUT recurso de outro tenant retorna 404
- [ ] DELETE recurso de outro tenant retorna 404
- [ ] Listagem não retorna recursos de outros tenants
- [ ] Queries sempre filtram por TenantId

## Data
29/05/2026

## Referências
- CUSTOMERTAGS_PILOT_STATUS.md - Validação de Tenant Isolation
- APPLICATION_LAYER_STANDARD.md - Padrões de Application Layer
