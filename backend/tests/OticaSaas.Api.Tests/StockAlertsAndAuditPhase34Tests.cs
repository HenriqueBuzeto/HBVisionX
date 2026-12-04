using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Features.Stock.Queries.Alerts;
using OticaSaas.Application.Features.Stock.Queries.Audit;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class StockAlertsAndAuditPhase34Tests
{
    private AppDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"OticaSaas_AlertsAudit_{Guid.NewGuid()}")
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task Alerts_DetectsStockNegative_AndStockout_WithCorrectSeverity()
    {
        // Arrange
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var branch = new Branch { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Loja Matriz" };
        db.Branches.Add(branch);

        var prodNegative = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Armação Negativa", Sku = "NEG-01", StockControl = true, Status = "active" };
        var prodStockout = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Solar Esgotado", Sku = "SOL-00", StockControl = true, Status = "active" };
        db.Products.AddRange(prodNegative, prodStockout);

        // Saldo negativo (-2 un)
        db.StockBalances.Add(new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branch.Id,
            ProductId = prodNegative.Id,
            PhysicalQuantity = -2m
        });

        // Saldo zero com política de mínimo de 5
        db.StockBalances.Add(new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branch.Id,
            ProductId = prodStockout.Id,
            PhysicalQuantity = 0m
        });

        db.ReplenishmentPolicies.Add(new ReplenishmentPolicy
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branch.Id,
            ProductId = prodStockout.Id,
            MinimumStock = 5m,
            MaximumStock = 15m
        });

        await db.SaveChangesAsync();

        var handler = new GetStockAlertsEnterpriseQueryHandler(db);
        var query = new GetStockAlertsEnterpriseQuery { TenantId = tenantId, BranchId = branch.Id };

        // Act
        var alerts = await handler.Handle(query, default);

        // Assert
        Assert.Equal(2, alerts.Count);
        var negAlert = alerts.FirstOrDefault(a => a.Type == StockAlertConstants.TypeStockNegative);
        Assert.NotNull(negAlert);
        Assert.Equal(StockAlertConstants.SeverityCritical, negAlert.Severity);

        var rupAlert = alerts.FirstOrDefault(a => a.Type == StockAlertConstants.TypeStockout);
        Assert.NotNull(rupAlert);
        Assert.Equal(StockAlertConstants.SeverityHigh, rupAlert.Severity);
    }

    [Fact]
    public async Task Alerts_DetectsOpticalConditionalOverdue_AndConsignmentExpiring()
    {
        // Arrange
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var branch = new Branch { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Loja Centro" };
        var customer = new Customer { Id = Guid.NewGuid(), TenantId = tenantId, Name = "João Cliente" };
        var supplier = new Supplier { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Fornecedor Luxottica" };
        db.Branches.Add(branch);
        db.Customers.Add(customer);
        db.Suppliers.Add(supplier);

        // Condicional vencida há 10 dias
        db.OpticalConditionals.Add(new OpticalConditional
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branch.Id,
            CustomerId = customer.Id,
            ConditionalNumber = "COND-2026-0001",
            Status = ConditionalConstants.StatusOutWithCustomer,
            DueDate = DateTimeOffset.UtcNow.AddDays(-10)
        });

        // Consignação mercantil vencendo em 5 dias
        db.ConsignmentAgreements.Add(new ConsignmentAgreement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branch.Id,
            SupplierId = supplier.Id,
            AgreementNumber = "CSG-2026-0005",
            Status = ConsignmentConstants.StatusActive,
            StartDate = DateTimeOffset.UtcNow.AddMonths(-3),
            EndDate = DateTimeOffset.UtcNow.AddDays(5)
        });

        await db.SaveChangesAsync();

        var handler = new GetStockAlertsEnterpriseQueryHandler(db);
        var query = new GetStockAlertsEnterpriseQuery { TenantId = tenantId, BranchId = branch.Id };

        // Act
        var alerts = await handler.Handle(query, default);

        // Assert
        var condAlert = alerts.FirstOrDefault(a => a.Category == StockAlertConstants.CategoryConditional);
        Assert.NotNull(condAlert);
        Assert.Equal(StockAlertConstants.TypeConditionalOverdue, condAlert.Type);
        Assert.Equal(StockAlertConstants.SeverityCritical, condAlert.Severity);

        var csgAlert = alerts.FirstOrDefault(a => a.Category == StockAlertConstants.CategoryConsignment);
        Assert.NotNull(csgAlert);
        Assert.Equal(StockAlertConstants.TypeConsignmentExpiring, csgAlert.Type);
    }

    [Fact]
    public async Task Reconciliation_DetectsDiscrepancy_BetweenStockBalanceAndLedger()
    {
        // Arrange
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var branch = new Branch { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Filial Shopping" };
        var product = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Lente Crizal Sapphire", Sku = "LEN-CRZ", StockControl = true, Status = "active" };
        db.Branches.Add(branch);
        db.Products.Add(product);

        // StockBalance com 10 unidades
        db.StockBalances.Add(new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branch.Id,
            ProductId = product.Id,
            PhysicalQuantity = 10m,
            ReservedQuantity = 0m
        });

        // Ledger somando apenas 8 unidades (+10 entrada, -2 saída)
        db.StockMovements.AddRange(
            new StockMovement
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branch.Id,
                ProductId = product.Id,
                MovementType = StockMovementTypes.PurchaseReceipt,
                PhysicalDelta = 10m,
                Status = "posted"
            },
            new StockMovement
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branch.Id,
                ProductId = product.Id,
                MovementType = StockMovementTypes.Sale,
                PhysicalDelta = -2m,
                Status = "posted"
            }
        );

        await db.SaveChangesAsync();

        var handler = new ReconcileStockIntegrityQueryHandler(db);
        var query = new ReconcileStockIntegrityQuery { TenantId = tenantId, BranchId = branch.Id, ProductId = product.Id };

        // Act
        var reconciliations = await handler.Handle(query, default);

        // Assert
        Assert.Single(reconciliations);
        var item = reconciliations[0];
        Assert.True(item.HasDiscrepancy);
        Assert.Equal(10m, item.CurrentStockBalancePhysical);
        Assert.Equal(8m, item.ReconciledLedgerSumPhysical);
        Assert.Equal(2m, item.DiscrepancyPhysical);
    }
}
