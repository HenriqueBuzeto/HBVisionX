using System;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Customer.Abstractions;

public record ReplacementImpactReport(
    int AffectedCustomers,
    int AssociatedSales,
    int AssociatedReceivables,
    int AssociatedPrescriptions,
    int AssociatedAppointments,
    int ManualOrErpRecordsCount,
    bool Blocked);

public interface ICustomerReplacementPolicy
{
    Task<ReplacementImpactReport> AssessImpactAsync(
        Guid tenantId, 
        Guid branchId, 
        AppDbContext dbContext,
        CancellationToken cancellationToken);

    Task ExecuteReplacementAsync(
        Guid tenantId, 
        Guid branchId, 
        AppDbContext dbContext,
        CancellationToken cancellationToken);
}
