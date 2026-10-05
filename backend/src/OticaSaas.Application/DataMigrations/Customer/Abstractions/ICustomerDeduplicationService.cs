using System;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Customer.Abstractions;

public enum DeduplicationDecision
{
    Insert,
    Update,
    Skip,
    ManualReview,
    Conflict
}

public record DeduplicationResult(
    DeduplicationDecision Decision,
    string Message,
    Guid? ExistingCustomerId = null);

public interface ICustomerDeduplicationService
{
    Task<DeduplicationResult> EvaluateAsync(
        OticaSaas.Domain.Entities.Customer customer, 
        string sourcePrimaryKey,
        Guid tenantId, 
        AppDbContext dbContext,
        CancellationToken cancellationToken);
}
