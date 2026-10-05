using System;
using System.Linq.Expressions;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Api.Security.Scopes;

public sealed class CustomerScopeResolver : IDataScopeResolver<Customer>
{
    public Task<Expression<Func<Customer, bool>>> BuildScopeFilterAsync(
        Guid tenantId,
        Guid userId,
        Guid? currentBranchId,
        DataScopeType requestedScope,
        CancellationToken cancellationToken = default)
    {
        // No ERP Ótica SaaS, a base de clientes é compartilhada a nível de Tenant (Cross-Branch no mesmo tenant)
        // A proteção de dados sensíveis e histórico financeiro é feita por permissões granulares
        // (customers.sensitive_data.view, customers.financial.view) e não por exclusão de cadastro
        return Task.FromResult<Expression<Func<Customer, bool>>>(c => c.TenantId == tenantId && c.DeletedAt == null);
    }
}
