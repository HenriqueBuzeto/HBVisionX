using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests;

public class FinancialReceivablePhase1And2Tests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<OticaSaas.Infrastructure.Persistence.AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_rec_phase12_{Guid.NewGuid():N}")
            .ConfigureWarnings(x => x.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    [Fact]
    public void FinancialReceivable_RegisterPayment_AppendsMovementAndRecalculatesStatusAndEffectiveAmount()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var receivable = new FinancialReceivable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            OriginalAmount = 1000m,
            Amount = 1000m,
            Status = "OPEN",
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10))
        };

        // Act 1: Partial payment of R$ 400 with R$ 10 interest and R$ 5 discount
        var payment1 = new FinancialReceivablePayment(
            tenantId, branchId, receivable.Id,
            amount: 400m, discountAmount: 5m, interestAmount: 10m, penaltyAmount: 0m,
            paidAt: DateTimeOffset.UtcNow, paymentMethod: "pix", userId: userId, idempotencyKey: "key-1"
        );

        receivable.RegisterPayment(payment1);

        // EffectiveAmount = 1000 + 10 - 5 = 1005
        // NetPaid = 400
        // RemainingAmount = 1005 - 400 = 605
        receivable.EffectiveAmount.Should().Be(1005m);
        receivable.NetPaidAmount.Should().Be(400m);
        receivable.RemainingAmount.Should().Be(605m);
        receivable.Status.Should().Be("PARTIALLY_PAID");
        receivable.Payments.Should().HaveCount(1);

        // Act 2: Quitting the rest R$ 605
        var payment2 = new FinancialReceivablePayment(
            tenantId, branchId, receivable.Id,
            amount: 605m, discountAmount: 0m, interestAmount: 0m, penaltyAmount: 0m,
            paidAt: DateTimeOffset.UtcNow, paymentMethod: "dinheiro", userId: userId, idempotencyKey: "key-2"
        );

        receivable.RegisterPayment(payment2);

        receivable.RemainingAmount.Should().Be(0m);
        receivable.Status.Should().Be("PAID");
        receivable.PaidDate.Should().NotBeNull();
        receivable.Payments.Should().HaveCount(2);
    }

    [Fact]
    public void FinancialReceivable_RegisterPayment_Overpayment_ThrowsInvalidOperationException()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var receivable = new FinancialReceivable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            OriginalAmount = 100m,
            Amount = 100m,
            Status = "OPEN"
        };

        var overpayment = new FinancialReceivablePayment(
            tenantId, branchId, receivable.Id,
            amount: 150m, discountAmount: 0m, interestAmount: 0m, penaltyAmount: 0m,
            paidAt: DateTimeOffset.UtcNow, paymentMethod: "pix", userId: userId
        );

        Action act = () => receivable.RegisterPayment(overpayment);
        act.Should().Throw<InvalidOperationException>().WithMessage("*exceeds remaining amount*");
    }

    [Fact]
    public void FinancialReceivable_RegisterReversal_DecreasesNetPaidAndRestoresStatus()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var receivable = new FinancialReceivable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            OriginalAmount = 500m,
            Amount = 500m,
            Status = "OPEN"
        };

        var payment = new FinancialReceivablePayment(
            tenantId, branchId, receivable.Id,
            amount: 500m, discountAmount: 0m, interestAmount: 0m, penaltyAmount: 0m,
            paidAt: DateTimeOffset.UtcNow, paymentMethod: "pix", userId: userId
        );
        receivable.RegisterPayment(payment);
        receivable.Status.Should().Be("PAID");

        var reversal = new FinancialReceivablePaymentReversal(
            tenantId, branchId, receivable.Id, payment.Id,
            revertedAmount: 500m, revertedAt: DateTimeOffset.UtcNow, userId: userId, reason: "Erro operacional no caixa"
        );

        receivable.RegisterReversal(reversal);

        receivable.NetPaidAmount.Should().Be(0m);
        receivable.RemainingAmount.Should().Be(500m);
        receivable.Status.Should().Be("OPEN");
        receivable.PaidDate.Should().BeNull();
        receivable.Reversals.Should().HaveCount(1);
    }
}
