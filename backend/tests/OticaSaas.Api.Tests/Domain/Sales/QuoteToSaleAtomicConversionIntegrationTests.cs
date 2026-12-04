using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OticaSaas.Api.Services;
using OticaSaas.Application.Common;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Application.Common.Interfaces;
using OticaSaas.Application.Modules.Sales.DTOs;
using OticaSaas.Application.Modules.SalesOrders.Commands;
using OticaSaas.Application.Modules.SalesOrders.Handlers;
using OticaSaas.Application.Services;
using OticaSaas.Application.Services.SalesOrders;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums.OS;
using OticaSaas.Domain.Services;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Infrastructure.Services.OS;
using Xunit;

namespace OticaSaas.Api.Tests.Domain.Sales;

public class QuoteToSaleAtomicConversionIntegrationTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public QuoteToSaleAtomicConversionIntegrationTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    private sealed class TestCurrentTenant : ICurrentTenant
    {
        public Guid? TenantId { get; set; }
        public bool IsAuthenticated => TenantId.HasValue && TenantId.Value != Guid.Empty;
    }

    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public Guid UserId { get; set; } = Guid.NewGuid();
    }

    private sealed class TestDateTime : IDateTime
    {
        public DateTime Now => DateTime.UtcNow;
    }

    private SaleCompletionService CreateSaleCompletionService(AppDbContext context)
    {
        var discountResolver = new DiscountResolverService(context);
        var audit = new AuditLogService(context);
        var comm = new CommissionService(context);
        var tenantFeature = new TenantFeatureService(context);
        var consent = new CustomerConsentService(context);
        var silence = new SilenceWindowService(context);
        var template = new TemplateValidationService(context);
        var crmAudit = new CrmAuditLogService(context);
        var supervisor = new CrmSupervisorAgentService(context);

        var crm = new CrmService(
            context,
            tenantFeature,
            consent,
            silence,
            template,
            crmAudit,
            supervisor
        );

        var mediatorMock = new Mock<ISender>();
        var osNumberGenerator = new OpticalServiceOrderNumberGenerator(context);

        return new SaleCompletionService(
            context,
            discountResolver,
            audit,
            comm,
            crm,
            mediatorMock.Object,
            osNumberGenerator,
            NullLogger<SaleCompletionService>.Instance
        );
    }

    private async Task<(Guid tenantId, Guid branchId, Guid userId, Guid customerId, Guid productId)> SeedBaseAsync(AppDbContext ctx)
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(ctx, tenantId, branchId);

        var user = new User
        {
            Id = userId,
            TenantId = tenantId,
            Email = $"seller_{Guid.NewGuid():N}@hbvision.com",
            Name = "Vendedor Homologado",
            PasswordHash = "hash",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        ctx.Users.Add(user);

        var customer = new Customer
        {
            Id = customerId,
            TenantId = tenantId,
            OriginBranchId = branchId,
            Name = "Cliente Homologação Comercial",
            Cpf = "12345678901",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        ctx.Customers.Add(customer);

        var product = new Product
        {
            Id = productId,
            TenantId = tenantId,
            Name = "Armação Titanium Flex",
            Sku = $"TIT-{Guid.NewGuid():N}".Substring(0, 12),
            ProductType = "frame",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        ctx.Products.Add(product);

        ctx.Frames.Add(new Frame
        {
            TenantId = tenantId,
            ProductId = productId,
            Model = "TF-100",
            Color = "Grafite",
            Material = "Titânio",
            EyeSize = 54m,
            Bridge = 18m,
            Temple = 140m
        });

        var warehouseId = Guid.NewGuid();
        ctx.Warehouses.Add(new Warehouse
        {
            Id = warehouseId,
            TenantId = tenantId,
            BranchId = branchId,
            Name = "Depósito Principal",
            Type = "STANDARD",
            IsActive = true
        });

        ctx.StockBalances.Add(new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ProductId = productId,
            PhysicalQuantity = 10m,
            ReservedQuantity = 0m,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });

        await ctx.SaveChangesAsync();

        return (tenantId, branchId, userId, customerId, productId);
    }

    [Fact]
    public async Task Scenario1_QuoteToSalesOrder_AtomicConversion_Success()
    {
        using var setupCtx = _fixture.CreateContext();
        var (tenantId, branchId, userId, customerId, productId) = await SeedBaseAsync(setupCtx);

        var quoteId = Guid.NewGuid();
        var quote = new Quote
        {
            Id = quoteId,
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            SellerId = userId,
            QuoteNumber = "ORC-2026-000001",
            Status = QuoteStatus.Accepted,
            ValidUntil = DateTimeOffset.UtcNow.AddDays(7),
            SubtotalAmount = 500.00m,
            GlobalDiscountAmount = 50.00m,
            TotalAmount = 450.00m,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        quote.AddItem(new QuoteItem
        {
            QuoteId = quoteId,
            TenantId = tenantId,
            ProductId = productId,
            ProductNameSnapshot = "Armação Titanium Flex",
            UnitPriceSnapshot = 500.00m,
            Quantity = 1m,
            GrossLineAmount = 500.00m,
            DiscountAmount = 0m,
            LineTotal = 500.00m,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        setupCtx.Quotes.Add(quote);
        await setupCtx.SaveChangesAsync();

        using var handlerCtx = _fixture.CreateContext();
        var currentTenant = new TestCurrentTenant { TenantId = tenantId };
        var currentUser = new TestCurrentUserService { UserId = userId };
        var numberGen = new SalesOrderNumberGenerator(handlerCtx);
        var statusEval = new QuoteStatusEvaluator(() => DateTimeOffset.UtcNow);

        var handler = new ConvertQuoteToSalesOrderCommandHandler(
            handlerCtx,
            currentTenant,
            currentUser,
            new TestDateTime(),
            numberGen,
            statusEval
        );

        var command = new ConvertQuoteToSalesOrderCommand
        {
            QuoteId = quoteId,
            BranchId = branchId,
            Version = 1,
            IdempotencyKey = $"test-key-{quoteId}"
        };

        var salesOrderId = await handler.Handle(command, CancellationToken.None);

        salesOrderId.Should().NotBeEmpty();

        using var assertCtx = _fixture.CreateContext();
        var persistedQuote = await assertCtx.Quotes.Include(q => q.Events).FirstAsync(q => q.Id == quoteId);
        persistedQuote.Status.Should().Be(QuoteStatus.Converted);
        persistedQuote.Version.Should().Be(2);
        persistedQuote.Events.Should().Contain(e => e.ToStatus == QuoteStatus.Converted);

        var persistedOrder = await assertCtx.SalesOrders.Include(o => o.Items).Include(o => o.Events).FirstAsync(o => o.Id == salesOrderId);
        persistedOrder.SourceQuoteId.Should().Be(quoteId);
        persistedOrder.CustomerId.Should().Be(customerId);
        persistedOrder.SellerId.Should().Be(userId);
        persistedOrder.Status.Should().Be(SalesOrderStatus.Draft);
        persistedOrder.TotalAmount.Should().Be(450.00m);
        persistedOrder.SubtotalAmount.Should().Be(500.00m);
        persistedOrder.Items.Should().HaveCount(1);
        persistedOrder.Items.First().UnitPrice.Should().Be(500.00m);
        persistedOrder.Items.First().Quantity.Should().Be(1m);
    }

    [Fact]
    public async Task Scenario2_Concurrent_QuoteConversion_ProducesExactlyOne_SalesOrder()
    {
        using var setupCtx = _fixture.CreateContext();
        var (tenantId, branchId, userId, customerId, productId) = await SeedBaseAsync(setupCtx);

        var quoteId = Guid.NewGuid();
        var quote = new Quote
        {
            Id = quoteId,
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            SellerId = userId,
            QuoteNumber = "ORC-CONC-000001",
            Status = QuoteStatus.Accepted,
            ValidUntil = DateTimeOffset.UtcNow.AddDays(7),
            SubtotalAmount = 800.00m,
            TotalAmount = 800.00m,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        quote.AddItem(new QuoteItem
        {
            QuoteId = quoteId,
            TenantId = tenantId,
            ProductId = productId,
            ProductNameSnapshot = "Armação Titanium Flex",
            UnitPriceSnapshot = 800.00m,
            Quantity = 1m,
            GrossLineAmount = 800.00m,
            LineTotal = 800.00m,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        setupCtx.Quotes.Add(quote);
        await setupCtx.SaveChangesAsync();

        var barrier = new Barrier(2);
        var results = new List<(bool success, Guid orderId, string? error)>();
        var lockObj = new object();

        var task1 = Task.Run(async () =>
        {
            using var ctx1 = _fixture.CreateContext();
            var tenant1 = new TestCurrentTenant { TenantId = tenantId };
            var user1 = new TestCurrentUserService { UserId = userId };
            var numGen1 = new SalesOrderNumberGenerator(ctx1);
            var eval1 = new QuoteStatusEvaluator(() => DateTimeOffset.UtcNow);
            var handler1 = new ConvertQuoteToSalesOrderCommandHandler(ctx1, tenant1, user1, new TestDateTime(), numGen1, eval1);

            barrier.SignalAndWait();
            try
            {
                var id = await handler1.Handle(new ConvertQuoteToSalesOrderCommand
                {
                    QuoteId = quoteId,
                    BranchId = branchId,
                    Version = 1,
                    IdempotencyKey = "key-worker-1"
                }, CancellationToken.None);

                lock (lockObj) { results.Add((true, id, null)); }
            }
            catch (Exception ex)
            {
                lock (lockObj) { results.Add((false, Guid.Empty, ex.Message)); }
            }
        });

        var task2 = Task.Run(async () =>
        {
            using var ctx2 = _fixture.CreateContext();
            var tenant2 = new TestCurrentTenant { TenantId = tenantId };
            var user2 = new TestCurrentUserService { UserId = userId };
            var numGen2 = new SalesOrderNumberGenerator(ctx2);
            var eval2 = new QuoteStatusEvaluator(() => DateTimeOffset.UtcNow);
            var handler2 = new ConvertQuoteToSalesOrderCommandHandler(ctx2, tenant2, user2, new TestDateTime(), numGen2, eval2);

            barrier.SignalAndWait();
            try
            {
                var id = await handler2.Handle(new ConvertQuoteToSalesOrderCommand
                {
                    QuoteId = quoteId,
                    BranchId = branchId,
                    Version = 1,
                    IdempotencyKey = "key-worker-2"
                }, CancellationToken.None);

                lock (lockObj) { results.Add((true, id, null)); }
            }
            catch (Exception ex)
            {
                lock (lockObj) { results.Add((false, Guid.Empty, ex.Message)); }
            }
        });

        await Task.WhenAll(task1, task2);

        using var verifyCtx = _fixture.CreateContext();
        var ordersCreated = await verifyCtx.SalesOrders.Where(o => o.TenantId == tenantId && o.SourceQuoteId == quoteId).ToListAsync();
        ordersCreated.Should().HaveCount(1, "O bloqueio FOR UPDATE transacional deve garantir estritamente 1 pedido para o mesmo orçamento sob concorrência");

        var successCount = results.Count(r => r.success);
        successCount.Should().BeInRange(1, 2, "Ao menos uma transação obtém sucesso na criação, e o retry/idempotência pode retornar o mesmo ID");
    }

    [Fact]
    public async Task Scenario3_SalesOrderToSaleDraft_AtomicConversion_Success()
    {
        using var setupCtx = _fixture.CreateContext();
        var (tenantId, branchId, userId, customerId, productId) = await SeedBaseAsync(setupCtx);

        var orderId = Guid.NewGuid();
        var order = new SalesOrder
        {
            Id = orderId,
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            SellerId = userId,
            OrderNumber = "PV-2026-000088",
            Status = SalesOrderStatus.Draft,
            SubtotalAmount = 600.00m,
            GlobalDiscountAmount = 60.00m,
            TotalAmount = 540.00m,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        order.AddItem(new SalesOrderItem
        {
            TenantId = tenantId,
            SalesOrderId = orderId,
            ProductId = productId,
            Description = "Armação Titanium Flex",
            Quantity = 1m,
            UnitPrice = 600.00m,
            DiscountAmount = 0m,
            LineTotal = 600.00m,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        setupCtx.SalesOrders.Add(order);
        await setupCtx.SaveChangesAsync();

        using var handlerCtx = _fixture.CreateContext();
        var currentTenant = new TestCurrentTenant { TenantId = tenantId };
        var currentUser = new TestCurrentUserService { UserId = userId };
        var handler = new ConvertSalesOrderToSaleCommandHandler(
            handlerCtx,
            currentTenant,
            currentUser,
            new TestDateTime()
        );

        var saleId = await handler.Handle(new ConvertSalesOrderToSaleCommand
        {
            SalesOrderId = orderId,
            Version = 1,
            IdempotencyKey = "key-so-conv"
        }, CancellationToken.None);

        saleId.Should().NotBeEmpty();

        using var assertCtx = _fixture.CreateContext();
        var persistedOrder = await assertCtx.SalesOrders.FirstAsync(o => o.Id == orderId);
        persistedOrder.Status.Should().Be(SalesOrderStatus.Converted);
        persistedOrder.Version.Should().Be(2);

        var persistedSale = await assertCtx.Sales.Include(s => s.Items).FirstAsync(s => s.Id == saleId);
        persistedSale.Status.Should().Be("draft");
        persistedSale.TotalAmount.Should().Be(540.00m);
        persistedSale.SubtotalAmount.Should().Be(600.00m);
        persistedSale.Items.Should().HaveCount(1);
        persistedSale.Items.First().LineTotal.Should().Be(600.00m);
        persistedSale.Items.First().Description.Should().Be("Armação Titanium Flex");
    }

    [Fact]
    public async Task Scenario4_Concurrent_SalesOrderToSale_ProducesExactlyOne_SaleDraft()
    {
        using var setupCtx = _fixture.CreateContext();
        var (tenantId, branchId, userId, customerId, productId) = await SeedBaseAsync(setupCtx);

        var orderId = Guid.NewGuid();
        var order = new SalesOrder
        {
            Id = orderId,
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            SellerId = userId,
            OrderNumber = "PV-CONC-000099",
            Status = SalesOrderStatus.Draft,
            SubtotalAmount = 900.00m,
            TotalAmount = 900.00m,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        order.AddItem(new SalesOrderItem
        {
            TenantId = tenantId,
            SalesOrderId = orderId,
            ProductId = productId,
            Description = "Armação Titanium Flex",
            Quantity = 1m,
            UnitPrice = 900.00m,
            LineTotal = 900.00m,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        setupCtx.SalesOrders.Add(order);
        await setupCtx.SaveChangesAsync();

        var barrier = new Barrier(2);
        var results = new List<(bool success, Guid saleId, string? error)>();
        var lockObj = new object();

        var task1 = Task.Run(async () =>
        {
            using var ctx1 = _fixture.CreateContext();
            var tenant1 = new TestCurrentTenant { TenantId = tenantId };
            var user1 = new TestCurrentUserService { UserId = userId };
            var handler1 = new ConvertSalesOrderToSaleCommandHandler(ctx1, tenant1, user1, new TestDateTime());

            barrier.SignalAndWait();
            try
            {
                var id = await handler1.Handle(new ConvertSalesOrderToSaleCommand
                {
                    SalesOrderId = orderId,
                    Version = 1,
                    IdempotencyKey = "key-sale-worker-1"
                }, CancellationToken.None);

                lock (lockObj) { results.Add((true, id, null)); }
            }
            catch (Exception ex)
            {
                lock (lockObj) { results.Add((false, Guid.Empty, ex.Message)); }
            }
        });

        var task2 = Task.Run(async () =>
        {
            using var ctx2 = _fixture.CreateContext();
            var tenant2 = new TestCurrentTenant { TenantId = tenantId };
            var user2 = new TestCurrentUserService { UserId = userId };
            var handler2 = new ConvertSalesOrderToSaleCommandHandler(ctx2, tenant2, user2, new TestDateTime());

            barrier.SignalAndWait();
            try
            {
                var id = await handler2.Handle(new ConvertSalesOrderToSaleCommand
                {
                    SalesOrderId = orderId,
                    Version = 1,
                    IdempotencyKey = "key-sale-worker-2"
                }, CancellationToken.None);

                lock (lockObj) { results.Add((true, id, null)); }
            }
            catch (Exception ex)
            {
                lock (lockObj) { results.Add((false, Guid.Empty, ex.Message)); }
            }
        });

        await Task.WhenAll(task1, task2);

        using var verifyCtx = _fixture.CreateContext();
        var salesCreated = await verifyCtx.Sales
            .Where(s => s.TenantId == tenantId && s.Notes != null && s.Notes.Contains(order.OrderNumber))
            .ToListAsync();

        salesCreated.Should().HaveCount(1, "O lock FOR UPDATE e OCC token garantem estritamente 1 Venda Draft gerada a partir do Pedido");
    }

    [Fact]
    public async Task Scenario5_QuoteExpired_Conversion_ThrowsValidationException()
    {
        using var setupCtx = _fixture.CreateContext();
        var (tenantId, branchId, userId, customerId, productId) = await SeedBaseAsync(setupCtx);

        var quoteId = Guid.NewGuid();
        var quote = new Quote
        {
            Id = quoteId,
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            SellerId = userId,
            QuoteNumber = "ORC-EXP-000001",
            Status = QuoteStatus.Open,
            ValidUntil = DateTimeOffset.UtcNow.AddDays(-2), // Expirado há 2 dias
            SubtotalAmount = 300.00m,
            TotalAmount = 300.00m,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-5),
            UpdatedAt = DateTimeOffset.UtcNow
        };
        setupCtx.Quotes.Add(quote);
        await setupCtx.SaveChangesAsync();

        using var handlerCtx = _fixture.CreateContext();
        var currentTenant = new TestCurrentTenant { TenantId = tenantId };
        var currentUser = new TestCurrentUserService { UserId = userId };
        var numberGen = new SalesOrderNumberGenerator(handlerCtx);
        var statusEval = new QuoteStatusEvaluator(() => DateTimeOffset.UtcNow);

        var handler = new ConvertQuoteToSalesOrderCommandHandler(
            handlerCtx,
            currentTenant,
            currentUser,
            new TestDateTime(),
            numberGen,
            statusEval
        );

        var act = async () => await handler.Handle(new ConvertQuoteToSalesOrderCommand
        {
            QuoteId = quoteId,
            BranchId = branchId,
            Version = 1
        }, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*expirado*");

        using var assertCtx = _fixture.CreateContext();
        var persisted = await assertCtx.Quotes.FirstAsync(q => q.Id == quoteId);
        persisted.Status.Should().Be(QuoteStatus.Expired);
    }

    [Fact]
    public async Task Scenario6_ProspectPromotion_CreatesCustomer_AndBindsToOrder()
    {
        using var setupCtx = _fixture.CreateContext();
        var (tenantId, branchId, userId, _, productId) = await SeedBaseAsync(setupCtx);

        var quoteId = Guid.NewGuid();
        var quote = new Quote
        {
            Id = quoteId,
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = null, // Sem cliente cadastrado
            ProspectNameSnapshot = "Prospect João da Silva Balcão",
            ProspectContactSnapshot = "11988887777",
            SellerId = userId,
            QuoteNumber = "ORC-PROSPECT-001",
            Status = QuoteStatus.Accepted,
            ValidUntil = DateTimeOffset.UtcNow.AddDays(10),
            SubtotalAmount = 400.00m,
            TotalAmount = 400.00m,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        quote.AddItem(new QuoteItem
        {
            QuoteId = quoteId,
            TenantId = tenantId,
            ProductId = productId,
            ProductNameSnapshot = "Armação Titanium Flex",
            UnitPriceSnapshot = 400.00m,
            Quantity = 1m,
            GrossLineAmount = 400.00m,
            LineTotal = 400.00m,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        setupCtx.Quotes.Add(quote);
        await setupCtx.SaveChangesAsync();

        using var handlerCtx = _fixture.CreateContext();
        var currentTenant = new TestCurrentTenant { TenantId = tenantId };
        var currentUser = new TestCurrentUserService { UserId = userId };
        var numberGen = new SalesOrderNumberGenerator(handlerCtx);
        var statusEval = new QuoteStatusEvaluator(() => DateTimeOffset.UtcNow);

        var handler = new ConvertQuoteToSalesOrderCommandHandler(
            handlerCtx,
            currentTenant,
            currentUser,
            new TestDateTime(),
            numberGen,
            statusEval
        );

        var salesOrderId = await handler.Handle(new ConvertQuoteToSalesOrderCommand
        {
            QuoteId = quoteId,
            BranchId = branchId,
            Version = 1
        }, CancellationToken.None);

        using var assertCtx = _fixture.CreateContext();
        var order = await assertCtx.SalesOrders.Include(o => o.Customer).FirstAsync(o => o.Id == salesOrderId);
        order.CustomerId.Should().NotBeNull();
        order.Customer!.Name.Should().Be("Prospect João da Silva Balcão");
    }

    [Fact]
    public async Task Scenario7_FullJourney_Quote_To_Order_To_SaleDraft_To_PdvCompletion_GeneratesOS()
    {
        using var setupCtx = _fixture.CreateContext();
        var (tenantId, branchId, userId, customerId, productId) = await SeedBaseAsync(setupCtx);

        // Criar receita óptica válida
        var prescriptionId = Guid.NewGuid();
        setupCtx.CustomerOpticalPrescriptions.Add(new CustomerOpticalPrescription
        {
            Id = prescriptionId,
            TenantId = tenantId,
            CustomerId = customerId,
            PrescriptionDate = DateOnly.FromDateTime(DateTime.UtcNow),
            PrescriberName = "Dr. Especialista Oftalmo",
            RightEye = new OpticalEyePrescription(-2.00m, -0.50m, 90, 0m),
            LeftEye = new OpticalEyePrescription(-2.25m, -0.50m, 85, 0m),
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId
        });

        // Orçamento Aceito
        var quoteId = Guid.NewGuid();
        var quote = new Quote
        {
            Id = quoteId,
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            SellerId = userId,
            QuoteNumber = "ORC-E2E-FULL-01",
            Status = QuoteStatus.Accepted,
            ValidUntil = DateTimeOffset.UtcNow.AddDays(15),
            SubtotalAmount = 1200.00m,
            GlobalDiscountAmount = 100.00m,
            TotalAmount = 1100.00m,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        quote.AddItem(new QuoteItem
        {
            QuoteId = quoteId,
            TenantId = tenantId,
            ProductId = productId,
            ProductNameSnapshot = "Armação Titanium Flex",
            UnitPriceSnapshot = 1200.00m,
            Quantity = 1m,
            GrossLineAmount = 1200.00m,
            DiscountAmount = 0m,
            LineTotal = 1200.00m,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        setupCtx.Quotes.Add(quote);
        await setupCtx.SaveChangesAsync();

        // 1. Converter Quote para SalesOrder
        using var quoteConvCtx = _fixture.CreateContext();
        var handler1 = new ConvertQuoteToSalesOrderCommandHandler(
            quoteConvCtx,
            new TestCurrentTenant { TenantId = tenantId },
            new TestCurrentUserService { UserId = userId },
            new TestDateTime(),
            new SalesOrderNumberGenerator(quoteConvCtx),
            new QuoteStatusEvaluator(() => DateTimeOffset.UtcNow)
        );
        var orderId = await handler1.Handle(new ConvertQuoteToSalesOrderCommand
        {
            QuoteId = quoteId,
            BranchId = branchId,
            Version = 1
        }, CancellationToken.None);

        // 2. Converter SalesOrder para Sale Draft
        using var orderConvCtx = _fixture.CreateContext();
        var handler2 = new ConvertSalesOrderToSaleCommandHandler(
            orderConvCtx,
            new TestCurrentTenant { TenantId = tenantId },
            new TestCurrentUserService { UserId = userId },
            new TestDateTime()
        );
        var saleId = await handler2.Handle(new ConvertSalesOrderToSaleCommand
        {
            SalesOrderId = orderId,
            Version = 1
        }, CancellationToken.None);

        // 3. Finalizar Venda no PDV (SaleCompletionService) com Receita Óptica
        using var completionCtx = _fixture.CreateContext();
        var saleCompletion = CreateSaleCompletionService(completionCtx);

        // Abrir sessão de caixa para a filial
        var cashSession = new CashSession
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            OpenedBy = userId,
            Status = "open",
            OpenedAt = DateTimeOffset.UtcNow,
            OpeningAmount = 1000m
        };
        completionCtx.CashSessions.Add(cashSession);

        // Atualizar venda para associar a sessão de caixa e receita
        var saleInDb = await completionCtx.Sales.FirstAsync(s => s.Id == saleId);
        saleInDb.CashSessionId = cashSession.Id;
        saleInDb.CustomerOpticalPrescriptionId = prescriptionId;

        // Pagamentos cobrindo o total
        completionCtx.SalePayments.Add(new SalePayment
        {
            TenantId = tenantId,
            BranchId = branchId,
            CashSessionId = cashSession.Id,
            SaleId = saleId,
            Method = "pix",
            Amount = 1100.00m,
            PaidAt = DateTimeOffset.UtcNow,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await completionCtx.SaveChangesAsync();

        var completedSale = await saleCompletion.CompleteAsync(
            tenantId,
            userId,
            saleId,
            new CompleteSaleDto
            {
                IdempotencyKey = $"e2e-sale-comp-{saleId}",
                SaleNumber = "VEN-ORC-001"
            },
            CancellationToken.None
        );

        completedSale.Status.Should().Be("completed");
        completedSale.OpticalServiceRequired.Should().BeTrue();
        completedSale.OpticalDataStatus.Should().Be("complete");

        // Validar no PostgreSQL que a OS real foi gerada
        using var assertCtx = _fixture.CreateContext();
        var generatedOs = await assertCtx.OpticalServiceOrders
            .Include(os => os.Items)
            .Include(os => os.PrescriptionSnapshot)
            .FirstOrDefaultAsync(os => os.SaleId == saleId);

        generatedOs.Should().NotBeNull("A jornada Quote -> SalesOrder -> Sale -> PDV deve gerar uma OS persistida com sucesso");
        generatedOs!.Status.Should().Be(ServiceOrderStatus.DRAFT);
        generatedOs.Items.Should().HaveCount(1);
        generatedOs.PrescriptionSnapshot.Should().NotBeNull();
        generatedOs.PrescriptionSnapshot!.PrescriberName.Should().Be("Dr. Especialista Oftalmo");

        // Verificar baixa de estoque
        var stock = await assertCtx.StockBalances.FirstAsync(sb => sb.TenantId == tenantId && sb.BranchId == branchId && sb.ProductId == productId);
        stock.PhysicalQuantity.Should().Be(9m, "A finalização no PDV deve baixar exatamente 1 peça física do estoque");
    }
}
