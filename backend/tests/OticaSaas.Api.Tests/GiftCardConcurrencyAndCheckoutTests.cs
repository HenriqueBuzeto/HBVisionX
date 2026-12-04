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
using Moq;
using OticaSaas.Api.Controllers;
using OticaSaas.Api.Security.Scopes;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Application.Modules.GiftCards.Commands;
using OticaSaas.Application.Modules.GiftCards.Handlers;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class GiftCardConcurrencyAndCheckoutTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public GiftCardConcurrencyAndCheckoutTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    private async Task<(Guid tenantId, Guid branchId, Guid userId)> SetupBaseData(AppDbContext db)
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        await PostgresTestBase.SeedRequiredRelationsAsync(db, tenantId, branchId);
        
        db.Users.Add(new User
        {
            Id = userId,
            TenantId = tenantId,
            Email = $"dev_{Guid.NewGuid():N}@test.com",
            Name = "Dev Operador",
            PrimaryBranchId = branchId,
            Status = "active"
        });
        await db.SaveChangesAsync();

        return (tenantId, branchId, userId);
    }

    private ClaimsPrincipal CreateClaimsPrincipal(Guid tenantId, Guid userId)
    {
        var claims = new List<Claim>
        {
            new("tenant_id", tenantId.ToString()),
            new("sub", userId.ToString()),
            new(ClaimTypes.NameIdentifier, userId.ToString())
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
    }

    // Cenário 1 — Emissão sem lastro: rejeição, sem Gift Card ativo e sem crédito criado
    [Fact]
    public async Task Scenario1_IssueGiftCard_WithoutPaidSale_ThrowsValidationException_NoCardCreated()
    {
        using var db = _fixture.CreateContext();
        var (tenantId, branchId, userId) = await SetupBaseData(db);

        var handler = new IssueGiftCardCommandHandler(db);
        var cmd = new IssueGiftCardCommand
        {
            TenantId = tenantId,
            IssuedBranchId = branchId,
            Amount = 150m,
            OriginType = "PAID_SALE",
            OriginReferenceId = null, // Sem venda de origem
            Justification = "Tentativa sem venda faturada",
            IdempotencyKey = $"ISSUE_FAIL_{Guid.NewGuid()}"
        };

        Func<Task> act = async () => await handler.Handle(cmd, CancellationToken.None);
        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*exigem OriginReferenceId apontando para a venda faturada*");

        using var readDb = _fixture.CreateContext();
        var cardCount = await readDb.GiftCards.CountAsync(g => g.TenantId == tenantId);
        cardCount.Should().Be(0);
    }

    // Cenário 1.1 — Emissão com venda faturada válida: sucesso e vínculo no razão
    [Fact]
    public async Task Scenario1_1_IssueGiftCard_WithValidPaidSale_SucceedsAndLinksOrigin()
    {
        using var db = _fixture.CreateContext();
        var (tenantId, branchId, userId) = await SetupBaseData(db);

        var saleId = Guid.NewGuid();
        var cashSessionId = Guid.NewGuid();
        db.CashSessions.Add(new CashSession { Id = cashSessionId, TenantId = tenantId, BranchId = branchId, Status = "open", OpenedAt = DateTimeOffset.UtcNow, OpenedBy = userId });
        
        var sale = new Sale
        {
            Id = saleId,
            TenantId = tenantId,
            BranchId = branchId,
            Status = "completed",
            SaleNumber = "VND-PAID-001",
            CashSessionId = cashSessionId,
            SubtotalAmount = 200m,
            TotalAmount = 200m,
            SoldAt = DateTimeOffset.UtcNow,
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.Sales.Add(sale);
        db.SalePayments.Add(new SalePayment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleId = saleId,
            BranchId = branchId,
            CashSessionId = cashSessionId,
            Method = "pix",
            Amount = 200m,
            PaidAt = DateTimeOffset.UtcNow,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId
        });
        await db.SaveChangesAsync();

        var handler = new IssueGiftCardCommandHandler(db);
        var cmd = new IssueGiftCardCommand
        {
            TenantId = tenantId,
            IssuedBranchId = branchId,
            Amount = 150m,
            OriginType = "PAID_SALE",
            OriginReferenceId = saleId,
            Justification = "Venda de cartão balcão",
            IdempotencyKey = $"ISSUE_SUCCESS_{Guid.NewGuid()}"
        };

        var cardId = await handler.Handle(cmd, CancellationToken.None);
        cardId.Should().NotBeEmpty();

        using var readDb = _fixture.CreateContext();
        var card = await readDb.GiftCards.FindAsync(cardId);
        card.Should().NotBeNull();
        card!.AvailableBalance.Should().Be(150m);
        card.Status.Should().Be("ACTIVE");

        var tx = await readDb.GiftCardTransactions.FirstOrDefaultAsync(t => t.GiftCardId == cardId);
        tx.Should().NotBeNull();
        tx!.SaleId.Should().Be(saleId);
        tx.TransactionType.Should().Be("ISSUE");
    }

    // Cenário 2 — Falha no segundo Gift Card: venda em rascunho com dois Gift Cards, o segundo falha, rollback atômico
    [Fact]
    public async Task Scenario2_SetPayments_AtomicRollback_WhenSecondGiftCardFails()
    {
        using var db = _fixture.CreateContext();
        var (tenantId, branchId, userId) = await SetupBaseData(db);

        var saleId = Guid.NewGuid();
        var cashSessionId = Guid.NewGuid();
        db.CashSessions.Add(new CashSession { Id = cashSessionId, TenantId = tenantId, BranchId = branchId, Status = "open", OpenedAt = DateTimeOffset.UtcNow, OpenedBy = userId });
        db.Sales.Add(new Sale { Id = saleId, TenantId = tenantId, BranchId = branchId, Status = "draft", CashSessionId = cashSessionId, SubtotalAmount = 150m, TotalAmount = 150m });

        // GC 1: R$ 100 de saldo
        var gc1Id = Guid.NewGuid();
        var gc1Code = "GC-CARD1-" + Guid.NewGuid().ToString("N").Substring(0, 5);
        db.GiftCards.Add(new GiftCard { Id = gc1Id, TenantId = tenantId, IssuedBranchId = branchId, Code = gc1Code, OriginalBalance = 100m, AvailableBalance = 100m, Status = "ACTIVE", Version = 1 });

        // GC 2: Apenas R$ 20 de saldo (vamos tentar resgatar R$ 50 -> deve falhar)
        var gc2Id = Guid.NewGuid();
        var gc2Code = "GC-CARD2-" + Guid.NewGuid().ToString("N").Substring(0, 5);
        db.GiftCards.Add(new GiftCard { Id = gc2Id, TenantId = tenantId, IssuedBranchId = branchId, Code = gc2Code, OriginalBalance = 20m, AvailableBalance = 20m, Status = "ACTIVE", Version = 1 });
        await db.SaveChangesAsync();

        var mediatorMock = new Mock<ISender>();
        // Simular o mediator chamando os handlers reais usando o contexto
        var redeemHandler = new RedeemGiftCardCommandHandler(db);
        var reverseHandler = new ReverseGiftCardCommandHandler(db);
        mediatorMock.Setup(m => m.Send(It.IsAny<RedeemGiftCardCommand>(), It.IsAny<CancellationToken>()))
            .Returns<IRequest<MediatR.Unit>, CancellationToken>((req, ct) => redeemHandler.Handle((RedeemGiftCardCommand)req, ct));
        mediatorMock.Setup(m => m.Send(It.IsAny<ReverseGiftCardCommand>(), It.IsAny<CancellationToken>()))
            .Returns<IRequest<MediatR.Unit>, CancellationToken>((req, ct) => reverseHandler.Handle((ReverseGiftCardCommand)req, ct));

        var branchAccessMock = new Mock<IBranchAccessService>();
        branchAccessMock.Setup(b => b.IsBranchAllowedAsync(tenantId, userId, branchId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var controller = new SalesController(db, mediatorMock.Object, branchAccessMock.Object);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = CreateClaimsPrincipal(tenantId, userId)
            }
        };

        var payload = new SetSalePaymentsRequest(new List<AddSalePaymentRequest>
        {
            new(cashSessionId, "gift_card", 100m, gc1Code, "Primeiro vale"),
            new(cashSessionId, "gift_card", 50m, gc2Code, "Segundo vale (saldo insuficiente)")
        });

        // Act
        var res = await controller.SetPayments(saleId, payload, CancellationToken.None);

        // Assert: Deve retornar BadRequest
        res.Should().BeOfType<BadRequestObjectResult>();

        // Verificar rollback atômico no PostgreSQL: GC 1 deve continuar com 100 e nenhum pagamento salvo
        using var verifyDb = _fixture.CreateContext();
        var card1 = await verifyDb.GiftCards.FindAsync(gc1Id);
        card1!.AvailableBalance.Should().Be(100m); // NÃO foi consumido

        var card2 = await verifyDb.GiftCards.FindAsync(gc2Id);
        card2!.AvailableBalance.Should().Be(20m);

        var paymentsCount = await verifyDb.SalePayments.CountAsync(p => p.SaleId == saleId);
        paymentsCount.Should().Be(0); // Nenhuma gravação parcial
    }

    // Cenário 3 — Reenvio da mesma requisição: uma única configuração financeira efetiva e nenhuma duplicidade no ledger
    [Fact]
    public async Task Scenario3_SetPayments_IdempotentRetry_DoesNotDuplicateRedeem()
    {
        using var db = _fixture.CreateContext();
        var (tenantId, branchId, userId) = await SetupBaseData(db);

        var saleId = Guid.NewGuid();
        var cashSessionId = Guid.NewGuid();
        db.CashSessions.Add(new CashSession { Id = cashSessionId, TenantId = tenantId, BranchId = branchId, Status = "open", OpenedAt = DateTimeOffset.UtcNow, OpenedBy = userId });
        db.Sales.Add(new Sale { Id = saleId, TenantId = tenantId, BranchId = branchId, Status = "draft", CashSessionId = cashSessionId, SubtotalAmount = 60m, TotalAmount = 60m });

        var gcId = Guid.NewGuid();
        var gcCode = "GC-IDEM-" + Guid.NewGuid().ToString("N").Substring(0, 5);
        db.GiftCards.Add(new GiftCard { Id = gcId, TenantId = tenantId, IssuedBranchId = branchId, Code = gcCode, OriginalBalance = 100m, AvailableBalance = 100m, Status = "ACTIVE", Version = 1 });
        await db.SaveChangesAsync();

        var mediatorMock = new Mock<ISender>();
        var redeemHandler = new RedeemGiftCardCommandHandler(db);
        var reverseHandler = new ReverseGiftCardCommandHandler(db);
        mediatorMock.Setup(m => m.Send(It.IsAny<RedeemGiftCardCommand>(), It.IsAny<CancellationToken>()))
            .Returns<IRequest<MediatR.Unit>, CancellationToken>((req, ct) => redeemHandler.Handle((RedeemGiftCardCommand)req, ct));
        mediatorMock.Setup(m => m.Send(It.IsAny<ReverseGiftCardCommand>(), It.IsAny<CancellationToken>()))
            .Returns<IRequest<MediatR.Unit>, CancellationToken>((req, ct) => reverseHandler.Handle((ReverseGiftCardCommand)req, ct));

        var branchAccessMock = new Mock<IBranchAccessService>();
        branchAccessMock.Setup(b => b.IsBranchAllowedAsync(tenantId, userId, branchId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var controller = new SalesController(db, mediatorMock.Object, branchAccessMock.Object);
        var httpContext = new DefaultHttpContext { User = CreateClaimsPrincipal(tenantId, userId) };
        httpContext.Request.Headers["Idempotency-Key"] = "IDEM_CHECKOUT_CALL_1";
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        var payload = new SetSalePaymentsRequest(new List<AddSalePaymentRequest>
        {
            new(cashSessionId, "gift_card", 60m, gcCode, "Resgate 60")
        });

        // Chamada 1
        var res1 = await controller.SetPayments(saleId, payload, CancellationToken.None);
        if (res1 is ObjectResult objRes && objRes.StatusCode != 200)
        {
            throw new Exception($"SetPayments failed with status {objRes.StatusCode}: {System.Text.Json.JsonSerializer.Serialize(objRes.Value)}");
        }
        res1.Should().BeOfType<OkObjectResult>();

        // Chamada 2 com a mesma Idempotency-Key
        var res2 = await controller.SetPayments(saleId, payload, CancellationToken.None);
        res2.Should().BeOfType<OkObjectResult>();

        // Verificar no banco: saldo final = 40 (100 - 60), apenas 1 transação de resgate
        using var verifyDb = _fixture.CreateContext();
        var card = await verifyDb.GiftCards.FindAsync(gcId);
        card!.AvailableBalance.Should().Be(40m);

        var redeemTxCount = await verifyDb.GiftCardTransactions
            .CountAsync(t => t.GiftCardId == gcId && t.TransactionType == "REDEEM");
        redeemTxCount.Should().Be(1);
    }

    // Cenário 4 — Alteração de pagamentos: substitui composição por outra, reverte resgate anterior sem perder saldo
    [Fact]
    public async Task Scenario4_SetPayments_ChangePaymentComposition_ReversesPreviousGiftCard_Cleanly()
    {
        using var db = _fixture.CreateContext();
        var (tenantId, branchId, userId) = await SetupBaseData(db);

        var saleId = Guid.NewGuid();
        var cashSessionId = Guid.NewGuid();
        db.CashSessions.Add(new CashSession { Id = cashSessionId, TenantId = tenantId, BranchId = branchId, Status = "open", OpenedAt = DateTimeOffset.UtcNow, OpenedBy = userId });
        db.Sales.Add(new Sale { Id = saleId, TenantId = tenantId, BranchId = branchId, Status = "draft", CashSessionId = cashSessionId, SubtotalAmount = 50m, TotalAmount = 50m });

        var gcId = Guid.NewGuid();
        var gcCode = "GC-CHANGE-" + Guid.NewGuid().ToString("N").Substring(0, 5);
        db.GiftCards.Add(new GiftCard { Id = gcId, TenantId = tenantId, IssuedBranchId = branchId, Code = gcCode, OriginalBalance = 50m, AvailableBalance = 50m, Status = "ACTIVE", Version = 1 });
        await db.SaveChangesAsync();

        var mediatorMock = new Mock<ISender>();
        var redeemHandler = new RedeemGiftCardCommandHandler(db);
        var reverseHandler = new ReverseGiftCardCommandHandler(db);
        mediatorMock.Setup(m => m.Send(It.IsAny<RedeemGiftCardCommand>(), It.IsAny<CancellationToken>()))
            .Returns<IRequest<MediatR.Unit>, CancellationToken>((req, ct) => redeemHandler.Handle((RedeemGiftCardCommand)req, ct));
        mediatorMock.Setup(m => m.Send(It.IsAny<ReverseGiftCardCommand>(), It.IsAny<CancellationToken>()))
            .Returns<IRequest<MediatR.Unit>, CancellationToken>((req, ct) => reverseHandler.Handle((ReverseGiftCardCommand)req, ct));

        var branchAccessMock = new Mock<IBranchAccessService>();
        branchAccessMock.Setup(b => b.IsBranchAllowedAsync(tenantId, userId, branchId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var controller = new SalesController(db, mediatorMock.Object, branchAccessMock.Object);
        var httpContext = new DefaultHttpContext { User = CreateClaimsPrincipal(tenantId, userId) };
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        // 1ª composição: Pagamento total com GiftCard de 50
        var payload1 = new SetSalePaymentsRequest(new List<AddSalePaymentRequest>
        {
            new(cashSessionId, "gift_card", 50m, gcCode, "Pagamento com vale")
        });
        await controller.SetPayments(saleId, payload1, CancellationToken.None);

        using (var chk1 = _fixture.CreateContext())
        {
            var c1 = await chk1.GiftCards.FindAsync(gcId);
            c1!.AvailableBalance.Should().Be(0m);
            c1.Status.Should().Be("DEPLETED");
        }

        // 2ª composição: Cliente mudou de ideia, vai pagar em PIX!
        var payload2 = new SetSalePaymentsRequest(new List<AddSalePaymentRequest>
        {
            new(cashSessionId, "pix", 50m, null, "Pagamento em PIX substituto")
        });
        await controller.SetPayments(saleId, payload2, CancellationToken.None);

        // Saldo do Gift Card deve ter sido estornado e reativado
        using (var chk2 = _fixture.CreateContext())
        {
            var c2 = await chk2.GiftCards.FindAsync(gcId);
            c2!.AvailableBalance.Should().Be(50m);
            c2.Status.Should().Be("ACTIVE");

            var payments = await chk2.SalePayments.Where(p => p.SaleId == saleId).ToListAsync();
            payments.Should().HaveCount(1);
            payments[0].Method.Should().Be("pix");
        }
    }

    // Cenário 5 — Concorrência OCC: duas requisições simultâneas tentando resgatar o mesmo saldo
    [Fact]
    public async Task Scenario5_OCC_ConcurrentRedeems_PreventsDoubleSpending()
    {
        using var db = _fixture.CreateContext();
        var (tenantId, branchId, userId) = await SetupBaseData(db);

        var gcId = Guid.NewGuid();
        var gcCode = "GC-CONC-" + Guid.NewGuid().ToString("N").Substring(0, 5);
        db.GiftCards.Add(new GiftCard
        {
            Id = gcId,
            TenantId = tenantId,
            IssuedBranchId = branchId,
            Code = gcCode,
            OriginalBalance = 100m,
            AvailableBalance = 100m,
            Status = "ACTIVE",
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        using var db1 = _fixture.CreateContext();
        using var db2 = _fixture.CreateContext();

        var card1 = await db1.GiftCards.FindAsync(gcId);
        var card2 = await db2.GiftCards.FindAsync(gcId);

        card1!.AvailableBalance -= 60m;
        card1.Version = 2;
        await db1.SaveChangesAsync();

        card2!.AvailableBalance -= 60m; // Conflito: versão esperada era 1 mas no banco já é 2
        card2.Version = 2;

        Func<Task> act = async () => await db2.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    // Cenário 6 — Cancelamento com saldo: BLOQUEIO preserva saldo; CANCEL definitivo sem liquidação é rejeitado
    [Fact]
    public async Task Scenario6_CancelGiftCard_BlockPreservesBalance_CancelWithoutSettlementThrows()
    {
        using var db = _fixture.CreateContext();
        var (tenantId, branchId, userId) = await SetupBaseData(db);

        var gcId = Guid.NewGuid();
        var gcCode = "GC-POLICY-" + Guid.NewGuid().ToString("N").Substring(0, 5);
        db.GiftCards.Add(new GiftCard
        {
            Id = gcId,
            TenantId = tenantId,
            IssuedBranchId = branchId,
            Code = gcCode,
            OriginalBalance = 200m,
            AvailableBalance = 150m,
            Status = "ACTIVE",
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        var cancelHandler = new CancelGiftCardCommandHandler(db);

        // 1. Bloqueio preventivo (perda física): preserva crédito legítimo
        var blockCmd = new CancelGiftCardCommand
        {
            TenantId = tenantId,
            GiftCardId = gcId,
            ActionType = "BLOCK",
            Reason = "Cliente informou perda do cartão plástico",
            IdempotencyKey = $"BLOCK_{Guid.NewGuid()}"
        };
        await cancelHandler.Handle(blockCmd, CancellationToken.None);

        using (var readDb = _fixture.CreateContext())
        {
            var card = await readDb.GiftCards.FindAsync(gcId);
            card!.Status.Should().Be("BLOCKED");
            card.AvailableBalance.Should().Be(150m); // SALDO PRESERVADO!
        }

        // 2. Tentativa de cancelamento definitivo sem modalidade formal de liquidação financeira -> REJEITADA
        var cancelFailCmd = new CancelGiftCardCommand
        {
            TenantId = tenantId,
            GiftCardId = gcId,
            ActionType = "CANCEL",
            SettlementMode = null, // Faltando comprovação
            Reason = "Cancelamento arbitrário",
            IdempotencyKey = $"CANCEL_FAIL_{Guid.NewGuid()}"
        };
        Func<Task> actFail = async () => await cancelHandler.Handle(cancelFailCmd, CancellationToken.None);
        await actFail.Should().ThrowAsync<ValidationException>()
            .WithMessage("*requer modalidade de liquidação financeira formal*");

        // 3. Cancelamento definitivo com modalidade formal comprovada -> APROVADO
        var cancelSuccessCmd = new CancelGiftCardCommand
        {
            TenantId = tenantId,
            GiftCardId = gcId,
            ActionType = "CANCEL",
            SettlementMode = "REFUND_CASH",
            Reason = "Reembolso em dinheiro efetuado no caixa",
            IdempotencyKey = $"CANCEL_OK_{Guid.NewGuid()}"
        };
        await cancelHandler.Handle(cancelSuccessCmd, CancellationToken.None);

        using (var readDb = _fixture.CreateContext())
        {
            var card = await readDb.GiftCards.FindAsync(gcId);
            card!.Status.Should().Be("CANCELLED");
            card.AvailableBalance.Should().Be(0m);
        }
    }

    // Cenário 7 — Segurança e isolamento de filial
    [Fact]
    public async Task Scenario7_SetPayments_UnauthorizedBranch_ReturnsForbidden()
    {
        using var db = _fixture.CreateContext();
        var (tenantId, branchId, userId) = await SetupBaseData(db);

        var unauthorizedBranchId = Guid.NewGuid();
        await PostgresTestBase.SeedRequiredRelationsAsync(db, tenantId, unauthorizedBranchId);

        var saleId = Guid.NewGuid();
        db.Sales.Add(new Sale { Id = saleId, TenantId = tenantId, BranchId = unauthorizedBranchId, Status = "draft" });
        await db.SaveChangesAsync();

        var branchAccessMock = new Mock<IBranchAccessService>();
        branchAccessMock.Setup(b => b.IsBranchAllowedAsync(tenantId, userId, unauthorizedBranchId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false); // Operador não tem permissão nesta filial!

        var controller = new SalesController(db, new Mock<ISender>().Object, branchAccessMock.Object);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateClaimsPrincipal(tenantId, userId) }
        };

        var payload = new SetSalePaymentsRequest(new List<AddSalePaymentRequest>
        {
            new(null, "cash", 50m, null, null)
        });

        var res = await controller.SetPayments(saleId, payload, CancellationToken.None);
        res.Should().BeOfType<ObjectResult>()
            .Which.StatusCode.Should().Be(403);
    }

    // Cenário 8 — Imutabilidade do Razão Transacional
    [Fact]
    public async Task Scenario8_GiftCardLedger_DirectModificationOrDeletion_BlockedByAppDbContext()
    {
        using var db = _fixture.CreateContext();
        var (tenantId, branchId, userId) = await SetupBaseData(db);

        var gcId = Guid.NewGuid();
        db.GiftCards.Add(new GiftCard
        {
            Id = gcId,
            TenantId = tenantId,
            IssuedBranchId = branchId,
            Code = "GC-LEDGER-" + Guid.NewGuid().ToString("N")[..6],
            OriginalBalance = 100m,
            AvailableBalance = 100m,
            Status = "ACTIVE",
            Version = 1
        });
        await db.SaveChangesAsync();

        var tx = new GiftCardTransaction
        {
            Id = Guid.NewGuid(),
            GiftCardId = gcId,
            TenantId = tenantId,
            BranchId = branchId,
            TransactionType = "ISSUE",
            Amount = 100m,
            BalanceAfter = 100m,
            Reason = "Lançamento inicial",
            IdempotencyKey = $"IMMUTABLE_TEST_{Guid.NewGuid()}",
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.GiftCardTransactions.Add(tx);
        await db.SaveChangesAsync();

        // Tentar editar a transação diretamente
        tx.Amount = 500m;
        Func<Task> actEdit = async () => await db.SaveChangesAsync();
        await actEdit.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Razão imutável*");

        // Tentar deletar a transação diretamente
        using var db2 = _fixture.CreateContext();
        var tx2 = await db2.GiftCardTransactions.FindAsync(tx.Id);
        db2.GiftCardTransactions.Remove(tx2!);
        Func<Task> actDelete = async () => await db2.SaveChangesAsync();
        await actDelete.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Razão imutável*");
    }
}
