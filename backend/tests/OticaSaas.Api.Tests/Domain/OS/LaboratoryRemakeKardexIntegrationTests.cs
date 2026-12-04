using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using OticaSaas.Application.Common;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Application.OS.DTOs;
using OticaSaas.Application.OS.UseCases;
using OticaSaas.Application.Services.Inventory;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums.OS;
using OticaSaas.Domain.Services.OS;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Infrastructure.Services.OS;
using Xunit;

namespace OticaSaas.Api.Tests.Domain.OS;

public class LaboratoryRemakeKardexIntegrationTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public LaboratoryRemakeKardexIntegrationTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    private AppDbContext CreateContext()
    {
        return _fixture.CreateContext();
    }

    private (OpticalServiceOrderUseCases useCases, StockMovementService stockService) CreateUseCases(AppDbContext ctx, Guid tenantId, Guid userId)
    {
        var tenantMock = new Mock<ICurrentTenant>();
        tenantMock.Setup(t => t.TenantId).Returns(tenantId);

        var userMock = new Mock<ICurrentUser>();
        userMock.Setup(u => u.UserId).Returns(userId);

        var policy = new OpticalServiceOrderTransitionPolicy();
        var numGen = new OpticalServiceOrderNumberGenerator(ctx);
        var stockService = new StockMovementService(ctx);

        var useCases = new OpticalServiceOrderUseCases(
            ctx,
            policy,
            numGen,
            tenantMock.Object,
            userMock.Object,
            stockService
        );

        return (useCases, stockService);
    }

    private async Task<(Guid tenantId, Guid branchId, Guid customerId, Guid sellerId, Guid userId, Guid warehouseId)> SeedBaseDataAsync(AppDbContext ctx)
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var sellerId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(ctx, tenantId, branchId);

        var customer = new Customer
        {
            TenantId = tenantId,
            OriginBranchId = branchId,
            Name = "Cliente Homologacao Lab",
            Cpf = "12345678909",
            Email = "lab.cliente@test.com",
            CustomerType = "INDIVIDUAL"
        };
        typeof(BaseEntity).GetProperty("Id")?.SetValue(customer, customerId);
        ctx.Customers.Add(customer);

        var sellerUser = new User
        {
            TenantId = tenantId,
            Email = "seller.lab@test.com",
            Name = "Vendedor Optico",
            PasswordHash = "hash"
        };
        typeof(BaseEntity).GetProperty("Id")?.SetValue(sellerUser, userId);
        ctx.Users.Add(sellerUser);

        var seller = new SellerProfile
        {
            TenantId = tenantId,
            UserId = userId
        };
        typeof(BaseEntity).GetProperty("Id")?.SetValue(seller, sellerId);
        ctx.SellerProfiles.Add(seller);

        var warehouse = new Warehouse
        {
            Id = warehouseId,
            TenantId = tenantId,
            BranchId = branchId,
            Name = "Almoxarifado Geral",
            Type = "STANDARD",
            IsActive = true
        };
        ctx.Warehouses.Add(warehouse);

        await ctx.SaveChangesAsync();
        return (tenantId, branchId, customerId, sellerId, userId, warehouseId);
    }

    private async Task<(Product product, StockBalance balance)> SeedProductWithStockAsync(AppDbContext ctx, Guid tenantId, Guid branchId, Guid warehouseId, decimal initialPhysical)
    {
        var productId = Guid.NewGuid();
        var product = new Product
        {
            TenantId = tenantId,
            Name = "Lente Oftalmica Antirreflexo Premium",
            ProductType = "lens",
            Price = 300.00m,
            Status = "active"
        };
        typeof(BaseEntity).GetProperty("Id")?.SetValue(product, productId);
        ctx.Products.Add(product);

        var balance = new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ProductId = productId,
            PhysicalQuantity = initialPhysical,
            ReservedQuantity = 0,
            BlockedQuantity = 0,
            QuarantineQuantity = 0,
            AverageCost = 80.00m
        };
        ctx.StockBalances.Add(balance);

        await ctx.SaveChangesAsync();
        return (product, balance);
    }

    private async Task<OpticalServiceOrder> CreateBaseOpticalOrderAsync(AppDbContext ctx, Guid tenantId, Guid branchId, Guid customerId, Guid sellerId, Guid productId)
    {
        var osId = Guid.NewGuid();
        var orderNumber = $"OS-{DateTime.UtcNow.Year}-{Random.Shared.Next(1000, 9999)}";

        var prescription = new OpticalPrescriptionSnapshot(
            DateOnly.FromDateTime(DateTime.Today),
            DateOnly.FromDateTime(DateTime.Today.AddYears(1)),
            "Dr. Oftalmologista",
            "CRM-12345",
            "Uso constante",
            null,
            new OpticalEyePrescription(1.50m, -0.50m, 90, 2.00m),
            new OpticalEyePrescription(1.75m, -0.75m, 85, 2.00m)
        );

        var measurements = new ServiceOrderMeasurements(31.5m, 32.0m, 18.0m, 18.5m, 12.0m, 8.0m);
        var frame = new ServiceOrderFrame(
            FrameSource.CATALOG,
            productId,
            null,
            "Ray-Ban",
            "RB5154",
            "Clubmaster",
            "SKU-RB5154",
            "Tartaruga",
            "Acetato/Metal",
            "Retangular",
            51.0m, 38.0m, 21.0m, 54.0m, 145.0m
        );

        var tracking = new ServiceOrderLabTracking(null, null, null, null, DateTimeOffset.UtcNow.AddDays(7));

        var os = new OpticalServiceOrder(
            tenantId,
            branchId,
            orderNumber,
            customerId,
            sellerId,
            DateTimeOffset.UtcNow.AddDays(7),
            prescription,
            measurements,
            frame,
            tracking
        );

        var item = new ServiceOrderItem(
            tenantId,
            os.Id,
            ServiceOrderItemType.LENS_RIGHT,
            "Lente Oftalmica Antirreflexo Premium",
            1,
            300.00m,
            0,
            0,
            productId
        );
        os.Items.Add(item);

        ctx.OpticalServiceOrders.Add(os);
        await ctx.SaveChangesAsync();

        // Para os cenários de teste de refação (REMAKE), a OS precisa transitar até IN_INSPECTION seguindo a política canônica:
        // DRAFT -> READY_FOR_LAB -> SENT_TO_LAB -> RECEIVED_FROM_LAB -> IN_INSPECTION
        var policy = new OpticalServiceOrderTransitionPolicy();
        os.TransitionTo(ServiceOrderStatus.READY_FOR_LAB, policy);
        os.TransitionTo(ServiceOrderStatus.SENT_TO_LAB, policy);
        os.TransitionTo(ServiceOrderStatus.RECEIVED_FROM_LAB, policy);
        os.TransitionTo(ServiceOrderStatus.IN_INSPECTION, policy);
        await ctx.SaveChangesAsync();

        return os;
    }

    [Fact]
    public async Task Test01_LaboratoryRemake_WithStoreMaterial_DeductsKardexCorrectly()
    {
        using var ctx = CreateContext();
        var (tenantId, branchId, customerId, sellerId, userId, warehouseId) = await SeedBaseDataAsync(ctx);
        var (product, balance) = await SeedProductWithStockAsync(ctx, tenantId, branchId, warehouseId, initialPhysical: 10m);
        var os = await CreateBaseOpticalOrderAsync(ctx, tenantId, branchId, customerId, sellerId, product.Id);

        using var actCtx = CreateContext();
        var (useCases, _) = CreateUseCases(actCtx, tenantId, userId);

        var remakeRequest = new AddRemakeRequest(
            Version: os.Version,
            Sequence: 1,
            InspectionId: null,
            ReasonCode: "LENS_QUEBRA",
            ResponsibleParty: RemakeResponsibleParty.STORE,
            CostAssignedTo: "Loja",
            LabSupplierId: null,
            AdditionalCost: 150.00m,
            Notes: "Quebra de lente durante corte bisel na filial",
            MaterialsToConsume: new List<RemakeMaterialItemRequest>
            {
                new RemakeMaterialItemRequest(product.Id, null, 1m, "LENS", "STORE")
            }
        );

        await useCases.AddRemakeAsync(branchId, os.Id, remakeRequest, CancellationToken.None);

        // Assert 1: Status da OS deve transitar para REMAKE
        using var verifyCtx = CreateContext();
        var updatedOs = await verifyCtx.OpticalServiceOrders
            .Include(x => x.Remakes)
            .Include(x => x.EventLogs)
            .FirstAsync(x => x.Id == os.Id);

        updatedOs.Status.Should().Be(ServiceOrderStatus.REMAKE);
        updatedOs.Remakes.Should().HaveCount(1);
        updatedOs.Remakes.First().ReasonCode.Should().Be("LENS_QUEBRA");
        updatedOs.Remakes.First().AdditionalCost.Should().Be(150.00m);

        // Assert 2: Saldo físico em stock_balances deve ser reduzido de 10 para 9
        var updatedBalance = await verifyCtx.StockBalances
            .FirstAsync(b => b.TenantId == tenantId && b.WarehouseId == warehouseId && b.ProductId == product.Id);
        updatedBalance.PhysicalQuantity.Should().Be(9m);

        // Assert 3: Kardex (stock_movements) deve registrar saída com REMAKE_OUT
        var movement = await verifyCtx.StockMovements
            .FirstOrDefaultAsync(m => m.ReferenceId == os.Id && m.MovementType == StockMovementTypes.RemakeOut);

        movement.Should().NotBeNull();
        movement!.PhysicalDelta.Should().Be(-1m);
        movement.SourceModule.Should().Be("LABORATORY_REMAKE");
        movement.ReferenceType.Should().Be("REMAKE");
    }

    [Fact]
    public async Task Test02_LaboratoryRemake_WithLabProvidedMaterial_DoesNotDeductStoreStock()
    {
        using var ctx = CreateContext();
        var (tenantId, branchId, customerId, sellerId, userId, warehouseId) = await SeedBaseDataAsync(ctx);
        var (product, _) = await SeedProductWithStockAsync(ctx, tenantId, branchId, warehouseId, initialPhysical: 10m);
        var os = await CreateBaseOpticalOrderAsync(ctx, tenantId, branchId, customerId, sellerId, product.Id);

        var (useCases, _) = CreateUseCases(ctx, tenantId, userId);

        var remakeRequest = new AddRemakeRequest(
            Version: os.Version,
            Sequence: 1,
            InspectionId: null,
            ReasonCode: "LENS_DEFEITO",
            ResponsibleParty: RemakeResponsibleParty.LAB,
            CostAssignedTo: "Laboratório Externo",
            LabSupplierId: Guid.NewGuid(),
            AdditionalCost: 0m,
            Notes: "Lente veio com microbolha interna. Laboratório enviará peça substituta sem ônus.",
            MaterialsToConsume: new List<RemakeMaterialItemRequest>
            {
                new RemakeMaterialItemRequest(product.Id, null, 1m, "LENS", "LAB") // Fornecido pelo LAB!
            }
        );

        await useCases.AddRemakeAsync(branchId, os.Id, remakeRequest, CancellationToken.None);

        using var verifyCtx = CreateContext();
        var updatedBalance = await verifyCtx.StockBalances
            .FirstAsync(b => b.TenantId == tenantId && b.WarehouseId == warehouseId && b.ProductId == product.Id);

        // Assert: O estoque da loja NÃO pode ser debitado
        updatedBalance.PhysicalQuantity.Should().Be(10m);

        var movement = await verifyCtx.StockMovements
            .FirstOrDefaultAsync(m => m.ReferenceId == os.Id && m.MovementType == StockMovementTypes.RemakeOut);
        movement.Should().BeNull();
    }

    [Fact]
    public async Task Test03_LaboratoryRemake_AdjustmentOnly_NoMaterialConsumed_DoesNotMoveKardex()
    {
        using var ctx = CreateContext();
        var (tenantId, branchId, customerId, sellerId, userId, warehouseId) = await SeedBaseDataAsync(ctx);
        var (product, _) = await SeedProductWithStockAsync(ctx, tenantId, branchId, warehouseId, initialPhysical: 10m);
        var os = await CreateBaseOpticalOrderAsync(ctx, tenantId, branchId, customerId, sellerId, product.Id);

        var (useCases, _) = CreateUseCases(ctx, tenantId, userId);

        var remakeRequest = new AddRemakeRequest(
            Version: os.Version,
            Sequence: 1,
            InspectionId: null,
            ReasonCode: "AJUSTE_ANGULO",
            ResponsibleParty: RemakeResponsibleParty.STORE,
            CostAssignedTo: "Loja",
            LabSupplierId: null,
            AdditionalCost: 0m,
            Notes: "Ajuste manual de ângulo pantoscópico sem consumo de peças",
            MaterialsToConsume: null // Nenhum material novo
        );

        await useCases.AddRemakeAsync(branchId, os.Id, remakeRequest, CancellationToken.None);

        using var verifyCtx = CreateContext();
        var updatedBalance = await verifyCtx.StockBalances
            .FirstAsync(b => b.TenantId == tenantId && b.WarehouseId == warehouseId && b.ProductId == product.Id);

        updatedBalance.PhysicalQuantity.Should().Be(10m);

        var anyMovement = await verifyCtx.StockMovements
            .AnyAsync(m => m.ReferenceId == os.Id);
        anyMovement.Should().BeFalse();
    }

    [Fact]
    public async Task Test04_LaboratoryRemake_WithFrameSubstitution_UpdatesFramePreservingHistory()
    {
        using var ctx = CreateContext();
        var (tenantId, branchId, customerId, sellerId, userId, warehouseId) = await SeedBaseDataAsync(ctx);
        var (product, _) = await SeedProductWithStockAsync(ctx, tenantId, branchId, warehouseId, initialPhysical: 10m);
        var os = await CreateBaseOpticalOrderAsync(ctx, tenantId, branchId, customerId, sellerId, product.Id);

        var (useCases, _) = CreateUseCases(ctx, tenantId, userId);

        var originalModel = os.Frame.Model; // RB5154

        var remakeRequest = new AddRemakeRequest(
            Version: os.Version,
            Sequence: 1,
            InspectionId: null,
            ReasonCode: "FRAME_QUEBRA",
            ResponsibleParty: RemakeResponsibleParty.STORE,
            CostAssignedTo: "Loja",
            LabSupplierId: null,
            AdditionalCost: 200m,
            Notes: "Haste quebrou durante aquecimento. Substituída por nova armação.",
            MaterialsToConsume: null,
            NewFrameModel: "RB5154-NOVA",
            NewFrameColor: "Preto Fosco",
            NewFrameBrand: "Ray-Ban"
        );

        await useCases.AddRemakeAsync(branchId, os.Id, remakeRequest, CancellationToken.None);

        using var verifyCtx = CreateContext();
        var updatedOs = await verifyCtx.OpticalServiceOrders
            .Include(x => x.EventLogs)
            .FirstAsync(x => x.Id == os.Id);

        // A armação atual da OS foi atualizada para a nova peça
        updatedOs.Frame.Model.Should().Be("RB5154-NOVA");
        updatedOs.Frame.Color.Should().Be("Preto Fosco");

        // O EventLog append-only preserva o histórico da refação com o motivo
        updatedOs.EventLogs.Should().Contain(e => e.Reason.Contains("FRAME_QUEBRA"));
    }

    [Fact]
    public async Task Test05_LaboratoryRemake_WithInsufficientStock_FailsClosed()
    {
        using var ctx = CreateContext();
        var (tenantId, branchId, customerId, sellerId, userId, warehouseId) = await SeedBaseDataAsync(ctx);
        var (product, _) = await SeedProductWithStockAsync(ctx, tenantId, branchId, warehouseId, initialPhysical: 0m); // SALDO ZERO!
        var os = await CreateBaseOpticalOrderAsync(ctx, tenantId, branchId, customerId, sellerId, product.Id);

        var (useCases, _) = CreateUseCases(ctx, tenantId, userId);

        var remakeRequest = new AddRemakeRequest(
            Version: os.Version,
            Sequence: 1,
            InspectionId: null,
            ReasonCode: "LENS_QUEBRA",
            ResponsibleParty: RemakeResponsibleParty.STORE,
            CostAssignedTo: "Loja",
            LabSupplierId: null,
            AdditionalCost: 100m,
            Notes: "Tentativa de baixa sem estoque",
            MaterialsToConsume: new List<RemakeMaterialItemRequest>
            {
                new RemakeMaterialItemRequest(product.Id, null, 1m, "LENS", "STORE")
            }
        );

        // Act & Assert: Deve lançar exceção fail-closed impedindo saldo físico negativo indevido
        var act = async () => await useCases.AddRemakeAsync(branchId, os.Id, remakeRequest, CancellationToken.None);
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Falha ao baixar estoque*");
    }

    [Fact]
    public async Task Test06_LaboratoryRemake_OCCConcurrency_RejectsStaleVersion()
    {
        using var ctx = CreateContext();
        var (tenantId, branchId, customerId, sellerId, userId, warehouseId) = await SeedBaseDataAsync(ctx);
        var (product, _) = await SeedProductWithStockAsync(ctx, tenantId, branchId, warehouseId, initialPhysical: 10m);
        var os = await CreateBaseOpticalOrderAsync(ctx, tenantId, branchId, customerId, sellerId, product.Id);

        var (useCases, _) = CreateUseCases(ctx, tenantId, userId);

        var staleVersion = os.Version - 1; // Versão desatualizada

        var remakeRequest = new AddRemakeRequest(
            Version: staleVersion,
            Sequence: 1,
            InspectionId: null,
            ReasonCode: "MONT_ERRO",
            ResponsibleParty: RemakeResponsibleParty.STORE,
            CostAssignedTo: "Loja",
            LabSupplierId: null,
            AdditionalCost: 50m,
            Notes: "Tentativa concorrente de remake com versão antiga"
        );

        var act = async () => await useCases.AddRemakeAsync(branchId, os.Id, remakeRequest, CancellationToken.None);
        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    [Fact]
    public async Task Test07_LaboratoryRemake_MultiTenantIsolation_RejectsCrossTenantAccess()
    {
        using var ctx = CreateContext();
        var (tenantIdA, branchIdA, customerId, sellerId, userIdA, warehouseIdA) = await SeedBaseDataAsync(ctx);
        var (product, _) = await SeedProductWithStockAsync(ctx, tenantIdA, branchIdA, warehouseIdA, initialPhysical: 10m);
        var os = await CreateBaseOpticalOrderAsync(ctx, tenantIdA, branchIdA, customerId, sellerId, product.Id);

        var tenantIdB = Guid.NewGuid(); // Outro Tenant tentando operar a OS de A
        var (useCasesB, _) = CreateUseCases(ctx, tenantIdB, Guid.NewGuid());

        var remakeRequest = new AddRemakeRequest(
            Version: os.Version,
            Sequence: 1,
            InspectionId: null,
            ReasonCode: "LENS_QUEBRA",
            ResponsibleParty: RemakeResponsibleParty.STORE,
            CostAssignedTo: "Loja",
            LabSupplierId: null,
            AdditionalCost: 100m,
            Notes: "Invasão cross-tenant"
        );

        var act = async () => await useCasesB.AddRemakeAsync(branchIdA, os.Id, remakeRequest, CancellationToken.None);
        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*Service order not found*");
    }

    [Fact]
    public async Task Test08_ServiceOrder_FullWorkflow_TransitionsCorrectlyToRemakeAndBackToLab()
    {
        using var ctx = CreateContext();
        var (tenantId, branchId, customerId, sellerId, userId, warehouseId) = await SeedBaseDataAsync(ctx);
        var (product, _) = await SeedProductWithStockAsync(ctx, tenantId, branchId, warehouseId, initialPhysical: 10m);
        var os = await CreateBaseOpticalOrderAsync(ctx, tenantId, branchId, customerId, sellerId, product.Id);
        // Reset status para DRAFT especificamente no Test08 para testar a máquina de estados completa desde o início
        typeof(OpticalServiceOrder).GetProperty(nameof(OpticalServiceOrder.Status))?.SetValue(os, ServiceOrderStatus.DRAFT);
        
        var supplierId = Guid.NewGuid();
        var supplier = new Supplier
        {
            TenantId = tenantId,
            Name = "Laboratorio Oftalmico Central",
            Document = "11222333000199",
            SupplierType = "LABORATORY"
        };
        typeof(BaseEntity).GetProperty("Id")?.SetValue(supplier, supplierId);
        ctx.Suppliers.Add(supplier);
        await ctx.SaveChangesAsync();

        var (useCases, _) = CreateUseCases(ctx, tenantId, userId);

        // 1. DRAFT -> READY_FOR_LAB
        await useCases.TransitionToReadyForLabAsync(branchId, os.Id, os.Version, CancellationToken.None);
        
        using var ctx2 = CreateContext();
        var osState2 = await ctx2.OpticalServiceOrders.FirstAsync(x => x.Id == os.Id);
        osState2.Status.Should().Be(ServiceOrderStatus.READY_FOR_LAB);

        // 2. READY_FOR_LAB -> SENT_TO_LAB
        await useCases.TransitionToSendToLabAsync(branchId, os.Id, osState2.Version, supplierId, "EXT-12345", CancellationToken.None);

        using var ctx3 = CreateContext();
        var osState3 = await ctx3.OpticalServiceOrders.FirstAsync(x => x.Id == os.Id);
        osState3.Status.Should().Be(ServiceOrderStatus.SENT_TO_LAB);

        // 3. SENT_TO_LAB -> RECEIVED_FROM_LAB
        await useCases.TransitionToReceiveFromLabAsync(branchId, os.Id, osState3.Version, CancellationToken.None);

        using var ctx4 = CreateContext();
        var osState4 = await ctx4.OpticalServiceOrders.FirstAsync(x => x.Id == os.Id);
        osState4.Status.Should().Be(ServiceOrderStatus.RECEIVED_FROM_LAB);

        // 4. RECEIVED_FROM_LAB -> IN_INSPECTION
        await useCases.TransitionToInspectionAsync(branchId, os.Id, osState4.Version, CancellationToken.None);

        using var ctx5 = CreateContext();
        var osState5 = await ctx5.OpticalServiceOrders.FirstAsync(x => x.Id == os.Id);
        osState5.Status.Should().Be(ServiceOrderStatus.IN_INSPECTION);

        // 5. IN_INSPECTION -> REMAKE (com material de estoque consumido)
        var remakeRequest = new AddRemakeRequest(
            Version: osState5.Version,
            Sequence: 1,
            InspectionId: null,
            ReasonCode: "LENS_QUEBRA",
            ResponsibleParty: RemakeResponsibleParty.STORE,
            CostAssignedTo: "Loja",
            LabSupplierId: null,
            AdditionalCost: 100m,
            Notes: "Quebra na conferência de montagem",
            MaterialsToConsume: new List<RemakeMaterialItemRequest>
            {
                new RemakeMaterialItemRequest(product.Id, null, 1m, "LENS", "STORE")
            }
        );
        await useCases.AddRemakeAsync(branchId, os.Id, remakeRequest, CancellationToken.None);

        using var ctx6 = CreateContext();
        var osState6 = await ctx6.OpticalServiceOrders.FirstAsync(x => x.Id == os.Id);
        osState6.Status.Should().Be(ServiceOrderStatus.REMAKE);

        // 6. REMAKE -> READY_FOR_LAB (Retorno ao fluxo de laboratório)
        await useCases.TransitionToReadyForLabAsync(branchId, os.Id, osState6.Version, CancellationToken.None);

        using var ctx7 = CreateContext();
        var finalOs = await ctx7.OpticalServiceOrders.FirstAsync(x => x.Id == os.Id);
        finalOs.Status.Should().Be(ServiceOrderStatus.READY_FOR_LAB);
    }

    [Fact]
    public async Task Test09_ConcurrentRemakeRequests_SerializesUnderLockAndDoesNotDuplicateKardex()
    {
        // LAB-08-01: Dois operadores em caixas ou filiais diferentes tentam registrar refação simultaneamente sobre a mesma OS
        // O controle de concorrência (OCC via ConcurrencyCheck em Version) deve permitir apenas 1 requisição e rejeitar a segunda com erro de concorrência.
        // O estoque no Kardex deve sofrer exatamente uma baixa (de 10 para 9), nunca dupla baixa.
        using var ctx = CreateContext();
        var (tenantId, branchId, customerId, sellerId, userId, warehouseId) = await SeedBaseDataAsync(ctx);
        var (product, _) = await SeedProductWithStockAsync(ctx, tenantId, branchId, warehouseId, initialPhysical: 10m);
        var os = await CreateBaseOpticalOrderAsync(ctx, tenantId, branchId, customerId, sellerId, product.Id);

        using var ctxA = CreateContext();
        using var ctxB = CreateContext();

        var (useCasesA, _) = CreateUseCases(ctxA, tenantId, userId);
        var (useCasesB, _) = CreateUseCases(ctxB, tenantId, userId);

        var remakeReqA = new AddRemakeRequest(
            Version: os.Version,
            Sequence: 1,
            InspectionId: null,
            ReasonCode: "LENS_QUEBRA",
            ResponsibleParty: RemakeResponsibleParty.STORE,
            CostAssignedTo: "Loja",
            LabSupplierId: null,
            AdditionalCost: 100m,
            Notes: "Operador A",
            MaterialsToConsume: new List<RemakeMaterialItemRequest>
            {
                new RemakeMaterialItemRequest(product.Id, null, 1m, "LENS", "STORE")
            }
        );

        var remakeReqB = new AddRemakeRequest(
            Version: os.Version,
            Sequence: 1,
            InspectionId: null,
            ReasonCode: "LENS_QUEBRA",
            ResponsibleParty: RemakeResponsibleParty.STORE,
            CostAssignedTo: "Loja",
            LabSupplierId: null,
            AdditionalCost: 100m,
            Notes: "Operador B",
            MaterialsToConsume: new List<RemakeMaterialItemRequest>
            {
                new RemakeMaterialItemRequest(product.Id, null, 1m, "LENS", "STORE")
            }
        );

        var barrier = new Barrier(2);
        var successes = new System.Collections.Concurrent.ConcurrentBag<bool>();
        var errors = new System.Collections.Concurrent.ConcurrentBag<Exception>();

        var taskA = Task.Run(async () =>
        {
            barrier.SignalAndWait();
            try
            {
                await useCasesA.AddRemakeAsync(branchId, os.Id, remakeReqA, CancellationToken.None);
                successes.Add(true);
            }
            catch (Exception ex)
            {
                errors.Add(ex);
            }
        });

        var taskB = Task.Run(async () =>
        {
            barrier.SignalAndWait();
            try
            {
                await useCasesB.AddRemakeAsync(branchId, os.Id, remakeReqB, CancellationToken.None);
                successes.Add(true);
            }
            catch (Exception ex)
            {
                errors.Add(ex);
            }
        });

        await Task.WhenAll(taskA, taskB);

        // Exatamente UMA operação de refação deve ser bem-sucedida
        successes.Should().HaveCount(1, "duas tentativas concorrentes com a mesma versão base devem aprovar exatamente uma requisição");
        errors.Should().HaveCount(1, "a operação concorrente com versão obsoleta deve ser rejeitada por OCC");

        // Verificar o saldo físico no Kardex: deve ter baixado exatamente 1 unidade (10 -> 9)
        using var verifyCtx = CreateContext();
        var balance = await verifyCtx.StockBalances.FirstAsync(b => b.ProductId == product.Id && b.WarehouseId == warehouseId);
        balance.PhysicalQuantity.Should().Be(9m, "o estoque deve ser debitado estritamente uma única vez");

        var movements = await verifyCtx.StockMovements
            .Where(m => m.ProductId == product.Id && m.MovementType == StockMovementTypes.RemakeOut)
            .ToListAsync();
        movements.Should().HaveCount(1, "deve existir exatamente uma movimentação física de RemakeOut");
    }

    [Fact]
    public async Task Test10_MultipleSequentialRemakes_TrackDistinctMovementsWithCorrectReference()
    {
        // LAB-08-01: Uma mesma OS sofre duas refações legítimas sequenciais (Remake #1 e Remake #2).
        // Cada movimentação de estoque deve possuir ReferenceId exclusivo vinculado ao Id do Remake correspondente.
        using var ctx = CreateContext();
        var (tenantId, branchId, customerId, sellerId, userId, warehouseId) = await SeedBaseDataAsync(ctx);
        var (product, _) = await SeedProductWithStockAsync(ctx, tenantId, branchId, warehouseId, initialPhysical: 10m);
        var os = await CreateBaseOpticalOrderAsync(ctx, tenantId, branchId, customerId, sellerId, product.Id);

        var (useCases, _) = CreateUseCases(ctx, tenantId, userId);

        // 1. Primeira refação
        var remake1 = new AddRemakeRequest(
            Version: os.Version,
            Sequence: 1,
            InspectionId: null,
            ReasonCode: "LENS_QUEBRA",
            ResponsibleParty: RemakeResponsibleParty.STORE,
            CostAssignedTo: "Loja",
            LabSupplierId: null,
            AdditionalCost: 100m,
            Notes: "Primeira quebra",
            MaterialsToConsume: new List<RemakeMaterialItemRequest>
            {
                new RemakeMaterialItemRequest(product.Id, null, 1m, "LENS", "STORE")
            }
        );
        await useCases.AddRemakeAsync(branchId, os.Id, remake1, CancellationToken.None);

        using var ctxCheck1 = CreateContext();
        var osAfter1 = await ctxCheck1.OpticalServiceOrders
            .Include(x => x.Remakes)
            .FirstAsync(x => x.Id == os.Id);

        // Voltar para IN_INSPECTION para simular nova reprovação
        typeof(OpticalServiceOrder).GetProperty(nameof(OpticalServiceOrder.Status))?.SetValue(osAfter1, ServiceOrderStatus.IN_INSPECTION);
        await ctxCheck1.SaveChangesAsync();

        // 2. Segunda refação legítima na mesma OS
        var (useCases2, _) = CreateUseCases(ctxCheck1, tenantId, userId);
        var remake2 = new AddRemakeRequest(
            Version: osAfter1.Version,
            Sequence: 2,
            InspectionId: null,
            ReasonCode: "DEFEITO_MONTAGEM",
            ResponsibleParty: RemakeResponsibleParty.STORE,
            CostAssignedTo: "Loja",
            LabSupplierId: null,
            AdditionalCost: 120m,
            Notes: "Segunda refação por desalinhamento",
            MaterialsToConsume: new List<RemakeMaterialItemRequest>
            {
                new RemakeMaterialItemRequest(product.Id, null, 1m, "LENS", "STORE")
            }
        );
        await useCases2.AddRemakeAsync(branchId, os.Id, remake2, CancellationToken.None);

        // Verificar resultados no banco
        using var verifyCtx = CreateContext();
        var finalOs = await verifyCtx.OpticalServiceOrders
            .Include(x => x.Remakes)
            .FirstAsync(x => x.Id == os.Id);

        finalOs.Remakes.Should().HaveCount(2);

        var movements = await verifyCtx.StockMovements
            .Where(m => m.ProductId == product.Id && m.MovementType == StockMovementTypes.RemakeOut)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync();

        movements.Should().HaveCount(2, "duas refações legítimas geram duas movimentações físicas");
        var sortedRemakes = finalOs.Remakes.OrderBy(r => r.StartedAt).ToList();
        var remake1Entity = sortedRemakes[0];
        var remake2Entity = sortedRemakes[1];

        movements[0].ReferenceId.Should().Be(os.Id);
        movements[0].CorrelationId.Should().Be($"REMAKE-{remake1Entity.Id}");
        movements[0].PostingId.Should().Be($"REMAKE-{os.Id}-1-{product.Id}");

        movements[1].ReferenceId.Should().Be(os.Id);
        movements[1].CorrelationId.Should().Be($"REMAKE-{remake2Entity.Id}");
        movements[1].PostingId.Should().Be($"REMAKE-{os.Id}-2-{product.Id}");

        // Saldo final deve ser 8 (10 - 1 - 1)
        var balance = await verifyCtx.StockBalances.FirstAsync(b => b.ProductId == product.Id && b.WarehouseId == warehouseId);
        balance.PhysicalQuantity.Should().Be(8m);
    }
}
