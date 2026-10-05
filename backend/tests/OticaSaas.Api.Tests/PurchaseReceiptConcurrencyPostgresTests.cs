// Rebuild force
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests;

[Collection("PostgresCollection")]
public class PurchaseReceiptConcurrencyPostgresTests
{
    private readonly PostgresTestBase _fixture;

    public PurchaseReceiptConcurrencyPostgresTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task PostReceiptAsync_Concurrency_OnlyOneSucceeds()
    {
        // Arrange
        using var contextSetup = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(contextSetup, tenantId, branchId, null, productId);

        contextSetup.Warehouses.Add(new Warehouse
        {
            Id = warehouseId,
            TenantId = tenantId,
            BranchId = branchId,
            Name = "Armazem Concorrência",
            Type = "STANDARD",
            IsActive = true
        });

        var receipt = new PurchaseReceipt
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ReceiptNumber = $"REC-{DateTime.UtcNow.Year}-000666",
            Status = PurchaseReceiptStatus.ReadyToPost,
            SourceType = "MANUAL_AUTHORIZED",
            Version = 1,
            Items = new List<PurchaseReceiptItem>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    ProductId = productId,
                    QuantityInStockUnit = 10,
                    ConversionFactor = 1,
                    ExpectedUnitCost = 100,
                    Dispositions = new List<PurchaseReceiptItemDisposition>
                    {
                        new() { Id = Guid.NewGuid(), TenantId = tenantId, DispositionType = "ACCEPTED", Quantity = 10, WarehouseId = warehouseId }
                    }
                }
            }
        };

        contextSetup.PurchaseReceipts.Add(receipt);
        await contextSetup.SaveChangesAsync();

        // Act
        // Simulate concurrent attempts using separate connections/contexts
        using var context1 = _fixture.CreateContext();
        using var context2 = _fixture.CreateContext();

        var service1 = new PurchaseReceiptPostingService(context1, new OticaSaas.Application.Services.Inventory.StockMovementService(context1));
        var service2 = new PurchaseReceiptPostingService(context2, new OticaSaas.Application.Services.Inventory.StockMovementService(context2));

        var task1 = Task.Run(() => service1.PostReceiptAsync(receipt.Id, userId, CancellationToken.None));
        var task2 = Task.Run(() => service2.PostReceiptAsync(receipt.Id, userId, CancellationToken.None));

        var results = await Task.WhenAll(
            task1.ContinueWith(t => t.IsFaulted ? t.Exception!.InnerException : null),
            task2.ContinueWith(t => t.IsFaulted ? t.Exception!.InnerException : null)
        );

        // Assert
        results.Length.Should().Be(2); // Operations initiated: 2
        var failures = results.Where(r => r != null).ToList();
        var successes = results.Count(r => r == null);

        successes.Should().Be(1); // Operations completed: 1
        failures.Should().HaveCount(1); // Operations rejected: 1

        // Verify that at least one of the attempts failed due to concurrency controls
        var firstFailure = failures.First();
        bool isValidException = firstFailure switch
        {
            InvalidOperationException invEx => invEx.Message != null && (invEx.Message.Contains("pronto para postagem") || invEx.Message.Contains("não encontrado") || invEx.Message.Contains("Concurrency exception while creating first balance")),
            DbUpdateConcurrencyException => true,
            DbUpdateException dbEx when dbEx.InnerException is Npgsql.PostgresException pgEx => 
                pgEx.SqlState == "23505" && 
                (pgEx.ConstraintName == "ux_stock_movements_operation_key" || 
                 pgEx.ConstraintName == "ux_stock_location_balance_without_variant" || 
                 pgEx.ConstraintName == "ux_stock_balances_without_variant" ||
                 pgEx.ConstraintName == "ux_stock_movements_idempotency"),
            _ => false
        };
        isValidException.Should().BeTrue("Exception did not match expected concurrency violations. Actual exception: " + firstFailure.ToString());

        // Verify database state
        using var checkContext = _fixture.CreateContext();
        
        // Recebimentos POSTED: 1
        var postedReceipt = await checkContext.PurchaseReceipts.FindAsync(receipt.Id);
        postedReceipt!.Status.Should().Be(PurchaseReceiptStatus.Posted);

        // Movimentos persistidos: exactly 1 set (1 item * 1 movement)
        var movements = await checkContext.StockMovements.Where(m => m.TenantId == tenantId).ToListAsync();
        movements.Should().HaveCount(1);

        // Linhas de saldo duplicadas: 0 (exactly 1 record in database)
        var balances = await checkContext.StockBalances
            .Where(b => b.TenantId == tenantId && b.BranchId == branchId && b.ProductId == productId)
            .ToListAsync();
        balances.Should().HaveCount(1);

        // Quantidade final: valor esperado (exactly 10)
        balances.First().PhysicalQuantity.Should().Be(10);
    }
}
[CollectionDefinition("PostgresCollection")]
public class PostgresCollection : ICollectionFixture<PostgresTestBase>
{
    // This class has no code, and is never created. Its purpose is simply
    // to be the place to apply [CollectionDefinition] and all the
    // ICollectionFixture<> interfaces.
}
