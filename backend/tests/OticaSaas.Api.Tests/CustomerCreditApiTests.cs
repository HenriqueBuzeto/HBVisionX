using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using OticaSaas.Api.Security.Scopes;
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

    private static async Task<CustomerCreditController> CreateControllerAsync(AppDbContext db,Guid tenantId,Guid customerId,Guid? branchId=null)
    {
        var actor=Guid.NewGuid();
        var branch=branchId??Guid.NewGuid();
        db.Customers.Add(new Customer{Id=customerId,TenantId=tenantId,Name="Credit test"});
        db.Branches.Add(new Branch{Id=branch,TenantId=tenantId,Name="Credit branch"});
        db.Users.Add(new User{Id=actor,TenantId=tenantId,Email=actor+"@example.invalid",Status="active",PrimaryBranchId=branch});
        await db.SaveChangesAsync();
        return new CustomerCreditController(db,new CustomerCreditEngineService(db,NullLogger<CustomerCreditEngineService>.Instance),new BranchAccessService(db))
        {
            ControllerContext=new ControllerContext{HttpContext=new DefaultHttpContext{User=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim("tenant_id",tenantId.ToString()),new Claim(ClaimTypes.NameIdentifier,actor.ToString())},"Test"))}}
        };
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
            var controller = await CreateControllerAsync(db,tenantId,customerId);

            Assert.IsType<ForbidResult>(await controller.GetProfile(customerId,Guid.NewGuid(),default));
            Assert.IsType<NotFoundResult>(await controller.GetProfile(Guid.NewGuid(),tenantId,default));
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
            var controller = await CreateControllerAsync(db,tenantId,customerId,branchId);
            Assert.IsType<ForbidResult>(await controller.SubmitExceptionForApproval(customerId,tenantId,Guid.NewGuid(),2500m,"OTHER",default));

            var actionResult = await controller.SubmitExceptionForApproval(customerId, tenantId, branchId, 2500.00m, "DRAFT-OVERRIDE-123", default);
            var okResult = Assert.IsType<OkObjectResult>(actionResult);

            var approvalRequest = await db.Set<FinancialApprovalRequest>().FirstOrDefaultAsync(r => r.TenantId == tenantId);
            Assert.NotNull(approvalRequest);
            Assert.Equal("CREDIT_SALE_EXCEPTION", approvalRequest.SourceEntityType);
            Assert.Equal(customerId.ToString(), approvalRequest.SourceEntityId);
            Assert.Equal(controller.User.FindFirst(ClaimTypes.NameIdentifier)!.Value,approvalRequest.RequestedByUserId);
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
            var controller = await CreateControllerAsync(db,tenantId,customerId);

            var actionResult = await controller.SubmitLimitChangeForApproval(customerId, tenantId, 15000.00m, "Solicitação de aumento de limite para cliente Premium", default);
            var okResult = Assert.IsType<OkObjectResult>(actionResult);

            var approvalRequest = await db.Set<FinancialApprovalRequest>().FirstOrDefaultAsync(r => r.TenantId == tenantId);
            Assert.NotNull(approvalRequest);
            Assert.Equal("CREDIT_LIMIT_CHANGE", approvalRequest.SourceEntityType);
            Assert.Equal(customerId.ToString(), approvalRequest.SourceEntityId);
            Assert.Equal(controller.User.FindFirst(ClaimTypes.NameIdentifier)!.Value,approvalRequest.RequestedByUserId);
            Assert.Equal(15000.00m, approvalRequest.RequestedAmount);
            Assert.Equal(OticaSaas.Domain.Entities.Enums.FinancialApprovalRequestStatus.PENDING, approvalRequest.Status);
        }
    }
}
