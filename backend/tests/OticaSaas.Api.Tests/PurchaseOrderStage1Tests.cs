using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class PurchaseOrderStage1Tests
{
    private TestAppDbContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(x => x.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public void Hasher_Generates_Deterministic_Hash_Regardless_Of_Item_Order()
    {
        // Arrange
        var hasher = new PurchaseOrderSnapshotHasher();
        
        var order1 = new PurchaseOrder
        {
            TenantId = Guid.NewGuid(),
            BranchId = Guid.NewGuid(),
            SupplierId = Guid.NewGuid(),
            TotalAmount = 500.00m,
            Items = new List<PurchaseOrderItem>
            {
                new() { Id = Guid.NewGuid(), Description = "Item A", QuantityOrdered = 10, UnitCost = 25 },
                new() { Id = Guid.NewGuid(), Description = "Item B", QuantityOrdered = 5, UnitCost = 50 }
            }
        };

        var order2 = new PurchaseOrder
        {
            TenantId = order1.TenantId,
            BranchId = order1.BranchId,
            SupplierId = order1.SupplierId,
            TotalAmount = 500.00m,
            Items = new List<PurchaseOrderItem>
            {
                order1.Items.Last(),
                order1.Items.First()
            }
        };

        // Act
        var hash1 = hasher.GenerateSnapshotHash(order1);
        var hash2 = hasher.GenerateSnapshotHash(order2);

        // Assert
        Assert.Equal(hash1, hash2);
    }

    [Fact]
    public async Task PolicyService_Selects_Most_Specific_Rule()
    {
        // Arrange
        using var db = GetInMemoryDbContext();
        var policyService = new PurchaseApprovalPolicyService(db);

        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        // Regra geral
        db.PurchaseApprovalPolicies.Add(new PurchaseApprovalPolicy
        {
            TenantId = tenantId,
            MinimumAmount = 0,
            MaximumAmount = 10000,
            ApprovalLevel = 1,
            Sequence = 1,
            AllowsOwnApproval = false
        });

        // Regra específica da filial
        db.PurchaseApprovalPolicies.Add(new PurchaseApprovalPolicy
        {
            TenantId = tenantId,
            BranchId = branchId,
            MinimumAmount = 0,
            MaximumAmount = 10000,
            ApprovalLevel = 1,
            Sequence = 1,
            AllowsOwnApproval = true // Override
        });

        await db.SaveChangesAsync();

        // Act
        var plan = await policyService.GetApprovalPlanAsync(tenantId, branchId, 5000m, userId, CancellationToken.None);

        // Assert
        Assert.Single(plan.Levels);
        Assert.True(plan.Levels.First().AllowsOwnApproval); // Precedência da filial
    }

    [Fact]
    public async Task ApprovalService_Requires_Distinct_Approvers_When_Configured()
    {
        // Arrange
        using var db = GetInMemoryDbContext();
        var hasher = new PurchaseOrderSnapshotHasher();
        var policyService = new PurchaseApprovalPolicyService(db);
        var approvalService = new PurchaseOrderApprovalService(db, hasher, policyService);

        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var buyerId = Guid.NewGuid();
        var approverId = Guid.NewGuid();

        // Regras multinivel
        db.PurchaseApprovalPolicies.Add(new PurchaseApprovalPolicy
        {
            TenantId = tenantId,
            MinimumAmount = 0,
            MaximumAmount = 50000,
            ApprovalLevel = 1,
            Sequence = 1,
            RequiresDistinctApprover = true,
            AllowsOwnApproval = true
        });

        db.PurchaseApprovalPolicies.Add(new PurchaseApprovalPolicy
        {
            TenantId = tenantId,
            MinimumAmount = 0,
            MaximumAmount = 50000,
            ApprovalLevel = 2,
            Sequence = 1,
            RequiresDistinctApprover = true,
            AllowsOwnApproval = true
        });

        var order = new PurchaseOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            BuyerId = buyerId,
            Status = PurchaseOrderStatus.Draft,
            Items = new List<PurchaseOrderItem>
            {
                new() { Id = Guid.NewGuid(), Description = "Item A", QuantityOrdered = 10, UnitCost = 100 }
            }
        };
        db.PurchaseOrders.Add(order);
        await db.SaveChangesAsync();

        // Act & Assert
        await approvalService.SubmitForApprovalAsync(order.Id, buyerId, CancellationToken.None);
        
        // Primeira aprovação pelo aprovador
        await approvalService.ApproveAsync(order.Id, approverId, "Aprovado lvl 1", CancellationToken.None);

        // Segunda aprovação pelo mesmo aprovador deve falhar
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await approvalService.ApproveAsync(order.Id, approverId, "Aprovado lvl 2", CancellationToken.None);
        });
    }
}
