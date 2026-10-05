using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Application.Services.Collection;
using OticaSaas.Application.Services.Collection.Dtos;
using OticaSaas.Application.Services.Credit;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class CollectionEngineTests
{
    private TestAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task EvaluateCollectionCases_DispatchesRules_WithStrictIdempotency()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var refDate = new DateOnly(2026, 9, 10);

        using (var db = CreateDbContext(dbName))
        {
            var receivable = new FinancialReceivable
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                Amount = 1000.00m,
                PaidAmount = 0m,
                Status = "PENDING",
                DueDate = new DateOnly(2026, 9, 9) // D+1 atraso
            };

            db.FinancialReceivables.Add(receivable);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var creditEngine = new CustomerCreditEngineService(db, NullLogger<CustomerCreditEngineService>.Instance);
            var collectionEngine = new CollectionEngineService(db, creditEngine, NullLogger<CollectionEngineService>.Instance);

            var req = new CollectionCaseEvaluationRequestDto(tenantId, null, refDate);

            // Primeira execução da varredura diária
            var res1 = await collectionEngine.EvaluateCollectionCasesAsync(req);
            Assert.Single(res1);
            Assert.Single(res1[0].DispatchedActions);
            Assert.Equal(CollectionActionType.WHATSAPP, res1[0].DispatchedActions[0].ActionType);

            // Segunda execução no mesmo dia -> Idempotente (mesma chave não gera segunda ação)
            var res2 = await collectionEngine.EvaluateCollectionCasesAsync(req);
            Assert.Single(res2);
            Assert.Single(res2[0].DispatchedActions);
            Assert.Equal(res1[0].DispatchedActions[0].ActionId, res2[0].DispatchedActions[0].ActionId);
        }
    }

    [Fact]
    public async Task ActivePromise_AppliesSelectiveSuppression_WithoutDeletingActions()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var refDate = new DateOnly(2026, 9, 25);

        using (var db = CreateDbContext(dbName))
        {
            var rec = new FinancialReceivable
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                Amount = 2500.00m,
                PaidAmount = 0m,
                Status = "PENDING",
                DueDate = new DateOnly(2026, 9, 10) // D+15 atraso (CREDIT_BLOCK)
            };

            var collectionCase = new CollectionCase
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                TotalOutstanding = 2500.00m,
                TotalOverdue = 2500.00m,
                OldestOverdueDays = 15,
                Status = CollectionCaseStatus.PROMISE_ACTIVE,
                HasActivePromise = true
            };

            var promise = new PaymentPromise
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                CollectionCaseId = collectionCase.Id,
                OriginalOutstandingAmount = 2500.00m,
                PromisedAmount = 2500.00m,
                PromisedDate = new DateOnly(2026, 9, 28),
                Status = PaymentPromiseStatus.PENDING,
                SuppressionLevel = SuppressionLevel.AGGRESSIVE_ACTIONS
            };

            db.FinancialReceivables.Add(rec);
            db.CollectionCases.Add(collectionCase);
            db.PaymentPromises.Add(promise);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var creditEngine = new CustomerCreditEngineService(db, NullLogger<CustomerCreditEngineService>.Instance);
            var collectionEngine = new CollectionEngineService(db, creditEngine, NullLogger<CollectionEngineService>.Instance);

            var req = new CollectionCaseEvaluationRequestDto(tenantId, null, refDate);
            var res = await collectionEngine.EvaluateCollectionCasesAsync(req);

            var dispatched = res[0].DispatchedActions.First();
            Assert.Equal(CollectionActionType.CREDIT_BLOCK, dispatched.ActionType);
            // Suprimido seletivamente pela promessa ativa
            Assert.Equal(CollectionActionStatus.SUPPRESSED_BY_PROMISE, dispatched.Status);
        }
    }

    [Fact]
    public async Task BrokenPromise_RequestsCreditRiskReevaluation_WithoutForcingCriticalDirectly()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var caseId = Guid.NewGuid();
        var recId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var profile = new CustomerCreditProfile
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                ApprovedCreditLimit = 5000.00m,
                Score = 650
            };

            var rec = new FinancialReceivable
            {
                Id = recId,
                TenantId = tenantId,
                CustomerId = customerId,
                Amount = 1500.00m,
                PaidAmount = 0m,
                Status = "PENDING",
                DueDate = new DateOnly(2026, 9, 1)
            };

            var promise = new PaymentPromise
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                CollectionCaseId = caseId,
                OriginalOutstandingAmount = 1500.00m,
                PromisedAmount = 1500.00m,
                PromisedDate = new DateOnly(2026, 9, 5),
                Status = PaymentPromiseStatus.PENDING
            };
            promise.Receivables.Add(new PaymentPromiseReceivable { Id = Guid.NewGuid(), TenantId = tenantId, PaymentPromiseId = promise.Id, ReceivableId = recId, AllocatedPromisedAmount = 1500m });

            db.CustomerCreditProfiles.Add(profile);
            db.FinancialReceivables.Add(rec);
            db.PaymentPromises.Add(promise);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var creditEngine = new CustomerCreditEngineService(db, NullLogger<CustomerCreditEngineService>.Instance);
            var collectionEngine = new CollectionEngineService(db, creditEngine, NullLogger<CollectionEngineService>.Instance);

            // Data atual 10/09/2026 (ultrapassa a data prometida 05/09 + 1 dia de tolerância)
            var res = await collectionEngine.MonitorPaymentPromisesAsync(tenantId, new DateOnly(2026, 9, 10), 1);

            Assert.Single(res);
            Assert.Equal(PaymentPromiseStatus.BROKEN, res[0].Status);
            Assert.True(res[0].RequiredCreditReevaluation);

            // Garante que o recálculo foi solicitado ao Módulo 8 e o log foi gerado
            var logs = await db.CustomerCreditScoreLogs.Where(l => l.TenantId == tenantId).ToListAsync();
            Assert.Single(logs);
        }
    }

    [Fact]
    public async Task ApprovedRenegotiationExecution_ClosedNumericScenario_IsAtomicAndAvoidsDoubleDebt()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var caseId = Guid.NewGuid();
        var origRecId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var branchId = Guid.NewGuid();
            var colCase = new CollectionCase
            {
                Id = caseId,
                TenantId = tenantId,
                CustomerId = customerId,
                BranchId = branchId,
                TotalOutstanding = 4400.00m,
                TotalOverdue = 4400.00m,
                Status = CollectionCaseStatus.OPEN
            };

            // Títulos originais em aberto R$ 4.000 + Encargos R$ 400 = Saldo Oficial R$ 4.400
            var origRec = new FinancialReceivable
            {
                Id = origRecId,
                TenantId = tenantId,
                BranchId = branchId,
                CustomerId = customerId,
                Description = "Título Original",
                Amount = 4400.00m,
                PaidAmount = 0m,
                Status = "PENDING",
                DueDate = new DateOnly(2026, 8, 1),
                IssueDate = new DateOnly(2026, 7, 1),
                Source = "manual",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow,
                Version = 1
            };

            // Desconto Aprovado: R$ 200 | Valor Negociado: R$ 4.200 | Entrada: R$ 600 | 6 Parcelas de R$ 600 (Total R$ 3.600)
            var agreement = new DebtRenegotiationAgreement
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                CollectionCaseId = caseId,
                OriginalPrincipal = 4000.00m,
                OriginalInterest = 400.00m,
                NegotiatedDiscount = 200.00m,
                NegotiatedTotal = 4200.00m,
                DownPaymentAmount = 600.00m,
                NumberOfInstallments = 6,
                FirstDueDate = new DateOnly(2026, 10, 1),
                Status = DebtRenegotiationStatus.APPROVED,
                Version = 1
            };
            agreement.OriginalReceivables.Add(new DebtRenegotiationOriginalReceivable { Id = Guid.NewGuid(), TenantId = tenantId, AgreementId = agreement.Id, OriginalReceivableId = origRecId, OriginalAmount = 4400m });

            db.CollectionCases.Add(colCase);
            db.FinancialReceivables.Add(origRec);
            db.DebtRenegotiationAgreements.Add(agreement);
            await db.SaveChangesAsync();
        }

        Guid targetAgreementId;
        using (var db = CreateDbContext(dbName))
        {
            targetAgreementId = (await db.DebtRenegotiationAgreements.FirstAsync()).Id;
        }

        using (var db = CreateDbContext(dbName))
        {
            var creditEngine = new CustomerCreditEngineService(db, NullLogger<CustomerCreditEngineService>.Instance);
            var collectionEngine = new CollectionEngineService(db, creditEngine, NullLogger<CollectionEngineService>.Instance);

            var execRes = await collectionEngine.ExecuteApprovedRenegotiationAsync(tenantId, targetAgreementId);

            Assert.Equal(DebtRenegotiationStatus.ACTIVE, execRes.Status);
            Assert.Equal(6, execRes.GeneratedInstallmentsCount);

            // Valida que o recebível original continuou no banco com status RENEGOTIATED
            var origRec = await db.FinancialReceivables.FirstAsync(r => r.Id == origRecId);
            Assert.Equal("RENEGOTIATED", origRec.Status);

            // Valida que as 6 parcelas novas foram geradas exatamente a R$ 600,00 cada
            var newReceivables = await db.FinancialReceivables.Where(r => r.TenantId == tenantId && r.Status == "PENDING").ToListAsync();
            Assert.Equal(6, newReceivables.Count);
            Assert.All(newReceivables, r => Assert.Equal(600.00m, r.Amount));

            // Valida que o saldo total ativo de PENDING é R$ 3.600,00 (Sem dupla contabilização com os R$ 4.400 originais RENEGOTIATED)
            decimal activePendingExposure = newReceivables.Sum(r => r.Amount);
            Assert.Equal(3600.00m, activePendingExposure);
        }
    }
}
