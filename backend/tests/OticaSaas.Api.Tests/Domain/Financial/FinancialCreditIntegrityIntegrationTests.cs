using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OticaSaas.Api.Controllers;
using OticaSaas.Api.Services;
using OticaSaas.Application.Modules.Sales.DTOs;
using OticaSaas.Application.Services.Credit;
using OticaSaas.Application.Services.Credit.Dtos;
using OticaSaas.Domain.Common;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Domain.Services;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Infrastructure.Services.OS;
using Xunit;

namespace OticaSaas.Api.Tests.Domain.Financial;

public class FinancialCreditIntegrityIntegrationTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public FinancialCreditIntegrityIntegrationTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    private AppDbContext CreateContext()
    {
        return _fixture.CreateContext();
    }

    private CustomerCreditEngineService CreateCreditEngine(AppDbContext ctx)
    {
        return new CustomerCreditEngineService(
            ctx,
            NullLogger<CustomerCreditEngineService>.Instance
        );
    }

    private FinancialController CreateFinancialController(AppDbContext ctx, IIdempotencyService? idempotency = null)
    {
        var idemp = idempotency ?? new Mock<IIdempotencyService>().Object;
        var creditEngine = CreateCreditEngine(ctx);
        return new FinancialController(ctx, idemp, creditEngine);
    }

    private async Task<(Guid tenantId, Guid branchA, Guid branchB, Guid customerId, Guid userId)> SeedCustomerAndBranchesAsync(AppDbContext ctx, decimal approvedLimit = 1000m)
    {
        var tenantId = Guid.NewGuid();
        var branchA = Guid.NewGuid();
        var branchB = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(ctx, tenantId, branchA);
        await PostgresTestBase.SeedRequiredRelationsAsync(ctx, tenantId, branchB);

        var cust = new Customer
        {
            Id = customerId,
            TenantId = tenantId,
            OriginBranchId = branchA,
            Name = "Cliente Teste Credito Enterprise",
            Cpf = "12345678901",
            Email = $"cliente_{Guid.NewGuid():N}@teste.com",
            Phone = "11999999999",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        ctx.Customers.Add(cust);

        var profile = new CustomerCreditProfile
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            ApprovedCreditLimit = approvedLimit,
            CachedCurrentExposure = 0m,
            CachedReservedExposure = 0m,
            Score = 700,
            ModelVersion = "v1.0",
            RiskClass = CreditRiskClass.LOW,
            Status = CreditStatus.ACTIVE,
            Version = Guid.NewGuid().ToByteArray(),
            CreatedAt = DateTime.UtcNow
        };
        ctx.CustomerCreditProfiles.Add(profile);

        await ctx.SaveChangesAsync();
        return (tenantId, branchA, branchB, customerId, userId);
    }

    [Fact]
    public async Task Test01_FullPayment_FreesCreditExposureImmediately()
    {
        // Cenário: Cliente com limite de 1000, possui parcela de 400 em aberto. Exposição = 400, Disponível = 600.
        // Ao realizar pagamento integral (400), a exposição cai para 0 e o disponível vai para 1000.
        await using var ctx = CreateContext();
        var (tenantId, branchA, _, customerId, userId) = await SeedCustomerAndBranchesAsync(ctx, 1000m);
        var creditEngine = CreateCreditEngine(ctx);

        var receivable = new FinancialReceivable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchA,
            CustomerId = customerId,
            Amount = 400m,
            OriginalAmount = 400m,
            PaidAmount = 0m,
            Status = "OPEN",
            Source = "sale",
            IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
            ReceivableNumber = "REC-001",
            Description = "Parcela Crediário 1/1",
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = userId
        };
        ctx.FinancialReceivables.Add(receivable);
        await ctx.SaveChangesAsync();

        // Recompõe exposição inicial
        var (initialExp, _) = await creditEngine.RebuildExposureAsync(tenantId, customerId);
        initialExp.Should().Be(400m);

        // Registrar pagamento integral
        var payment = new FinancialReceivablePayment(
            tenantId,
            branchA,
            receivable.Id,
            amount: 400m,
            discountAmount: 0m,
            interestAmount: 0m,
            penaltyAmount: 0m,
            paidAt: DateTimeOffset.UtcNow,
            paymentMethod: "dinheiro",
            userId: userId
        );
        receivable.RegisterPayment(payment);
        await ctx.SaveChangesAsync();

        // Recompõe exposição após pagamento
        var (afterExp, _) = await creditEngine.RebuildExposureAsync(tenantId, customerId);
        afterExp.Should().Be(0m);

        var profile = await ctx.CustomerCreditProfiles.FirstAsync(p => p.TenantId == tenantId && p.CustomerId == customerId);
        profile.CachedCurrentExposure.Should().Be(0m);
        var available = Math.Max(0m, profile.ApprovedCreditLimit - (profile.CachedCurrentExposure + profile.CachedReservedExposure));
        available.Should().Be(1000m);
        receivable.Status.Should().Be("PAID");
    }

    [Fact]
    public async Task Test02_PartialPayment_ReducesExposureOnlyByPrincipalAmortized()
    {
        // Cenário: Parcela de 500. Pagamento parcial de 200.
        // A exposição deve reduzir de 500 para 300. Limite disponível deve ser 700.
        await using var ctx = CreateContext();
        var (tenantId, branchA, _, customerId, userId) = await SeedCustomerAndBranchesAsync(ctx, 1000m);
        var creditEngine = CreateCreditEngine(ctx);

        var receivable = new FinancialReceivable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchA,
            CustomerId = customerId,
            Amount = 500m,
            OriginalAmount = 500m,
            PaidAmount = 0m,
            Status = "OPEN",
            Source = "sale",
            IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
            ReceivableNumber = "REC-002",
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = userId
        };
        ctx.FinancialReceivables.Add(receivable);
        await ctx.SaveChangesAsync();

        await creditEngine.RebuildExposureAsync(tenantId, customerId);

        var payment = new FinancialReceivablePayment(
            tenantId,
            branchA,
            receivable.Id,
            amount: 200m,
            discountAmount: 0m,
            interestAmount: 0m,
            penaltyAmount: 0m,
            paidAt: DateTimeOffset.UtcNow,
            paymentMethod: "pix",
            userId: userId
        );
        receivable.RegisterPayment(payment);
        await ctx.SaveChangesAsync();

        var (afterExp, _) = await creditEngine.RebuildExposureAsync(tenantId, customerId);
        afterExp.Should().Be(300m);
        receivable.Status.Should().Be("PARTIALLY_PAID");

        var profile = await ctx.CustomerCreditProfiles.FirstAsync(p => p.TenantId == tenantId && p.CustomerId == customerId);
        profile.CachedCurrentExposure.Should().Be(300m);
        (profile.ApprovedCreditLimit - profile.CachedCurrentExposure).Should().Be(700m);
    }

    [Fact]
    public async Task Test03_PaymentWithInterestAndPenalty_DoesNotFreeCreditBeyondPrincipal()
    {
        // Cenário: Parcela de 200 vencida. Cliente paga 230 (200 de principal + 20 de juros + 10 de multa).
        // A amortização do principal é de 200. Limite liberado não pode ser 230, mas exatamente 200.
        await using var ctx = CreateContext();
        var (tenantId, branchA, _, customerId, userId) = await SeedCustomerAndBranchesAsync(ctx, 1000m);
        var creditEngine = CreateCreditEngine(ctx);

        var receivable = new FinancialReceivable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchA,
            CustomerId = customerId,
            Amount = 200m,
            OriginalAmount = 200m,
            PaidAmount = 0m,
            Status = "OPEN",
            Source = "sale",
            IssueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-40)),
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-10)),
            ReceivableNumber = "REC-003",
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = userId
        };
        ctx.FinancialReceivables.Add(receivable);
        await ctx.SaveChangesAsync();

        await creditEngine.RebuildExposureAsync(tenantId, customerId);

        var payment = new FinancialReceivablePayment(
            tenantId,
            branchA,
            receivable.Id,
            amount: 230m,
            discountAmount: 0m,
            interestAmount: 20m,
            penaltyAmount: 10m,
            paidAt: DateTimeOffset.UtcNow,
            paymentMethod: "dinheiro",
            userId: userId
        );
        receivable.RegisterPayment(payment);
        await ctx.SaveChangesAsync();

        var (afterExp, _) = await creditEngine.RebuildExposureAsync(tenantId, customerId);
        afterExp.Should().Be(0m); // Dívida liquidada
        receivable.Status.Should().Be("PAID");

        var profile = await ctx.CustomerCreditProfiles.FirstAsync(p => p.TenantId == tenantId && p.CustomerId == customerId);
        profile.CachedCurrentExposure.Should().Be(0m);
        profile.ApprovedCreditLimit.Should().Be(1000m); // Não expandiu limite para 1030
    }

    [Fact]
    public async Task Test04_Reversal_RestoresCreditExposureImmediately()
    {
        // Cenário: Parcela de 300 paga é estornada. Exposição deve voltar imediatamente para 300.
        await using var ctx = CreateContext();
        var (tenantId, branchA, _, customerId, userId) = await SeedCustomerAndBranchesAsync(ctx, 1000m);
        var creditEngine = CreateCreditEngine(ctx);

        var receivable = new FinancialReceivable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchA,
            CustomerId = customerId,
            Amount = 300m,
            OriginalAmount = 300m,
            PaidAmount = 0m,
            Status = "OPEN",
            Source = "sale",
            IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
            ReceivableNumber = "REC-004",
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = userId
        };
        ctx.FinancialReceivables.Add(receivable);
        await ctx.SaveChangesAsync();

        var payment = new FinancialReceivablePayment(
            tenantId,
            branchA,
            receivable.Id,
            amount: 300m,
            discountAmount: 0m,
            interestAmount: 0m,
            penaltyAmount: 0m,
            paidAt: DateTimeOffset.UtcNow,
            paymentMethod: "pix",
            userId: userId
        );
        receivable.RegisterPayment(payment);
        await ctx.SaveChangesAsync();

        await creditEngine.RebuildExposureAsync(tenantId, customerId);
        receivable.Status.Should().Be("PAID");

        // Estorno
        var reversal = new FinancialReceivablePaymentReversal(
            tenantId,
            branchA,
            receivable.Id,
            payment.Id,
            revertedAmount: 300m,
            revertedAt: DateTimeOffset.UtcNow,
            userId: userId,
            reason: "Comprovante Pix falso detectado pela conciliação bancária"
        );
        receivable.RegisterReversal(reversal);
        await ctx.SaveChangesAsync();

        var (afterReversalExp, _) = await creditEngine.RebuildExposureAsync(tenantId, customerId);
        afterReversalExp.Should().Be(300m);
        receivable.Status.Should().Be("OPEN");

        var profile = await ctx.CustomerCreditProfiles.FirstAsync(p => p.TenantId == tenantId && p.CustomerId == customerId);
        profile.CachedCurrentExposure.Should().Be(300m);
        (profile.ApprovedCreditLimit - profile.CachedCurrentExposure).Should().Be(700m);
    }

    [Fact]
    public async Task Test05_ConcurrentReservationsAcrossTwoBranches_NeverExceedsCreditLimit()
    {
        // Critério Central do Gate 07:
        // Cliente tem limite disponível de R$ 300,00 (Approved = 1000, Dívida = 700).
        // Filial A tenta reservar R$ 200,00.
        // Filial B tenta reservar R$ 200,00 simultaneamente.
        // Resultado exigido: Exatamente UMA filial tem sucesso. A outra falha com Insufficient credit.
        // Nunca podem ser aprovados R$ 400,00 quando o disponível é R$ 300,00!
        await using var seedCtx = CreateContext();
        var (tenantId, branchA, branchB, customerId, _) = await SeedCustomerAndBranchesAsync(seedCtx, 1000m);

        // Cria uma dívida inicial de 700
        var initialReceivable = new FinancialReceivable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchA,
            CustomerId = customerId,
            Amount = 700m,
            OriginalAmount = 700m,
            PaidAmount = 0m,
            Status = "OPEN",
            Source = "sale",
            IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
            ReceivableNumber = "REC-INIT",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        seedCtx.FinancialReceivables.Add(initialReceivable);
        await seedCtx.SaveChangesAsync();

        var seedEngine = CreateCreditEngine(seedCtx);
        var (initCurrent, initReserved) = await seedEngine.RebuildExposureAsync(tenantId, customerId);
        initCurrent.Should().Be(700m);
        initReserved.Should().Be(0m);

        // Duas conexões e dois DbContexts independentes simulando Filial A e Filial B
        await using var ctxA = CreateContext();
        await using var ctxB = CreateContext();

        var engineA = CreateCreditEngine(ctxA);
        var engineB = CreateCreditEngine(ctxB);

        var reqA = new CreditReservationRequestDto(
            TenantId: tenantId,
            CustomerId: customerId,
            BranchId: branchA,
            SaleDraftId: $"DRAFT-BRANCH-A-{Guid.NewGuid():N}",
            Amount: 200m,
            IdempotencyKey: $"IDEMP-A-{Guid.NewGuid():N}",
            ExpirationMinutes: 15
        );

        var reqB = new CreditReservationRequestDto(
            TenantId: tenantId,
            CustomerId: customerId,
            BranchId: branchB,
            SaleDraftId: $"DRAFT-BRANCH-B-{Guid.NewGuid():N}",
            Amount: 200m,
            IdempotencyKey: $"IDEMP-B-{Guid.NewGuid():N}",
            ExpirationMinutes: 15
        );

        // Disparo concorrente
        var barrier = new Barrier(2);

        var taskA = Task.Run(async () =>
        {
            barrier.SignalAndWait();
            try
            {
                return (Success: true, Result: await engineA.CreateReservationAsync(reqA), Error: (string?)null);
            }
            catch (Exception ex)
            {
                return (Success: false, Result: (CreditReservationResultDto?)null, Error: ex.Message);
            }
        });

        var taskB = Task.Run(async () =>
        {
            barrier.SignalAndWait();
            try
            {
                return (Success: true, Result: await engineB.CreateReservationAsync(reqB), Error: (string?)null);
            }
            catch (Exception ex)
            {
                return (Success: false, Result: (CreditReservationResultDto?)null, Error: ex.Message);
            }
        });

        var results = await Task.WhenAll(taskA, taskB);

        var successes = results.Count(r => r.Success);
        var failures = results.Count(r => !r.Success);

        // Assertiva matemática de contenção de crédito
        successes.Should().Be(1, "exatamente uma filial deve conseguir reservar o crédito disponível");
        failures.Should().Be(1, "a outra filial deve ser rejeitada por limite insuficiente");

        var failureReason = results.First(r => !r.Success).Error;
        failureReason.Should().Contain("Insufficient credit available");

        // Verificação final no banco de dados
        await using var verifyCtx = CreateContext();
        var profile = await verifyCtx.CustomerCreditProfiles.FirstAsync(p => p.TenantId == tenantId && p.CustomerId == customerId);
        profile.CachedCurrentExposure.Should().Be(700m);
        profile.CachedReservedExposure.Should().Be(200m);

        var totalActiveReservations = await verifyCtx.CustomerCreditReservations
            .Where(r => r.TenantId == tenantId && r.CustomerId == customerId && r.Status == CreditReservationStatus.ACTIVE)
            .SumAsync(r => r.ReservedAmount);

        totalActiveReservations.Should().Be(200m, "total reservado físico não pode exceder o limite disponível de R$ 300,00");
    }

    [Fact]
    public async Task Test06_ReservationIdempotency_SameKeyReusesExistingWithoutDuplication()
    {
        // Cenário: Retry de requisição de reserva com a mesma IdempotencyKey deve retornar a existente
        await using var ctx = CreateContext();
        var (tenantId, branchA, _, customerId, _) = await SeedCustomerAndBranchesAsync(ctx, 1000m);
        var engine = CreateCreditEngine(ctx);

        var key = $"IDEMP-TEST-{Guid.NewGuid():N}";
        var req = new CreditReservationRequestDto(
            TenantId: tenantId,
            CustomerId: customerId,
            BranchId: branchA,
            SaleDraftId: "DRAFT-123",
            Amount: 150m,
            IdempotencyKey: key,
            ExpirationMinutes: 15
        );

        var first = await engine.CreateReservationAsync(req);
        first.IsReusedExisting.Should().BeFalse();
        first.ReservedAmount.Should().Be(150m);

        var second = await engine.CreateReservationAsync(req);
        second.IsReusedExisting.Should().BeTrue();
        second.ReservationId.Should().Be(first.ReservationId);

        var reservationsCount = await ctx.CustomerCreditReservations
            .CountAsync(r => r.TenantId == tenantId && r.IdempotencyKey == key);
        reservationsCount.Should().Be(1);
    }

    [Fact]
    public async Task Test07_SaleCompletion_WithCrediario_GeneratesReceivableAndUpdatesCreditExposure()
    {
        // Cenário: Finalização de venda no PDV com crediário/carnê gera FinancialReceivable em aberto,
        // não gera caixa imediato de entrada e atualiza a exposição do cliente.
        await using var ctx = CreateContext();
        var (tenantId, branchA, _, customerId, userId) = await SeedCustomerAndBranchesAsync(ctx, 1000m);

        // Setup de sessão de caixa aberta
        var cashSession = new CashSession
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchA,
            OpenedBy = userId,
            Status = "open",
            OpenedAt = DateTimeOffset.UtcNow,
            OpeningAmount = 1000m
        };
        ctx.CashSessions.Add(cashSession);

        // Produto e estoque
        var product = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Armação RayBan Teste",
            Sku = $"SKU-{Guid.NewGuid():N}"[..12],
            ProductType = "frame",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        ctx.Products.Add(product);

        var warehouseId = Guid.NewGuid();
        ctx.Warehouses.Add(new Warehouse
        {
            Id = warehouseId,
            TenantId = tenantId,
            BranchId = branchA,
            Name = "Depósito Principal",
            Type = "STANDARD",
            IsActive = true
        });

        var balance = new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchA,
            WarehouseId = warehouseId,
            ProductId = product.Id,
            PhysicalQuantity = 10,
            AverageCost = 100m,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        ctx.StockBalances.Add(balance);

        // Venda em rascunho
        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchA,
            CustomerId = customerId,
            CashSessionId = cashSession.Id,
            Status = "draft",
            SubtotalAmount = 300m,
            TotalAmount = 300m,
            Items = new List<SaleItem>
            {
                new SaleItem
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = branchA,
                    ProductId = product.Id,
                    Quantity = 1,
                    UnitPrice = 300m,
                    LineTotal = 300m,
                    Description = "Armação RayBan Teste",
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                }
            }
        };
        ctx.Sales.Add(sale);

        // Pagamento faturado a prazo (ex: boleto bancário / crediário faturado)
        var payment = new SalePayment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchA,
            CashSessionId = cashSession.Id,
            SaleId = sale.Id,
            Method = "boleto",
            Amount = 300m,
            PaidAt = DateTimeOffset.UtcNow,
            CreatedAt = DateTimeOffset.UtcNow
        };
        ctx.SalePayments.Add(payment);

        await ctx.SaveChangesAsync();

        // Completar a venda
        var discountResolver = new DiscountResolverService(ctx);
        var audit = new AuditLogService(ctx);
        var comm = new CommissionService(ctx);
        var tenantFeature = new TenantFeatureService(ctx);
        var consent = new OticaSaas.Application.Services.CustomerConsentService(ctx);
        var silence = new SilenceWindowService(ctx);
        var template = new TemplateValidationService(ctx);
        var crmAudit = new CrmAuditLogService(ctx);
        var supervisor = new CrmSupervisorAgentService(ctx);

        var crm = new CrmService(
            ctx,
            tenantFeature,
            consent,
            silence,
            template,
            crmAudit,
            supervisor
        );

        var mediatorMock = new Mock<MediatR.ISender>();
        var osNumberGenerator = new OpticalServiceOrderNumberGenerator(ctx);

        var completionService = new SaleCompletionService(
            ctx,
            discountResolver,
            audit,
            comm,
            crm,
            mediatorMock.Object,
            osNumberGenerator,
            NullLogger<SaleCompletionService>.Instance
        );

        var completed = await completionService.CompleteAsync(
            tenantId,
            userId,
            sale.Id,
            new CompleteSaleDto { IdempotencyKey = $"IDEMP-SALE-{Guid.NewGuid():N}" },
            CancellationToken.None
        );

        completed.Status.Should().Be("completed");

        // Asserção 1: FinancialReceivable gerado com status OPEN
        var receivables = await ctx.FinancialReceivables
            .Where(r => r.TenantId == tenantId && r.SaleId == sale.Id)
            .ToListAsync();

        receivables.Should().HaveCount(1);
        var rec = receivables[0];
        rec.Status.Should().Be("OPEN");
        rec.Amount.Should().Be(300m);
        rec.PaidAmount.Should().Be(0m);

        // Asserção 2: Não gerou movimentação de entrada no caixa físico
        var cashMovements = await ctx.CashMovements
            .Where(c => c.TenantId == tenantId && c.CashSessionId == cashSession.Id)
            .ToListAsync();

        cashMovements.Should().BeEmpty("venda a prazo/carnê não gera entrada imediata em espécie no caixa");

        // Asserção 3: Exposição de crédito do cliente atualizada para 300
        var profile = await ctx.CustomerCreditProfiles.FirstAsync(p => p.TenantId == tenantId && p.CustomerId == customerId);
        profile.CachedCurrentExposure.Should().Be(300m);
        var available = Math.Max(0m, profile.ApprovedCreditLimit - (profile.CachedCurrentExposure + profile.CachedReservedExposure));
        available.Should().Be(700m);
    }

    [Fact]
    public async Task Test08_ReservationConversion_ToReceivable_PreventsDoubleCounting()
    {
        // Cenário: Cliente com R$ 1.000 de limite reserva R$ 300 para venda.
        // Ao converter a reserva em recebível de R$ 300, a exposição total deve ser exatamente R$ 300 e disponível R$ 700 (NUNCA R$ 400).
        await using var ctx = CreateContext();
        var (tenantId, branchA, _, customerId, userId) = await SeedCustomerAndBranchesAsync(ctx, 1000m);
        var creditEngine = CreateCreditEngine(ctx);

        // 1. Criar reserva de R$ 300
        var reservationReq = new CreditReservationRequestDto(tenantId, customerId, branchA, 300m, "DRAFT-CONV-1", $"IDEM-CONV-{Guid.NewGuid():N}");
        var reservation = await creditEngine.CreateReservationAsync(reservationReq);
        reservation.ReservedAmount.Should().Be(300m);

        // Disponível inicial com reserva
        var (expBefore, resBefore) = await creditEngine.RebuildExposureAsync(tenantId, customerId);
        expBefore.Should().Be(0m);
        resBefore.Should().Be(300m);

        // 2. Faturar venda e criar o recebível correspondente
        var receivable = new FinancialReceivable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchA,
            CustomerId = customerId,
            Amount = 300m,
            OriginalAmount = 300m,
            PaidAmount = 0m,
            Status = "OPEN",
            IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
            ReceivableNumber = "REC-CONV-001",
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = userId
        };
        ctx.FinancialReceivables.Add(receivable);
        await ctx.SaveChangesAsync();

        // 3. Converter a reserva
        await creditEngine.ConvertReservationAsync(tenantId, reservation.ReservationId, receivable.Id);

        // 4. Verificar exposição: Recebível = 300, Reserva = 0, Disponível = 700
        var (finalExp, finalRes) = await creditEngine.RebuildExposureAsync(tenantId, customerId);
        finalExp.Should().Be(300m, "recebível faturado deve compor a exposição corrente");
        finalRes.Should().Be(0m, "reserva convertida não pode mais constar como reserva ativa");

        var profile = await ctx.CustomerCreditProfiles.FirstAsync(p => p.TenantId == tenantId && p.CustomerId == customerId);
        var availableCredit = Math.Max(0m, profile.ApprovedCreditLimit - (finalExp + finalRes));
        availableCredit.Should().Be(700m, "disponível não pode ser 400 por dupla contagem");
    }

    [Fact]
    public async Task Test09_PostCommitRecalculationFailure_RecoveryAndIdempotentRetry()
    {
        // Cenário: Baixa de recebível é persistida no PostgreSQL, mas o recálculo imediato sofre falha/crash.
        // Uma nova requisição de avaliação ou retry com mesma idempotência não duplica a baixa e reconcilia a exposição real do banco.
        await using var ctx = CreateContext();
        var (tenantId, branchA, _, customerId, userId) = await SeedCustomerAndBranchesAsync(ctx, 1000m);
        var creditEngine = CreateCreditEngine(ctx);

        var receivable = new FinancialReceivable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchA,
            CustomerId = customerId,
            Amount = 400m,
            OriginalAmount = 400m,
            PaidAmount = 0m,
            Status = "OPEN",
            IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(15)),
            ReceivableNumber = "REC-FAIL-001",
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = userId
        };
        ctx.FinancialReceivables.Add(receivable);
        await ctx.SaveChangesAsync();

        await creditEngine.RebuildExposureAsync(tenantId, customerId);

        // Passo 1: Registrar pagamento persistido no banco
        var paymentKey = $"PAY-IDEM-{Guid.NewGuid():N}";
        var payment = new FinancialReceivablePayment(
            tenantId,
            branchA,
            receivable.Id,
            amount: 400m,
            discountAmount: 0m,
            interestAmount: 0m,
            penaltyAmount: 0m,
            paidAt: DateTimeOffset.UtcNow,
            paymentMethod: "dinheiro",
            userId: userId,
            idempotencyKey: paymentKey
        );
        receivable.RegisterPayment(payment);
        await ctx.SaveChangesAsync();

        // Simulando falha do processo/servidor antes do RebuildExposureAsync
        // Notar: O cache de perfil ainda marca 400m se não foi atualizado!
        var unupdatedProfile = await ctx.CustomerCreditProfiles.FirstAsync(p => p.TenantId == tenantId && p.CustomerId == customerId);
        unupdatedProfile.CachedCurrentExposure = 400m; // Drift proposital de cache
        await ctx.SaveChangesAsync();

        // Passo 2: O motor de crédito SEMPRE consulta os recebíveis confirmados no banco (sob lock ou recomposição)
        var (actualExp, actualRes) = await creditEngine.RebuildExposureAsync(tenantId, customerId);
        actualExp.Should().Be(0m, "recomposição do banco deve ignorar cache e ler estado persistido real");

        // Passo 3: Retry da baixa com a mesma chave de idempotência é rejeitado ou idempotente (título já está quitado)
        var overpaymentAttempt = new FinancialReceivablePayment(
            tenantId,
            branchA,
            receivable.Id,
            amount: 400m,
            discountAmount: 0m,
            interestAmount: 0m,
            penaltyAmount: 0m,
            paidAt: DateTimeOffset.UtcNow,
            paymentMethod: "dinheiro",
            userId: userId,
            idempotencyKey: paymentKey
        );

        Action retryAct = () => receivable.RegisterPayment(overpaymentAttempt);
        retryAct.Should().Throw<InvalidOperationException>("título já quitado não permite segunda baixa");

        // Movimentos continuam sendo exatamente 1
        receivable.Payments.Should().HaveCount(1);
    }

    [Fact]
    public async Task Test10_ConcurrentProfileCreation_DoesNotDuplicateProfileNorViolateConstraints()
    {
        // Cenário: Cliente nunca realizou compra a prazo (não possui registro em customer_credit_profiles).
        // Duas filiais tentam criar/reservar crédito para o cliente simultaneamente.
        // A garantia com ON CONFLICT DO NOTHING deve permitir que ambos concluam e compartilhem o mesmo perfil único.
        await using var ctx = CreateContext();
        var (tenantId, branchA, branchB, customerId, _) = await SeedCustomerAndBranchesAsync(ctx, 1000m);

        // Remover perfil propositalmente para simular primeiro atendimento
        await ctx.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM customer_credit_reservations WHERE tenant_id = {tenantId} AND customer_id = {customerId};");
        await ctx.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM customer_credit_profiles WHERE tenant_id = {tenantId} AND customer_id = {customerId};");

        await using var ctxA = CreateContext();
        await using var ctxB = CreateContext();

        var engineA = CreateCreditEngine(ctxA);
        var engineB = CreateCreditEngine(ctxB);

        var barrier = new Barrier(2);

        var taskA = Task.Run(async () =>
        {
            barrier.SignalAndWait();
            return await engineA.GetOrCreateProfileAsync(tenantId, customerId);
        });

        var taskB = Task.Run(async () =>
        {
            barrier.SignalAndWait();
            return await engineB.GetOrCreateProfileAsync(tenantId, customerId);
        });

        var profiles = await Task.WhenAll(taskA, taskB);

        profiles[0].Should().NotBeNull();
        profiles[1].Should().NotBeNull();
        profiles[0].CustomerId.Should().Be(customerId);
        profiles[1].CustomerId.Should().Be(customerId);

        // Verificar que existe EXATAMENTE 1 registro no PostgreSQL
        await using var verifyCtx = CreateContext();
        var allProfiles = await verifyCtx.CustomerCreditProfiles
            .Where(p => p.TenantId == tenantId && p.CustomerId == customerId)
            .ToListAsync();

        // FIN-07B-01: Perfil inicializa com approved_credit_limit = 0.00m (fail-closed)
        allProfiles.Should().HaveCount(1, "deve existir estritamente um perfil único compartilhado por cliente no tenant");
        allProfiles[0].ApprovedCreditLimit.Should().Be(0.00m, "cliente novo não deve receber limite aprovado automático sem concessão formal");
    }

    [Fact]
    public async Task Test11_NewCustomerWithoutApprovedLimit_CannotReserveCredit()
    {
        // FIN-07B-01: Cliente sem perfil tenta fazer compra a prazo sem ter limite aprovado.
        // Deve falhar com exceção de limite insuficiente (fail-closed).
        await using var ctx = CreateContext();
        var (tenantId, branchA, _, customerId, _) = await SeedCustomerAndBranchesAsync(ctx, 1000m);

        // Remover perfil propositalmente
        await ctx.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM customer_credit_reservations WHERE tenant_id = {tenantId} AND customer_id = {customerId};");
        await ctx.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM customer_credit_profiles WHERE tenant_id = {tenantId} AND customer_id = {customerId};");

        await using var ctxNew = CreateContext();
        var engine = CreateCreditEngine(ctxNew);

        var req = new CreditReservationRequestDto(
            TenantId: tenantId,
            CustomerId: customerId,
            BranchId: branchA,
            Amount: 100m,
            SaleDraftId: Guid.NewGuid().ToString(),
            IdempotencyKey: $"RES-ZERO-{Guid.NewGuid():N}"
        );

        var act = async () => await engine.CreateReservationAsync(req);
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Insufficient credit available*");
    }

    [Fact]
    public async Task Test12_FirstReservation_ConcurrentRequests_RespectsLimitUnderLock()
    {
        // FIN-07B-02: Cliente novo sem perfil existente que teve limite de R$ 500 aprovado por alçada prévia.
        // Duas filiais tentam realizar a primeira reserva simultaneamente de R$ 400 cada.
        // O bloqueio pessimista deve serializar a criação e validação: uma passa (R$ 400) e a outra é rejeitada por saldo insuficiente.
        await using var ctx = CreateContext();
        var (tenantId, branchA, branchB, customerId, _) = await SeedCustomerAndBranchesAsync(ctx, 1000m);

        // Remover perfil para forçar criação na primeira transação de reserva
        await ctx.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM customer_credit_reservations WHERE tenant_id = {tenantId} AND customer_id = {customerId};");
        await ctx.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM customer_credit_profiles WHERE tenant_id = {tenantId} AND customer_id = {customerId};");

        // Criar perfil com limite concedido de R$ 500 via política formal
        await ctx.Database.ExecuteSqlInterpolatedAsync($@"
            INSERT INTO customer_credit_profiles (
                id, tenant_id, customer_id, approved_credit_limit, 
                cached_current_exposure, cached_reserved_exposure, score, 
                model_version, risk_class, status, version, created_at
            ) VALUES (
                {Guid.NewGuid()}, {tenantId}, {customerId}, 500.00, 
                0, 0, 700, 
                'v1.0', 1, 1, '\x0000000000000001'::bytea, CURRENT_TIMESTAMP
            );
        ");

        await using var ctxA = CreateContext();
        await using var ctxB = CreateContext();

        var engineA = CreateCreditEngine(ctxA);
        var engineB = CreateCreditEngine(ctxB);

        var reqA = new CreditReservationRequestDto(
            TenantId: tenantId,
            CustomerId: customerId,
            BranchId: branchA,
            Amount: 400m,
            SaleDraftId: Guid.NewGuid().ToString(),
            IdempotencyKey: $"RES-FIRST-A-{Guid.NewGuid():N}"
        );

        var reqB = new CreditReservationRequestDto(
            TenantId: tenantId,
            CustomerId: customerId,
            BranchId: branchB,
            Amount: 400m,
            SaleDraftId: Guid.NewGuid().ToString(),
            IdempotencyKey: $"RES-FIRST-B-{Guid.NewGuid():N}"
        );

        var barrier = new Barrier(2);
        var exceptions = new System.Collections.Concurrent.ConcurrentBag<Exception>();
        var successes = new System.Collections.Concurrent.ConcurrentBag<CreditReservationResultDto>();

        var taskA = Task.Run(async () =>
        {
            barrier.SignalAndWait();
            try
            {
                var res = await engineA.CreateReservationAsync(reqA);
                successes.Add(res);
            }
            catch (Exception ex)
            {
                exceptions.Add(ex);
            }
        });

        var taskB = Task.Run(async () =>
        {
            barrier.SignalAndWait();
            try
            {
                var res = await engineB.CreateReservationAsync(reqB);
                successes.Add(res);
            }
            catch (Exception ex)
            {
                exceptions.Add(ex);
            }
        });

        await Task.WhenAll(taskA, taskB);

        // Exatamente UMA reserva de R$ 400 deve ser aprovada, e a outra deve ser rejeitada por limite insuficiente
        successes.Should().HaveCount(1, "sob limite de R$ 500, duas reservas de R$ 400 não podem passar ambas");
        exceptions.Should().HaveCount(1, "a segunda requisição simultânea deve ser rejeitada por ultrapassar o limite");

        exceptions.First().Should().BeOfType<InvalidOperationException>()
            .Which.Message.Should().Contain("Insufficient credit available");

        // No banco de dados, deve haver exatamente 1 reserva ativa de R$ 400
        await using var verifyCtx = CreateContext();
        var reservations = await verifyCtx.CustomerCreditReservations
            .Where(r => r.TenantId == tenantId && r.CustomerId == customerId && r.Status == CreditReservationStatus.ACTIVE)
            .ToListAsync();

        reservations.Should().HaveCount(1);
        reservations[0].ReservedAmount.Should().Be(400m);
    }
}
