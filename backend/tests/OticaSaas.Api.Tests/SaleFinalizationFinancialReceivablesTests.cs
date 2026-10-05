using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Api.Contracts.Sales;
using OticaSaas.Api.Services;
using OticaSaas.Domain.Entities;
using OticaSaas.Application.Services;
using Xunit;

namespace OticaSaas.Api.Tests;

public class SaleFinalizationFinancialReceivablesTests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<OticaSaas.Infrastructure.Persistence.AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_finalization_{Guid.NewGuid():N}")
            .ConfigureWarnings(x => x.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task CompleteAsync_MixedPayment_GeneratesPaidAndOpenFinancialReceivables()
    {
        using var dbContext = CreateContext();

        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var saleId = Guid.NewGuid();
        var cashSessionId = Guid.NewGuid();

        var cashSession = new CashSession
        {
            Id = cashSessionId,
            TenantId = tenantId,
            BranchId = branchId,
            Status = "open",
            OpenedAt = DateTimeOffset.UtcNow,
            OpeningAmount = 100m
        };

        var sale = new Sale
        {
            Id = saleId,
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            CashSessionId = cashSessionId,
            Status = "draft",
            TotalAmount = 300m,
            SubtotalAmount = 300m,
            Items = new List<SaleItem>
            {
                new SaleItem { Id = Guid.NewGuid(), TenantId = tenantId, SaleId = saleId, UnitPrice = 300m, Quantity = 1, LineTotal = 300m }
            }
        };

        var paymentPix = new SalePayment { Id = Guid.NewGuid(), TenantId = tenantId, SaleId = saleId, Method = "pix", Amount = 100m };
        var paymentBoleto = new SalePayment { Id = Guid.NewGuid(), TenantId = tenantId, SaleId = saleId, Method = "boleto", Amount = 200m };

        dbContext.CashSessions.Add(cashSession);
        dbContext.Sales.Add(sale);
        dbContext.SalePayments.AddRange(paymentPix, paymentBoleto);
        await dbContext.SaveChangesAsync();

        var generator = new FinancialReceivableNumberGenerator(dbContext);

        var service = new SaleFinalizationService(
            dbContext,
            null!,
            null!,
            null!,
            null!,
            null!,
            generator,
            NullLogger<SaleFinalizationService>.Instance
        );

        var request = new CompleteSaleRequest { IdempotencyKey = "key-test-123" };

        var completedSale = await service.CompleteAsync(tenantId, userId, saleId, request, CancellationToken.None);

        completedSale.Status.Should().Be("Completed");

        var receivables = await dbContext.FinancialReceivables
            .Where(r => r.TenantId == tenantId && r.SaleId == saleId)
            .OrderBy(r => r.InstallmentNumber)
            .ToListAsync();

        receivables.Should().HaveCount(2);

        // Parcel 1: Pix -> paid
        var r1 = receivables[0];
        r1.Status.Should().Be("paid");
        r1.PaidAmount.Should().Be(100m);
        r1.InstallmentNumber.Should().Be(1);
        r1.TotalInstallments.Should().Be(2);
        r1.ReceivableNumber.Should().Contain("REC-");

        // Parcel 2: Boleto -> open
        var r2 = receivables[1];
        r2.Status.Should().Be("open");
        r2.PaidAmount.Should().Be(0m);
        r2.InstallmentNumber.Should().Be(2);
        r2.TotalInstallments.Should().Be(2);
        r2.ReceivableNumber.Should().Contain("REC-");
    }
}
