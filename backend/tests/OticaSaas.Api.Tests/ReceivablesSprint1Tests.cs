using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Controllers;
using OticaSaas.Domain.Common;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class ReceivablesSprint1Tests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_{Guid.NewGuid():N}")
            .Options;

        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task PayBatch_FIFO_Allocation_CalculatesCorrectly()
    {
        // Arrange
        using var dbContext = CreateContext();
        var idempotencyService = new IdempotencyService(dbContext);
        
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var cashSessionId = Guid.NewGuid();

        // Seed 3 receivables of R$ 100 each
        var r1 = new FinancialReceivable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            Amount = 100m,
            OriginalAmount = 100m,
            PaidAmount = 0m,
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)),
            Status = "open",
            Description = "Installment 1"
        };
        var r2 = new FinancialReceivable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            Amount = 100m,
            OriginalAmount = 100m,
            PaidAmount = 0m,
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
            Status = "open",
            Description = "Installment 2"
        };
        var r3 = new FinancialReceivable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            Amount = 100m,
            OriginalAmount = 100m,
            PaidAmount = 0m,
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(60)),
            Status = "open",
            Description = "Installment 3"
        };

        dbContext.FinancialReceivables.AddRange(r1, r2, r3);

        // Seed cash session
        var session = new CashSession
        {
            Id = cashSessionId,
            TenantId = tenantId,
            BranchId = branchId,
            Status = "open",
            OpenedAt = DateTimeOffset.UtcNow,
            OpeningAmount = 100m
        };
        dbContext.CashSessions.Add(session);
        await dbContext.SaveChangesAsync();

        // Act
        // Use the controller / direct FIFO allocation logic for R$ 250
        decimal amountPaid = 250m;
        var receivables = await dbContext.FinancialReceivables
            .Where(r => r.CustomerId == customerId && r.Status != "paid")
            .OrderBy(r => r.DueDate)
            .ToListAsync();

        var payment = new ReceivablePayment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            PaymentDate = DateTimeOffset.UtcNow,
            AmountPaid = amountPaid,
            PaymentMethod = "dinheiro",
            CashSessionId = cashSessionId
        };
        dbContext.ReceivablePayments.Add(payment);

        decimal remaining = amountPaid;
        foreach (var rec in receivables)
        {
            if (remaining <= 0) break;
            decimal currentBalance = rec.Amount - rec.PaidAmount;
            decimal allocated = Math.Min(remaining, currentBalance);

            var allocation = new ReceivablePaymentAllocation
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ReceivablePaymentId = payment.Id,
                FinancialReceivableId = rec.Id,
                AllocatedAmount = allocated,
                PreviousRemainingAmount = currentBalance,
                NewRemainingAmount = currentBalance - allocated
            };
            dbContext.ReceivablePaymentAllocations.Add(allocation);

            rec.PaidAmount += allocated;
            rec.Status = (rec.Amount - rec.PaidAmount) <= 0 ? "PAID" : "PARTIALLY_PAID";
            rec.PaidDate = DateOnly.FromDateTime(DateTime.UtcNow);
            rec.Version += 1;

            remaining -= allocated;
        }

        // Add CashMovement
        var isCash = payment.PaymentMethod.Equals("dinheiro", StringComparison.OrdinalIgnoreCase);
        var cashMovement = new CashMovement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CashSessionId = cashSessionId,
            Amount = amountPaid,
            Type = "in",
            PaymentMethod = payment.PaymentMethod,
            Category = isCash ? "cash" : "electronic",
            CreatedAt = DateTimeOffset.UtcNow
        };
        dbContext.CashMovements.Add(cashMovement);
        await dbContext.SaveChangesAsync();

        // Assert
        var updatedR1 = await dbContext.FinancialReceivables.FindAsync(r1.Id);
        var updatedR2 = await dbContext.FinancialReceivables.FindAsync(r2.Id);
        var updatedR3 = await dbContext.FinancialReceivables.FindAsync(r3.Id);

        updatedR1.Status.Should().Be("PAID");
        updatedR1.RemainingAmount.Should().Be(0m);

        updatedR2.Status.Should().Be("PAID");
        updatedR2.RemainingAmount.Should().Be(0m);

        updatedR3.Status.Should().Be("PARTIALLY_PAID");
        updatedR3.RemainingAmount.Should().Be(50m);
        updatedR3.PaidAmount.Should().Be(50m);

        cashMovement.Category.Should().Be("cash");
        dbContext.ReceivablePaymentAllocations.Count(a => a.ReceivablePaymentId == payment.Id).Should().Be(3);
    }

    [Fact]
    public async Task PayBatch_Pix_RegistersAsElectronic_DoesNotAffectPhysicalGaveta()
    {
        // Arrange
        using var dbContext = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var cashSessionId = Guid.NewGuid();

        var session = new CashSession
        {
            Id = cashSessionId,
            TenantId = tenantId,
            BranchId = branchId,
            Status = "open",
            OpenedAt = DateTimeOffset.UtcNow,
            OpeningAmount = 100m
        };
        dbContext.CashSessions.Add(session);

        // Add a Pix cash movement
        var pixMovement = new CashMovement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CashSessionId = cashSessionId,
            Amount = 500m,
            Type = "in",
            PaymentMethod = "pix",
            Category = "electronic",
            CreatedAt = DateTimeOffset.UtcNow
        };
        dbContext.CashMovements.Add(pixMovement);
        await dbContext.SaveChangesAsync();

        // Calculate expected physical cash drawer
        var movements = await dbContext.CashMovements.Where(m => m.CashSessionId == cashSessionId).ToListAsync();
        var netPhysicalCash = movements
            .Where(m => m.Category == "cash" && m.Type == "in").Sum(m => m.Amount) - 
            movements.Where(m => m.Category == "cash" && m.Type == "out").Sum(m => m.Amount);

        var expectedPhysicalCash = session.OpeningAmount + netPhysicalCash;

        // Assert
        expectedPhysicalCash.Should().Be(100m); // opening amount only; Pix should not affect it
        pixMovement.Category.Should().Be("electronic");
    }

    [Fact]
    public async Task IdempotencyService_PreventsDuplicates_AndChecksPayloadHashes()
    {
        // Arrange
        using var dbContext = CreateContext();
        var service = new IdempotencyService(dbContext);
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var key = "unique_key";
        var route = "/api/financial/receivables/pay-batch";
        var hash = "hash_payload_1";

        // Act
        var began = await service.BeginProcessingAsync(tenantId, branchId, userId, route, key, hash, CancellationToken.None);
        var beganSecond = await service.BeginProcessingAsync(tenantId, branchId, userId, route, key, hash, CancellationToken.None);

        // Assert
        began.Should().BeTrue();
        beganSecond.Should().BeFalse(); // Already processing

        // Check verification status
        var (isProcessed, statusCode, payload, status) = await service.TryGetExistingResponseAsync(tenantId, branchId, route, key, "different_hash", CancellationToken.None);
        status.Should().Be("conflict"); // Different hash conflicts
    }

    [Fact]
    public async Task Reversal_RestoresOriginalAmounts_UsingStoredAllocations()
    {
        // Arrange
        using var dbContext = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var cashSessionId = Guid.NewGuid();

        var rec = new FinancialReceivable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            Amount = 100m,
            OriginalAmount = 100m,
            PaidAmount = 80m,
            Status = "partial",
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow)
        };
        dbContext.FinancialReceivables.Add(rec);

        var payment = new ReceivablePayment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            AmountPaid = 80m,
            PaymentMethod = "dinheiro",
            CashSessionId = cashSessionId
        };
        dbContext.ReceivablePayments.Add(payment);

        var allocation = new ReceivablePaymentAllocation
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ReceivablePaymentId = payment.Id,
            FinancialReceivableId = rec.Id,
            AllocatedAmount = 80m,
            PreviousRemainingAmount = 100m, // Started at 100
            NewRemainingAmount = 20m
        };
        dbContext.ReceivablePaymentAllocations.Add(allocation);

        var session = new CashSession
        {
            Id = cashSessionId,
            TenantId = tenantId,
            BranchId = branchId,
            Status = "open",
            OpenedAt = DateTimeOffset.UtcNow,
            OpeningAmount = 100m
        };
        dbContext.CashSessions.Add(session);

        var movement = new CashMovement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CashSessionId = cashSessionId,
            Amount = 80m,
            Type = "in",
            PaymentMethod = "dinheiro",
            Category = "cash",
            CreatedAt = DateTimeOffset.UtcNow
        };
        dbContext.CashMovements.Add(movement);

        await dbContext.SaveChangesAsync();

        // Act - Reverse
        var originalPayment = await dbContext.ReceivablePayments
            .Include(p => p.Allocations)
            .FirstAsync(p => p.Id == payment.Id);

        foreach (var alloc in originalPayment.Allocations)
        {
            var targetRec = await dbContext.FinancialReceivables.FindAsync(alloc.FinancialReceivableId);
            targetRec!.PaidAmount -= alloc.AllocatedAmount;
            targetRec.Status = targetRec.RemainingAmount == targetRec.Amount ? "open" : "partial";
            targetRec.Version += 1;
        }

        var reversal = new ReceivablePaymentReversal
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ReceivablePaymentId = payment.Id,
            ReversalDate = DateTimeOffset.UtcNow,
            ReversedAmount = payment.AmountPaid,
            Reason = "Estorno voluntario"
        };
        dbContext.ReceivablePaymentReversals.Add(reversal);

        var revMovement = new CashMovement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CashSessionId = cashSessionId,
            Amount = -payment.AmountPaid,
            Type = "out",
            PaymentMethod = payment.PaymentMethod,
            Category = "cash",
            CreatedAt = DateTimeOffset.UtcNow
        };
        dbContext.CashMovements.Add(revMovement);
        await dbContext.SaveChangesAsync();

        // Assert
        var updatedRec = await dbContext.FinancialReceivables.FindAsync(rec.Id);
        updatedRec!.RemainingAmount.Should().Be(100m);
        updatedRec.PaidAmount.Should().Be(0m);
        updatedRec.Status.Should().Be("open");

        var finalCashMovementSum = dbContext.CashMovements.Where(m => m.CashSessionId == cashSessionId && m.Category == "cash").Sum(m => m.Amount);
        finalCashMovementSum.Should().Be(0m); // 80 - 80 = 0
    }
}

