using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Api.Contracts.Sales;
using OticaSaas.Api.Fiscal;
using OticaSaas.Api.Services;
using OticaSaas.Api.Workers;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class SimulatedFiscalSprint2Tests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task FinalizeSale_CreatesAndTransmitsFiscalDocument_MockSuccess()
    {
        using var db = CreateContext();
        MockFiscalProvider.AlwaysAuthorize = true;
        MockFiscalProvider.AlwaysReject = false;
        MockFiscalProvider.ForceContingency = false;

        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var cashSessionId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        // Seed Tenant Feature
        db.TenantFeatures.Add(new TenantFeatures { TenantId = tenantId, FiscalEnabled = true });

        // Seed CashSession
        db.CashSessions.Add(new CashSession
        {
            Id = cashSessionId,
            TenantId = tenantId,
            BranchId = branchId,
            Status = "open"
        });

        // Seed Sale with product and payment
        var saleId = Guid.NewGuid();
        var sale = new Sale
        {
            Id = saleId,
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            CashSessionId = cashSessionId,
            Status = "draft",
            TotalAmount = 150m,
            SubtotalAmount = 150m
        };
        sale.Items.Add(new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = saleId,
            Description = "Armacao Teste",
            Quantity = 1,
            UnitPrice = 150m,
            LineTotal = 150m
        });
        db.Sales.Add(sale);

        db.SalePayments.Add(new SalePayment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = saleId,
            Method = "Dinheiro",
            Amount = 150m
        });

        await db.SaveChangesAsync();

        var providerResolver = new FiscalProviderResolver(
            db,
            Microsoft.Extensions.Options.Options.Create(new FiscalProviderOptions { ProviderType = FiscalProviderType.Mock }),
            new MockHttpClientFactory(),
            new NullLoggerFactory()
        );

        var auditLog = new AuditLogService(db);
        var commission = new CommissionService(db);
        
        var fiscalService = new FiscalDocumentService(db, providerResolver, auditLog, NullLogger<FiscalDocumentService>.Instance);
        var numberGen = new OticaSaas.Application.Services.FinancialReceivableNumberGenerator(db);
        var finalization = new SaleFinalizationService(db, null!, auditLog, commission, null!, fiscalService, numberGen, NullLogger<SaleFinalizationService>.Instance);

        var resultSale = await finalization.CompleteAsync(
            tenantId, userId, saleId, new CompleteSaleRequest { IdempotencyKey = "idemp-01" }, CancellationToken.None);

        resultSale.Status.Should().Be("Completed");
        resultSale.FiscalStatus.Should().Be("authorized_simulated");

        var doc = await db.FiscalDocuments.FirstOrDefaultAsync(x => x.SaleId == saleId);
        doc.Should().NotBeNull();
        doc!.Status.Should().Be("authorized_simulated");
        doc.AccessKey.Should().NotBeNullOrEmpty();
        doc.Protocol.Should().StartWith("SIMULADO-");
        doc.XmlContent.Should().Contain("Documento Fiscal Simulado - Sem Validade Fiscal");
        doc.DanfeContent.Should().NotBeNull();
    }

    [Fact]
    public async Task FinalizeSale_CreatesAndEntersContingency_WhenMockFails()
    {
        using var db = CreateContext();
        MockFiscalProvider.AlwaysAuthorize = false;
        MockFiscalProvider.AlwaysReject = false;
        MockFiscalProvider.ForceContingency = true;

        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var cashSessionId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        db.TenantFeatures.Add(new TenantFeatures { TenantId = tenantId, FiscalEnabled = true });

        db.CashSessions.Add(new CashSession
        {
            Id = cashSessionId,
            TenantId = tenantId,
            BranchId = branchId,
            Status = "open"
        });

        var saleId = Guid.NewGuid();
        var sale = new Sale
        {
            Id = saleId,
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            CashSessionId = cashSessionId,
            Status = "draft",
            TotalAmount = 100m,
            SubtotalAmount = 100m
        };
        sale.Items.Add(new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = saleId,
            Description = "Lente Teste",
            Quantity = 1,
            UnitPrice = 100m,
            LineTotal = 100m
        });
        db.Sales.Add(sale);

        db.SalePayments.Add(new SalePayment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = saleId,
            Method = "Dinheiro",
            Amount = 100m
        });

        await db.SaveChangesAsync();

        var providerResolver = new FiscalProviderResolver(
            db,
            Microsoft.Extensions.Options.Options.Create(new FiscalProviderOptions { ProviderType = FiscalProviderType.FocusNFe }),
            new MockHttpClientFactory(),
            new NullLoggerFactory()
        );

        var auditLog = new AuditLogService(db);
        var commission = new CommissionService(db);
        
        var fiscalService = new FiscalDocumentService(db, providerResolver, auditLog, NullLogger<FiscalDocumentService>.Instance);
        var numberGen = new OticaSaas.Application.Services.FinancialReceivableNumberGenerator(db);
        var finalization = new SaleFinalizationService(db, null!, auditLog, commission, null!, fiscalService, numberGen, NullLogger<SaleFinalizationService>.Instance);

        var resultSale = await finalization.CompleteAsync(
            tenantId, userId, saleId, new CompleteSaleRequest { IdempotencyKey = "idemp-02" }, CancellationToken.None);

        resultSale.FiscalStatus.Should().Be("contingency_pending");

        var doc = await db.FiscalDocuments.FirstOrDefaultAsync(x => x.SaleId == saleId);
        doc.Should().NotBeNull();
        doc!.Status.Should().Be("contingency_pending");
        doc.TransmissionAttempts.Should().Be(1);

        // Verify transmission log was generated
        var log = await db.FiscalTransmissionLogs.FirstOrDefaultAsync(l => l.FiscalDocumentId == doc.Id);
        log.Should().NotBeNull();
        log!.StatusAfter.Should().Be("contingency_pending");
    }

    [Fact]
    public async Task CancelSale_BlocksWhenReceivableIsPaid()
    {
        using var db = CreateContext();

        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var saleId = Guid.NewGuid();

        var sale = new Sale
        {
            Id = saleId,
            TenantId = tenantId,
            BranchId = branchId,
            Status = "completed"
        };
        db.Sales.Add(sale);

        db.FinancialReceivables.Add(new FinancialReceivable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = saleId,
            PaidAmount = 50m,
            Status = "partially_paid"
        });

        await db.SaveChangesAsync();

        var repository = new OticaSaas.Infrastructure.Persistence.Repositories.SalesRepository(db);
        var unitOfWork = new OticaSaas.Application.Modules._Shared.UnitOfWork(db);
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<OticaSaas.Application.Modules.Sales.Handlers.CancelSaleCommandHandler>.Instance;
        
        var currentTenant = new MockCurrentTenant(tenantId);
        var currentUser = new MockCurrentUser(userId);

        var mockStock = new global::Moq.Mock<OticaSaas.Application.Services.Inventory.IStockMovementService>();

        var handler = new OticaSaas.Application.Modules.Sales.Handlers.CancelSaleCommandHandler(currentTenant, currentUser, repository, db, unitOfWork, mockStock.Object, null!, logger);

        var command = new OticaSaas.Application.Modules.Sales.Commands.CancelSaleCommand(
            saleId, new OticaSaas.Application.Modules.Sales.DTOs.CancelSaleDto { Reason = "Reason" });

        Func<Task> act = async () => await handler.Handle(command, CancellationToken.None);
        var result = await handler.Handle(command, CancellationToken.None);
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Contain("Não é possível cancelar uma venda com recebíveis baixados/pagos");
    }

    [Fact]
    public async Task CancelSale_BlocksAfter30MinutesLimit()
    {
        using var db = CreateContext();

        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var saleId = Guid.NewGuid();

        var sale = new Sale
        {
            Id = saleId,
            TenantId = tenantId,
            BranchId = branchId,
            Status = "completed"
        };
        db.Sales.Add(sale);

        db.FiscalDocuments.Add(new FiscalDocument
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = saleId,
            Status = "authorized_simulated",
            AuthorizedAt = DateTimeOffset.UtcNow.AddMinutes(-31)
        });

        await db.SaveChangesAsync();

        var repository = new OticaSaas.Infrastructure.Persistence.Repositories.SalesRepository(db);
        var unitOfWork = new OticaSaas.Application.Modules._Shared.UnitOfWork(db);
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<OticaSaas.Application.Modules.Sales.Handlers.CancelSaleCommandHandler>.Instance;
        
        var currentTenant = new MockCurrentTenant(tenantId);
        var currentUser = new MockCurrentUser(userId);

        var mockStock = new global::Moq.Mock<OticaSaas.Application.Services.Inventory.IStockMovementService>();

        var handler = new OticaSaas.Application.Modules.Sales.Handlers.CancelSaleCommandHandler(currentTenant, currentUser, repository, db, unitOfWork, mockStock.Object, null!, logger);

        var command = new OticaSaas.Application.Modules.Sales.Commands.CancelSaleCommand(
            saleId, new OticaSaas.Application.Modules.Sales.DTOs.CancelSaleDto { Reason = "Reason" });

        var result = await handler.Handle(command, CancellationToken.None);
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Contain("O prazo limite de 30 minutos");
    }

    private sealed class MockCurrentTenant : OticaSaas.Application.Common.ICurrentTenant
    {
        public MockCurrentTenant(Guid tenantId) => TenantId = tenantId;
        public Guid? TenantId { get; }
        public bool IsAuthenticated => true;
    }

    private sealed class MockCurrentUser : OticaSaas.Application.Common.ICurrentUser
    {
        public MockCurrentUser(Guid userId) => UserId = userId;
        public Guid? UserId { get; }
        public bool IsAuthenticated => true;
        public string? Email => "test@test.com";
        public string? Name => "Test User";
        public IReadOnlyList<string> Permissions => Array.Empty<string>();
        public bool IsSystemAdmin => false;
        public bool HasPermission(string permission) => true;
    }
}

public sealed class NullLoggerFactory : ILoggerFactory
{
    public void AddProvider(ILoggerProvider provider) { }
    public Microsoft.Extensions.Logging.ILogger CreateLogger(string categoryName) => Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;
    public void Dispose() { }
}

public sealed class MockHttpClientFactory : IHttpClientFactory
{
    public HttpClient CreateClient(string name)
    {
        return new HttpClient();
    }
}






