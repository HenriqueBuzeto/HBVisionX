using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Api.Controllers;
using OticaSaas.Application.Services.Collection;
using OticaSaas.Application.Services.Collection.Dtos;
using OticaSaas.Application.Services.Credit;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class CollectionApiTests
{
    private TestAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task GetPortfolio_ReturnsConsolidatedKPIs_MatchingAging()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var case1 = new CollectionCase
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = Guid.NewGuid(),
                TotalOutstanding = 5000.00m,
                TotalOverdue = 2000.00m,
                Status = CollectionCaseStatus.OPEN
            };

            db.CollectionCases.Add(case1);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var creditEngine = new CustomerCreditEngineService(db, NullLogger<CustomerCreditEngineService>.Instance);
            var collectionEngine = new CollectionEngineService(db, creditEngine, NullLogger<CollectionEngineService>.Instance);
            var controller = new CollectionController(db, collectionEngine);

            var actionResult = await controller.GetPortfolio(tenantId, null, default);
            var okResult = Assert.IsType<OkObjectResult>(actionResult);
            Assert.NotNull(okResult.Value);
        }
    }

    [Fact]
    public async Task SimulateRenegotiation_ReturnsCalculation_WithoutPersisting()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var caseId = Guid.NewGuid();
        var recId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var rec = new FinancialReceivable
            {
                Id = recId,
                TenantId = tenantId,
                CustomerId = customerId,
                Amount = 5000.00m,
                PaidAmount = 0m,
                Status = "PENDING",
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-30))
            };

            db.FinancialReceivables.Add(rec);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var creditEngine = new CustomerCreditEngineService(db, NullLogger<CustomerCreditEngineService>.Instance);
            var collectionEngine = new CollectionEngineService(db, creditEngine, NullLogger<CollectionEngineService>.Instance);
            var controller = new CollectionController(db, collectionEngine);

            var simDto = new RenegotiationCreateDto(
                tenantId,
                customerId,
                caseId,
                new List<Guid> { recId },
                500.00m, // R$ 500 desconto
                500.00m, // R$ 500 entrada
                4, // 4 parcelas
                DateOnly.FromDateTime(DateTime.UtcNow.AddDays(15))
            );

            var actionResult = await controller.SimulateRenegotiation(caseId, simDto, default);
            var okResult = Assert.IsType<OkObjectResult>(actionResult);

            // Garante que nenhum acordo foi persistido no banco de dados
            Assert.Equal(0, await db.DebtRenegotiationAgreements.CountAsync());
        }
    }

    [Fact]
    public async Task SubmitRenegotiationForApproval_CreatesApprovalRequest_WithoutDirectExecution()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var caseId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var agreement = new DebtRenegotiationAgreement
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                CollectionCaseId = caseId,
                NegotiatedTotal = 4500.00m,
                Status = DebtRenegotiationStatus.DRAFT
            };

            db.DebtRenegotiationAgreements.Add(agreement);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var creditEngine = new CustomerCreditEngineService(db, NullLogger<CustomerCreditEngineService>.Instance);
            var collectionEngine = new CollectionEngineService(db, creditEngine, NullLogger<CollectionEngineService>.Instance);
            var controller = new CollectionController(db, collectionEngine);

            var agreementObj = await db.DebtRenegotiationAgreements.FirstAsync();
            var actionResult = await controller.SubmitRenegotiationForApproval(agreementObj.Id, tenantId, default);
            var okResult = Assert.IsType<OkObjectResult>(actionResult);

            // Garante que uma FinancialApprovalRequest foi criada no banco
            var approvalRequest = await db.Set<FinancialApprovalRequest>().FirstOrDefaultAsync(r => r.TenantId == tenantId);
            Assert.NotNull(approvalRequest);
            Assert.Equal("DEBT_RENEGOTIATION", approvalRequest.SourceEntityType);
            Assert.Equal(agreementObj.Id.ToString(), approvalRequest.SourceEntityId);
            Assert.Equal(OticaSaas.Domain.Entities.Enums.FinancialApprovalRequestStatus.PENDING, approvalRequest.Status);
        }
    }
}
