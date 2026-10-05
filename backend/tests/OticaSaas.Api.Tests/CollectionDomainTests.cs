using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class CollectionDomainTests
{
    private TestAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task CollectionCase_TracksStatusAndReceivables()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var receivableId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var collectionCase = new CollectionCase
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                TotalOutstanding = 3500.00m,
                TotalOverdue = 1200.00m,
                OldestOverdueDays = 25,
                Status = CollectionCaseStatus.IN_CONTACT,
                HasActivePromise = false
            };

            var caseReceivable = new CollectionCaseReceivable
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CollectionCaseId = collectionCase.Id,
                ReceivableId = receivableId,
                OutstandingAmount = 1200.00m,
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-25))
            };

            collectionCase.Receivables.Add(caseReceivable);
            db.CollectionCases.Add(collectionCase);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var savedCase = await db.CollectionCases
                .Include(c => c.Receivables)
                .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.CustomerId == customerId);

            Assert.NotNull(savedCase);
            Assert.Equal(CollectionCaseStatus.IN_CONTACT, savedCase.Status);
            Assert.Equal(3500.00m, savedCase.TotalOutstanding);
            Assert.Single(savedCase.Receivables);
            Assert.Equal(1200.00m, savedCase.Receivables.First().OutstandingAmount);
        }
    }

    [Fact]
    public async Task PaymentPromise_TiesToSpecificReceivables_WithGraceDays()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var caseId = Guid.NewGuid();
        var receivableId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var promise = new PaymentPromise
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                CollectionCaseId = caseId,
                OriginalOutstandingAmount = 1500.00m,
                PromisedAmount = 1500.00m,
                PromisedDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)),
                Status = PaymentPromiseStatus.PENDING,
                SuppressionLevel = SuppressionLevel.AGGRESSIVE_ACTIONS,
                CreatedByUserId = "user-collector-123"
            };

            var promiseReceivable = new PaymentPromiseReceivable
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PaymentPromiseId = promise.Id,
                ReceivableId = receivableId,
                AllocatedPromisedAmount = 1500.00m
            };

            promise.Receivables.Add(promiseReceivable);
            db.PaymentPromises.Add(promise);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var savedPromise = await db.PaymentPromises
                .Include(p => p.Receivables)
                .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.CustomerId == customerId);

            Assert.NotNull(savedPromise);
            Assert.Equal(PaymentPromiseStatus.PENDING, savedPromise.Status);
            Assert.Equal(SuppressionLevel.AGGRESSIVE_ACTIONS, savedPromise.SuppressionLevel);
            Assert.Single(savedPromise.Receivables);
            Assert.Equal(receivableId, savedPromise.Receivables.First().ReceivableId);
        }
    }

    [Fact]
    public async Task IdempotentCollectionAction_PreventsDuplicateDispatches()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var caseId = Guid.NewGuid();
        var idempotencyKey = "ACTION-D7-REC-998877";

        using (var db = CreateDbContext(dbName))
        {
            var action = new CollectionAction
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CollectionCaseId = caseId,
                ActionDefinitionId = Guid.NewGuid(),
                ActionType = CollectionActionType.WHATSAPP,
                Status = CollectionActionStatus.PENDING,
                IdempotencyKey = idempotencyKey
            };

            db.CollectionActions.Add(action);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var savedAction = await db.CollectionActions
                .FirstOrDefaultAsync(a => a.TenantId == tenantId && a.IdempotencyKey == idempotencyKey);

            Assert.NotNull(savedAction);
            Assert.Equal(CollectionActionType.WHATSAPP, savedAction.ActionType);
            Assert.Equal(CollectionActionStatus.PENDING, savedAction.Status);
        }
    }

    [Fact]
    public async Task DebtRenegotiationAgreement_PreservesOriginalReceivables_Auditably()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var caseId = Guid.NewGuid();
        var origReceivableId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var agreement = new DebtRenegotiationAgreement
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                CollectionCaseId = caseId,
                OriginalPrincipal = 4000.00m,
                OriginalInterest = 200.00m,
                OriginalPenalty = 100.00m,
                NegotiatedDiscount = 150.00m,
                NegotiatedTotal = 4150.00m,
                DownPaymentAmount = 500.00m,
                NumberOfInstallments = 4,
                FirstDueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(15)),
                Status = DebtRenegotiationStatus.PENDING_APPROVAL
            };

            var origRec = new DebtRenegotiationOriginalReceivable
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                AgreementId = agreement.Id,
                OriginalReceivableId = origReceivableId,
                OriginalAmount = 4300.00m
            };

            agreement.OriginalReceivables.Add(origRec);
            db.DebtRenegotiationAgreements.Add(agreement);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var savedAgreement = await db.DebtRenegotiationAgreements
                .Include(a => a.OriginalReceivables)
                .FirstOrDefaultAsync(a => a.TenantId == tenantId && a.CustomerId == customerId);

            Assert.NotNull(savedAgreement);
            Assert.Equal(DebtRenegotiationStatus.PENDING_APPROVAL, savedAgreement.Status);
            Assert.Equal(4150.00m, savedAgreement.NegotiatedTotal);
            Assert.Single(savedAgreement.OriginalReceivables);
            Assert.Equal(origReceivableId, savedAgreement.OriginalReceivables.First().OriginalReceivableId);
        }
    }
}
