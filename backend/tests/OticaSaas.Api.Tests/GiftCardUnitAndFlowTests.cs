using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Controllers;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Application.Modules.GiftCards.Commands;
using OticaSaas.Application.Modules.GiftCards.DTOs;
using OticaSaas.Application.Modules.GiftCards.Handlers;
using OticaSaas.Application.Modules.GiftCards.Queries;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class GiftCardUnitAndFlowTests
{
    private AppDbContext CreateInMemoryDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new AppDbContext(options);
    }

    private ClaimsPrincipal CreatePrincipalWithTenant(Guid tenantId)
    {
        var claims = new List<Claim>
        {
            new Claim("tenant_id", tenantId.ToString()),
            new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        return new ClaimsPrincipal(identity);
    }

    [Fact]
    public async Task IssueGiftCard_CreatesCardAndInitialTransaction_WithIdempotency()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateInMemoryDbContext(dbName);

        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var handler = new IssueGiftCardCommandHandler(db);

        var cmd = new IssueGiftCardCommand
        {
            TenantId = tenantId,
            IssuedBranchId = branchId,
            Amount = 350.00m,
            RedeemScope = "TENANT",
            IdempotencyKey = "ISSUE_TEST_KEY_1",
            OriginType = "PROMOTIONAL",
            Justification = "Campanha promocional homologada pela gerência comercial"
        };

        // Act
        var cardId1 = await handler.Handle(cmd, CancellationToken.None);
        var cardId2 = await handler.Handle(cmd, CancellationToken.None); // Idempotent call

        // Assert
        cardId1.Should().Be(cardId2);

        var card = await db.GiftCards.Include(g => g.Transactions).FirstOrDefaultAsync(g => g.Id == cardId1);
        card.Should().NotBeNull();
        card!.OriginalBalance.Should().Be(350.00m);
        card.AvailableBalance.Should().Be(350.00m);
        card.Status.Should().Be("ACTIVE");
        card.Code.Should().NotBeNullOrWhiteSpace();
        card.MaskedCode.Should().EndWith(card.Code.Substring(card.Code.Length - 4));

        var tx = await db.GiftCardTransactions.FirstOrDefaultAsync(t => t.GiftCardId == cardId1);
        tx.Should().NotBeNull();
        tx!.TransactionType.Should().Be("ISSUE");
        tx.Amount.Should().Be(350.00m);
        tx.BalanceAfter.Should().Be(350.00m);
    }

    [Fact]
    public async Task RedeemGiftCard_PartialAndFull_PreventsNegativeBalanceAndEnforcesOCC()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateInMemoryDbContext(dbName);

        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var saleId1 = Guid.NewGuid();
        var saleId2 = Guid.NewGuid();

        var card = new GiftCard
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            IssuedBranchId = branchId,
            Code = "GIFTTEST1234",
            OriginalBalance = 200m,
            AvailableBalance = 200m,
            Status = "ACTIVE",
            Version = 1
        };
        db.GiftCards.Add(card);
        await db.SaveChangesAsync();

        var handler = new RedeemGiftCardCommandHandler(db);

        // Act 1 - Resgate Parcial (R$ 80)
        var cmd1 = new RedeemGiftCardCommand
        {
            TenantId = tenantId,
            RedeemingBranchId = branchId,
            SaleId = saleId1,
            Code = "GIFTTEST1234",
            Amount = 80m,
            IdempotencyKey = "REDEEM_80"
        };
        await handler.Handle(cmd1, CancellationToken.None);

        var cardAfter1 = await db.GiftCards.FindAsync(card.Id);
        cardAfter1!.AvailableBalance.Should().Be(120m);
        cardAfter1.Status.Should().Be("ACTIVE");
        cardAfter1.Version.Should().Be(2);

        // Act 2 - Tentativa de resgate acima do saldo (R$ 150 > R$ 120) deve falhar
        var cmdOver = new RedeemGiftCardCommand
        {
            TenantId = tenantId,
            RedeemingBranchId = branchId,
            SaleId = Guid.NewGuid(),
            Code = "GIFTTEST1234",
            Amount = 150m,
            IdempotencyKey = "REDEEM_OVER"
        };
        var actOver = () => handler.Handle(cmdOver, CancellationToken.None);
        await actOver.Should().ThrowAsync<ValidationException>()
            .WithMessage("*Saldo insuficiente*");

        // Act 3 - Resgate do Saldo Restante (R$ 120) -> Deve esgotar o cartão
        var cmd2 = new RedeemGiftCardCommand
        {
            TenantId = tenantId,
            RedeemingBranchId = branchId,
            SaleId = saleId2,
            Code = "GIFTTEST1234",
            Amount = 120m,
            IdempotencyKey = "REDEEM_120"
        };
        await handler.Handle(cmd2, CancellationToken.None);

        var cardAfter2 = await db.GiftCards.FindAsync(card.Id);
        cardAfter2!.AvailableBalance.Should().Be(0m);
        cardAfter2.Status.Should().Be("DEPLETED");

        var txs = await db.GiftCardTransactions.Where(t => t.GiftCardId == card.Id).ToListAsync();
        txs.Should().HaveCount(2);
        txs.All(t => t.TransactionType == "REDEEM").Should().BeTrue();
    }

    [Fact]
    public async Task ReverseGiftCard_ReversesRedemptionAtomically()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateInMemoryDbContext(dbName);

        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var saleId = Guid.NewGuid();

        var card = new GiftCard
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            IssuedBranchId = branchId,
            Code = "REVERSTEST99",
            OriginalBalance = 100m,
            AvailableBalance = 0m,
            Status = "DEPLETED",
            Version = 2
        };
        db.GiftCards.Add(card);

        var redeemTx = new GiftCardTransaction
        {
            Id = Guid.NewGuid(),
            GiftCardId = card.Id,
            TenantId = tenantId,
            BranchId = branchId,
            TransactionType = "REDEEM",
            Amount = -100m,
            BalanceAfter = 0m,
            SaleId = saleId,
            IdempotencyKey = "ORIGINAL_REDEEM"
        };
        db.GiftCardTransactions.Add(redeemTx);
        await db.SaveChangesAsync();

        var reverseHandler = new ReverseGiftCardCommandHandler(db);

        // Act
        var revCmd = new ReverseGiftCardCommand
        {
            TenantId = tenantId,
            SaleId = saleId,
            IdempotencyKey = "REVERSE_SALE_KEY"
        };
        await reverseHandler.Handle(revCmd, CancellationToken.None);

        // Assert
        var cardAfter = await db.GiftCards.FindAsync(card.Id);
        cardAfter!.AvailableBalance.Should().Be(100m);
        cardAfter.Status.Should().Be("ACTIVE");

        var revTx = await db.GiftCardTransactions.FirstOrDefaultAsync(t => t.TransactionType == "REVERSAL" && t.GiftCardId == card.Id);
        revTx.Should().NotBeNull();
        revTx!.Amount.Should().Be(100m);
        revTx.BalanceAfter.Should().Be(100m);
    }

    [Fact]
    public async Task CancelGiftCard_ZeroesBalanceAndAppendsCancelTransaction()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateInMemoryDbContext(dbName);

        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        var card = new GiftCard
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            IssuedBranchId = branchId,
            Code = "CANCELTEST01",
            OriginalBalance = 150m,
            AvailableBalance = 150m,
            Status = "ACTIVE",
            Version = 1
        };
        db.GiftCards.Add(card);
        await db.SaveChangesAsync();

        var cancelHandler = new CancelGiftCardCommandHandler(db);

        // Act
        var cancelCmd = new CancelGiftCardCommand
        {
            TenantId = tenantId,
            GiftCardId = card.Id,
            ActionType = "CANCEL",
            SettlementMode = "REFUND_CASH",
            Reason = "Cancelamento por solicitação do comprador com reembolso em espécie comprovado",
            IdempotencyKey = "CANCEL_KEY_123"
        };
        await cancelHandler.Handle(cancelCmd, CancellationToken.None);

        // Assert
        var cardAfter = await db.GiftCards.FindAsync(card.Id);
        cardAfter!.AvailableBalance.Should().Be(0m);
        cardAfter.Status.Should().Be("CANCELLED");

        var cancelTx = await db.GiftCardTransactions.FirstOrDefaultAsync(t => t.TransactionType == "CANCEL" && t.GiftCardId == card.Id);
        cancelTx.Should().NotBeNull();
        cancelTx!.Amount.Should().Be(-150m);
        cancelTx.BalanceAfter.Should().Be(0m);
    }

    [Fact]
    public async Task GiftCardsApi_SummaryQuery_AggregatesAndIsolatesByTenant()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateInMemoryDbContext(dbName);

        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        db.GiftCards.Add(new GiftCard
        {
            Id = Guid.NewGuid(),
            TenantId = tenantA,
            IssuedBranchId = branchId,
            Code = "CARDTENANTA1",
            OriginalBalance = 100m,
            AvailableBalance = 100m,
            Status = "ACTIVE"
        });

        db.GiftCards.Add(new GiftCard
        {
            Id = Guid.NewGuid(),
            TenantId = tenantB,
            IssuedBranchId = branchId,
            Code = "CARDTENANTB1",
            OriginalBalance = 500m,
            AvailableBalance = 500m,
            Status = "ACTIVE"
        });

        await db.SaveChangesAsync();

        var queriesHandler = new GiftCardQueriesHandler(db);

        // Act
        var summaryA = await queriesHandler.Handle(new GetGiftCardsSummaryQuery(tenantA, null, "ALL", null), CancellationToken.None);

        // Assert
        summaryA.ActiveGiftCardsCount.Should().Be(1);
        summaryA.TotalAvailableBalance.Should().Be(100m);
        summaryA.Items.Should().HaveCount(1);
        summaryA.Items[0].MaskedCode.Should().Be("********NTA1");
    }
}
