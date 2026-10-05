using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests;

public class FinancialPayablePhase1Tests
{
    [Fact]
    public void FinancialPayable_RegisterPayment_AppendsMovementAndRecalculatesStatusAndEffectiveAmount()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var payable = new FinancialPayable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            OriginalAmount = 1000m,
            Amount = 1000m,
            Status = "OPEN",
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
            CompetenceDate = DateOnly.FromDateTime(DateTime.UtcNow),
            IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
            PayableNumber = "PAG-2026-000001"
        };

        // Partial payment of R$ 400 with R$ 10 interest and R$ 5 discount
        var payment1 = new FinancialPayablePayment(
            tenantId, branchId, payable.Id,
            amount: 400m, discountAmount: 5m, interestAmount: 10m, penaltyAmount: 0m,
            paidAt: DateTimeOffset.UtcNow, paymentMethod: "pix", userId: userId, idempotencyKey: "key-1"
        );

        payable.RegisterPayment(payment1);

        payable.EffectiveAmount.Should().Be(1005m);
        payable.NetPaidAmount.Should().Be(400m);
        payable.RemainingAmount.Should().Be(605m);
        payable.Status.Should().Be("PARTIALLY_PAID");
        payable.Payments.Should().HaveCount(1);

        // Quitting the rest R$ 605
        var payment2 = new FinancialPayablePayment(
            tenantId, branchId, payable.Id,
            amount: 605m, discountAmount: 0m, interestAmount: 0m, penaltyAmount: 0m,
            paidAt: DateTimeOffset.UtcNow, paymentMethod: "transferencia", userId: userId, idempotencyKey: "key-2"
        );

        payable.RegisterPayment(payment2);

        payable.RemainingAmount.Should().Be(0m);
        payable.Status.Should().Be("PAID");
        payable.PaidDate.Should().NotBeNull();
        payable.Payments.Should().HaveCount(2);
    }

    [Fact]
    public void FinancialPayable_RegisterPayment_Overpayment_ThrowsInvalidOperationException()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var payable = new FinancialPayable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            OriginalAmount = 200m,
            Amount = 200m,
            Status = "OPEN"
        };

        var overpayment = new FinancialPayablePayment(
            tenantId, branchId, payable.Id,
            amount: 250m, discountAmount: 0m, interestAmount: 0m, penaltyAmount: 0m,
            paidAt: DateTimeOffset.UtcNow, paymentMethod: "pix", userId: userId
        );

        Action act = () => payable.RegisterPayment(overpayment);
        act.Should().Throw<InvalidOperationException>().WithMessage("*exceeds remaining amount*");
    }

    [Fact]
    public void FinancialPayable_RegisterReversal_ValidatesMaximumReversibleAmount()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var payable = new FinancialPayable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            OriginalAmount = 1000m,
            Amount = 1000m,
            Status = "OPEN"
        };

        var payment = new FinancialPayablePayment(
            tenantId, branchId, payable.Id,
            amount: 1000m, discountAmount: 0m, interestAmount: 0m, penaltyAmount: 0m,
            paidAt: DateTimeOffset.UtcNow, paymentMethod: "pix", userId: userId
        );
        payable.RegisterPayment(payment);

        // Revert R$ 300 first
        var reversal1 = new FinancialPayablePaymentReversal(
            tenantId, branchId, payable.Id, payment.Id,
            revertedAmount: 300m, revertedAt: DateTimeOffset.UtcNow, userId: userId, reason: "Estorno parcial"
        );
        payable.RegisterReversal(reversal1);

        payable.NetPaidAmount.Should().Be(700m);
        payable.RemainingAmount.Should().Be(300m);
        payable.Status.Should().Be("PARTIALLY_PAID");

        // Attempting to revert R$ 800 (when only R$ 700 is reversible) must throw InvalidOperationException
        var invalidReversal = new FinancialPayablePaymentReversal(
            tenantId, branchId, payable.Id, payment.Id,
            revertedAmount: 800m, revertedAt: DateTimeOffset.UtcNow, userId: userId, reason: "Estorno excessivo"
        );

        Action act = () => payable.RegisterReversal(invalidReversal);
        act.Should().Throw<InvalidOperationException>().WithMessage("*exceeds maximum reversible amount*");
    }
}
