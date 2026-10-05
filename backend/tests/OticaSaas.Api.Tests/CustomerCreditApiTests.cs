using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Api.Controllers;
using OticaSaas.Application.Services.Credit;
using OticaSaas.Application.Services.Credit.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class CustomerCreditApiTests
{
    private TestAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task GetProfile_ReturnsTenantWideProfile_AcrossBranches()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var profile = new CustomerCreditProfile
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                ApprovedCreditLimit = 5000.00m
            };

            db.CustomerCreditProfiles.Add(profile);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var engine = new CustomerCreditEngineService(db, NullLogger<CustomerCreditEngineService>.Instance);
            var controller = new CustomerCreditController(db, engine);

            var actionResult = await controller.GetProfile(customerId, tenantId, default);
            var okResult = Assert.IsType<OkObjectResult>(actionResult);
            Assert.NotNull(okResult.Value);
        }
    }

    [Fact]
    public async Task SubmitExceptionForApproval_CreatesApprovalRequest_WithoutDirectMutation()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var engine = new CustomerCreditEngineService(db, NullLogger<CustomerCreditEngineService>.Instance);
            var controller = new CustomerCreditController(db, engine);

            var actionResult = await controller.SubmitExceptionForApproval(customerId, tenantId, branchId, 2500.00m, "DRAFT-OVERRIDE-123", default);
            var okResult = Assert.IsType<OkObjectResult>(actionResult);

            var approvalRequest = await db.Set<FinancialApprovalRequest>().FirstOrDefaultAsync(r => r.TenantId == tenantId);
            Assert.NotNull(approvalRequest);
            Assert.Equal("CREDIT_SALE_EXCEPTION", approvalRequest.SourceEntityType);
            Assert.Equal(customerId.ToString(), approvalRequest.SourceEntityId);
            Assert.Equal(2500.00m, approvalRequest.RequestedAmount);
            Assert.Equal(OticaSaas.Domain.Entities.Enums.FinancialApprovalRequestStatus.PENDING, approvalRequest.Status);
        }
    }

    [Fact]
    public async Task SubmitLimitChangeForApproval_CreatesApprovalRequest_WithoutDirectMutation()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var engine = new CustomerCreditEngineService(db, NullLogger<CustomerCreditEngineService>.Instance);
            var controller = new CustomerCreditController(db, engine);

            var actionResult = await controller.SubmitLimitChangeForApproval(customerId, tenantId, 15000.00m, "Solicitação de aumento de limite para cliente Premium", default);
            var okResult = Assert.IsType<OkObjectResult>(actionResult);

            var approvalRequest = await db.Set<FinancialApprovalRequest>().FirstOrDefaultAsync(r => r.TenantId == tenantId);
            Assert.NotNull(approvalRequest);
            Assert.Equal("CREDIT_LIMIT_CHANGE", approvalRequest.SourceEntityType);
            Assert.Equal(customerId.ToString(), approvalRequest.SourceEntityId);
            Assert.Equal(15000.00m, approvalRequest.RequestedAmount);
            Assert.Equal(OticaSaas.Domain.Entities.Enums.FinancialApprovalRequestStatus.PENDING, approvalRequest.Status);
        }
    }
}
