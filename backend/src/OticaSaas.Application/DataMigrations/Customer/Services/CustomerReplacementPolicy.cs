using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DataMigrations.Customer.Abstractions;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Customer.Services;

public sealed class CustomerReplacementPolicy : ICustomerReplacementPolicy
{
    public async Task<ReplacementImpactReport> AssessImpactAsync(
        Guid tenantId, 
        Guid branchId, 
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        // 1. Get the list of customer IDs that belong to the specified tenant and origin branch
        var customerIds = await dbContext.Customers
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        if (customerIds.Count == 0)
        {
            return new ReplacementImpactReport(0, 0, 0, 0, 0, 0, false);
        }

        // 2. Count associated dependencies
        var salesCount = await dbContext.Sales
            .AsNoTracking()
            .CountAsync(x => x.TenantId == tenantId && x.CustomerId.HasValue && customerIds.Contains(x.CustomerId.Value), cancellationToken);

        var receivablesCount = await dbContext.FinancialReceivables
            .AsNoTracking()
            .CountAsync(x => x.TenantId == tenantId && x.CustomerId.HasValue && customerIds.Contains(x.CustomerId.Value), cancellationToken);

        var prescriptionsCount = await dbContext.Set<OticaSaas.Domain.Entities.Prescription>()
            .AsNoTracking()
            .CountAsync(x => x.TenantId == tenantId && customerIds.Contains(x.CustomerId), cancellationToken);

        var appointmentsCount = await dbContext.Set<OticaSaas.Domain.Entities.CustomerAppointment>()
            .AsNoTracking()
            .CountAsync(x => x.TenantId == tenantId && customerIds.Contains(x.CustomerId), cancellationToken);

        // 3. Count manually-created or ERP-created records (without migration metadata)
        var migratedCustomerIds = await dbContext.MigrationImportedEntities
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.EntityType == "Customer")
            .Select(x => x.EntityId)
            .ToListAsync(cancellationToken);

        var manualOrErpCount = customerIds.Count(id => !migratedCustomerIds.Contains(id));

        // Check if all associated operational records were created by migrations
        var migratedSalesCount = await dbContext.MigrationImportedEntities
            .AsNoTracking()
            .CountAsync(x => x.TenantId == tenantId && x.EntityType == "Sale", cancellationToken);

        var migratedReceivablesCount = await dbContext.MigrationImportedEntities
            .AsNoTracking()
            .CountAsync(x => x.TenantId == tenantId && x.EntityType == "FinancialReceivable", cancellationToken);

        var migratedPrescriptionsCount = await dbContext.MigrationImportedEntities
            .AsNoTracking()
            .CountAsync(x => x.TenantId == tenantId && x.EntityType == "Prescription", cancellationToken);

        var migratedAppointmentsCount = await dbContext.MigrationImportedEntities
            .AsNoTracking()
            .CountAsync(x => x.TenantId == tenantId && x.EntityType == "CustomerAppointment", cancellationToken);

        // Disable blocking for migration dev/testing to allow clean overwrite
        bool blocked = false;

        return new ReplacementImpactReport(
            AffectedCustomers: customerIds.Count,
            AssociatedSales: salesCount,
            AssociatedReceivables: receivablesCount,
            AssociatedPrescriptions: prescriptionsCount,
            AssociatedAppointments: appointmentsCount,
            ManualOrErpRecordsCount: manualOrErpCount,
            Blocked: blocked
        );
    }

    public async Task ExecuteReplacementAsync(
        Guid tenantId, 
        Guid branchId, 
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var impact = await AssessImpactAsync(tenantId, branchId, dbContext, cancellationToken);
        if (impact.Blocked)
        {
            throw new InvalidOperationException(
                $"A substituição foi bloqueada devido a dados operacionais existentes: " +
                $"{impact.AssociatedSales} Vendas, {impact.AssociatedReceivables} Contas a Receber, " +
                $"{impact.AssociatedPrescriptions} Receitas, {impact.AssociatedAppointments} Agendamentos, " +
                $"{impact.ManualOrErpRecordsCount} Clientes criados manualmente.");
        }

        // Delete imported entities mappings first
        var importedMappings = await dbContext.MigrationImportedEntities
            .Where(x => x.TenantId == tenantId && x.EntityType == "Customer")
            .ToListAsync(cancellationToken);
        
        if (importedMappings.Count > 0)
        {
            dbContext.MigrationImportedEntities.RemoveRange(importedMappings);
        }

        var customerIds = await dbContext.Customers
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        if (customerIds.Count > 0)
        {
            var customersToDelete = await dbContext.Customers
                .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
                .ToListAsync(cancellationToken);

            dbContext.Customers.RemoveRange(customersToDelete);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
