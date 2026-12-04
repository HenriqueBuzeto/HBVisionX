using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OticaSaas.Api.Services;
using OticaSaas.Application.Modules.Sales.DTOs;
using OticaSaas.Application.Services;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums.OS;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Infrastructure.Services.OS;
using Xunit;

namespace OticaSaas.Api.Tests.Domain.Sales;

public class SaleToOpticalServiceOrderIntegrationTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public SaleToOpticalServiceOrderIntegrationTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    private SaleCompletionService CreateService(AppDbContext context)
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

    [Fact]
    public async Task CompleteAsync_OpticalSaleWithValidPrescription_AtomicallyPersistsOpticalServiceOrder()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var prescriptionId = Guid.NewGuid();
        var frameProductId = Guid.NewGuid();
        var lensProductId = Guid.NewGuid();
        var cashSessionId = Guid.NewGuid();
        var saleId = Guid.NewGuid();

        using (var setupCtx = _fixture.CreateContext())
        {
            await PostgresTestBase.SeedRequiredRelationsAsync(setupCtx, tenantId, branchId);

            // Standard Active Warehouse for strict stock deduction
            var warehouseId = Guid.NewGuid();
            setupCtx.Warehouses.Add(new Warehouse
            {
                Id = warehouseId,
                TenantId = tenantId,
                BranchId = branchId,
                Name = "DepÃƒÂ³sito Principal",
                Type = "STANDARD",
                IsActive = true
            });

            // User
            setupCtx.Users.Add(new User
            {
                Id = userId,
                TenantId = tenantId,
                Email = $"seller_{Guid.NewGuid():N}@otica.com",
                Name = "Vendedor Ãƒâ€œptico",
                PasswordHash = "hash"
            });

            // SellerProfile
            setupCtx.SellerProfiles.Add(new SellerProfile
            {
                TenantId = tenantId,
                UserId = userId,
                Role = "Vendedor SÃƒÂªnior",
                Status = "active"
            });

            // Customer
            setupCtx.Customers.Add(new Customer
            {
                Id = customerId,
                TenantId = tenantId,
                OriginBranchId = branchId,
                Name = "Cliente Ãƒâ€œptico Integral",
                Cpf = "12345678901"
            });

            // Prescription
            var rx = new CustomerOpticalPrescription
            {
                Id = prescriptionId,
                TenantId = tenantId,
                CustomerId = customerId,
                PrescriptionDate = DateOnly.FromDateTime(DateTime.UtcNow),
                PrescriberName = "Dr. Oftalmologista",
                PrescriberRegistration = "CRM-12345",
                Notes = "Uso contÃƒÂ­nuo anti-reflexo",
                RightEye = new OpticalEyePrescription(-1.50m, -0.50m, 90, 0m),
                LeftEye = new OpticalEyePrescription(-1.75m, -0.75m, 85, 0m),
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId
            };
            setupCtx.CustomerOpticalPrescriptions.Add(rx);

            // Frame Product
            setupCtx.Products.Add(new Product
            {
                Id = frameProductId,
                TenantId = tenantId,
                Name = "ArmaÃƒÂ§ÃƒÂ£o RayBan Aviator",
                Sku = "RB-3025-GOLD",
                ProductType = "frame"
            });
            setupCtx.Frames.Add(new Frame
            {
                TenantId = tenantId,
                ProductId = frameProductId,
                Model = "Aviator ClÃƒÂ¡ssico",
                Color = "Dourado",
                Material = "Metal",
                EyeSize = 58m,
                Bridge = 14m,
                Temple = 135m
            });
            setupCtx.StockBalances.Add(new StockBalance
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                ProductId = frameProductId,
                PhysicalQuantity = 10m,
                ReservedQuantity = 0m,
                LegacyInConditionalQuantity = 0m,
                BlockedQuantity = 0m,
                AverageCost = 250m
            });

            // Lens Product
            setupCtx.Products.Add(new Product
            {
                Id = lensProductId,
                TenantId = tenantId,
                Name = "Lente Crizal Sapphire 1.67",
                Sku = "CRZ-SAPH-167",
                ProductType = "lens"
            });
            setupCtx.StockBalances.Add(new StockBalance
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                ProductId = lensProductId,
                PhysicalQuantity = 20m,
                ReservedQuantity = 0m,
                LegacyInConditionalQuantity = 0m,
                BlockedQuantity = 0m,
                AverageCost = 350m
            });

            // Cash Session Open
            setupCtx.CashSessions.Add(new CashSession
            {
                Id = cashSessionId,
                TenantId = tenantId,
                BranchId = branchId,
                Status = "open",
                OpenedAt = DateTimeOffset.UtcNow,
                OpenedBy = userId,
                OpeningAmount = 1000m
            });

            // Draft Sale
            var sale = new Sale
            {
                Id = saleId,
                TenantId = tenantId,
                BranchId = branchId,
                CustomerId = customerId,
                SellerUserId = userId,
                CashSessionId = cashSessionId,
                CustomerOpticalPrescriptionId = prescriptionId,
                Status = "draft",
                Type = "sale",
                SubtotalAmount = 1400m,
                DiscountAmount = 100m,
                TotalAmount = 1300m
            };

            sale.Items.Add(new SaleItem
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                SaleId = saleId,
                ProductId = frameProductId,
                Description = "ArmaÃƒÂ§ÃƒÂ£o RayBan Aviator",
                Quantity = 1m,
                UnitPrice = 600m,
                DiscountValue = 50m,
                LineTotal = 550m
            });

            sale.Items.Add(new SaleItem
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                SaleId = saleId,
                ProductId = lensProductId,
                Description = "Lente Crizal Sapphire 1.67",
                Quantity = 2m,
                UnitPrice = 400m,
                DiscountValue = 50m,
                LineTotal = 750m
            });

            setupCtx.Sales.Add(sale);

            // Payments covering total
            setupCtx.SalePayments.Add(new SalePayment
            {
                TenantId = tenantId,
                BranchId = branchId,
                CashSessionId = cashSessionId,
                SaleId = saleId,
                Method = "pix",
                Amount = 1300m,
                PaidAt = DateTimeOffset.UtcNow,
                CreatedAt = DateTimeOffset.UtcNow
            });

            await setupCtx.SaveChangesAsync();
        }

        // Act
        using (var actCtx = _fixture.CreateContext())
        {
            var service = CreateService(actCtx);
            var completedSale = await service.CompleteAsync(
                tenantId,
                userId,
                saleId,
                new CompleteSaleDto
                {
                    IdempotencyKey = $"IDEMP_{saleId:N}",
                    SaleNumber = "VEN-TEST-001"
                },
                CancellationToken.None
            );

            completedSale.Status.Should().Be("completed");
            completedSale.OpticalServiceRequired.Should().BeTrue();
            completedSale.OpticalDataStatus.Should().Be("complete");
        }

        // Assert: OS Real Persistida no PostgreSQL
        using (var assertCtx = _fixture.CreateContext())
        {
            var persistedSale = await assertCtx.Sales.FirstOrDefaultAsync(s => s.Id == saleId);
            persistedSale.Should().NotBeNull();
            persistedSale!.OpticalDataStatus.Should().Be("complete");
            persistedSale.OpticalServiceRequired.Should().BeTrue();

            var osList = await assertCtx.OpticalServiceOrders
                .Include(o => o.Items)
                .Include(o => o.EventLogs)
                .Where(o => o.TenantId == tenantId && o.SaleId == saleId)
                .ToListAsync();

            osList.Should().HaveCount(1, "exatamente 1 Ordem de ServiÃƒÂ§o fÃƒÂ­sica deve ser persistida para a venda");
            var os = osList.First();

            os.OrderNumber.Should().StartWith("OS-");
            os.CustomerId.Should().Be(customerId);
            os.BranchId.Should().Be(branchId);
            os.SaleId.Should().Be(saleId);
            os.Status.Should().Be(ServiceOrderStatus.DRAFT);
            os.NetAmount.Should().Be(1300m);
            os.GrossAmount.Should().Be(1400m);
            os.DiscountAmount.Should().Be(100m);

            // PrescriÃƒÂ§ÃƒÂ£o snapshot imutÃƒÂ¡vel
            os.PrescriptionSnapshot.Should().NotBeNull();
            os.PrescriptionSnapshot.PrescriberName.Should().Be("Dr. Oftalmologista");
            os.PrescriptionSnapshot.RightEye.Sphere.Should().Be(-1.50m);
            os.PrescriptionSnapshot.LeftEye.Sphere.Should().Be(-1.75m);

            // Frame snapshot
            os.Frame.Should().NotBeNull();
            os.Frame.Source.Should().Be(FrameSource.CATALOG);
            os.Frame.ProductId.Should().Be(frameProductId);
            os.Frame.Model.Should().Be("Aviator ClÃƒÂ¡ssico");

            // ServiceOrderItems
            os.Items.Should().HaveCount(2);

            // Auditoria e EventLogs
            os.EventLogs.Should().NotBeEmpty();

            // Estoque nÃƒÂ£o sofreu dupla baixa: apenas a movimentaÃƒÂ§ÃƒÂ£o da venda existe
            var frameBalance = await assertCtx.StockBalances.FirstAsync(b => b.ProductId == frameProductId && b.BranchId == branchId);
            frameBalance.PhysicalQuantity.Should().Be(9m, "1 unidade de armaÃƒÂ§ÃƒÂ£o baixada uma ÃƒÂºnica vez");

            var stockMovements = await assertCtx.StockMovements.Where(m => m.ReferenceId == saleId).ToListAsync();
            stockMovements.Should().HaveCount(2, "apenas os 2 movimentos da venda (armaÃƒÂ§ÃƒÂ£o e lente) foram criados");
        }
    }

    [Fact]
    public async Task CompleteAsync_SameIdempotencyKey_IsIdempotentAndDoesNotDuplicateOS()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var prescriptionId = Guid.NewGuid();
        var frameProductId = Guid.NewGuid();
        var cashSessionId = Guid.NewGuid();
        var saleId = Guid.NewGuid();
        var idempotencyKey = $"RETRY_KEY_{Guid.NewGuid():N}";

        using (var setupCtx = _fixture.CreateContext())
        {
            await PostgresTestBase.SeedRequiredRelationsAsync(setupCtx, tenantId, branchId);

            // Standard Active Warehouse for strict stock deduction
            var warehouseId = Guid.NewGuid();
            setupCtx.Warehouses.Add(new Warehouse
            {
                Id = warehouseId,
                TenantId = tenantId,
                BranchId = branchId,
                Name = "DepÃƒÂ³sito Principal",
                Type = "STANDARD",
                IsActive = true
            });

            setupCtx.Users.Add(new User { Id = userId, TenantId = tenantId, Email = $"user_{Guid.NewGuid():N}@o.com", Name = "User", PasswordHash = "h" });
            setupCtx.SellerProfiles.Add(new SellerProfile { TenantId = tenantId, UserId = userId, Role = "Vendedor", Status = "active" });
            setupCtx.Customers.Add(new Customer { Id = customerId, TenantId = tenantId, Name = "Cliente Teste", Cpf = "11122233344" });
            setupCtx.CustomerOpticalPrescriptions.Add(new CustomerOpticalPrescription
            {
                Id = prescriptionId,
                TenantId = tenantId,
                CustomerId = customerId,
                PrescriptionDate = DateOnly.FromDateTime(DateTime.UtcNow),
                PrescriberName = "MÃƒÂ©dico",
                RightEye = new OpticalEyePrescription(0m, 0m, null, 0m),
                LeftEye = new OpticalEyePrescription(0m, 0m, null, 0m),
                IsActive = true
            });

            setupCtx.Products.Add(new Product { Id = frameProductId, TenantId = tenantId, Name = "ArmaÃƒÂ§ÃƒÂ£o Teste", Sku = "ARM-1", ProductType = "frame" });
            setupCtx.StockBalances.Add(new StockBalance { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId,
                WarehouseId = warehouseId, ProductId = frameProductId, PhysicalQuantity = 5m, AverageCost = 100m });

            setupCtx.CashSessions.Add(new CashSession { Id = cashSessionId, TenantId = tenantId, BranchId = branchId, Status = "open", OpenedAt = DateTimeOffset.UtcNow, OpenedBy = userId, OpeningAmount = 500m });

            var sale = new Sale
            {
                Id = saleId,
                TenantId = tenantId,
                BranchId = branchId,
                CustomerId = customerId,
                SellerUserId = userId,
                CashSessionId = cashSessionId,
                CustomerOpticalPrescriptionId = prescriptionId,
                Status = "draft",
                Type = "sale",
                SubtotalAmount = 300m,
                TotalAmount = 300m
            };
            sale.Items.Add(new SaleItem { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId, SaleId = saleId, ProductId = frameProductId, Description = "ArmaÃƒÂ§ÃƒÂ£o", Quantity = 1m, UnitPrice = 300m, LineTotal = 300m });
            setupCtx.Sales.Add(sale);
            setupCtx.SalePayments.Add(new SalePayment { TenantId = tenantId, BranchId = branchId, CashSessionId = cashSessionId, SaleId = saleId, Method = "cash", Amount = 300m, PaidAt = DateTimeOffset.UtcNow });

            await setupCtx.SaveChangesAsync();
        }

        // Act 1: Primeira chamada
        using (var ctx1 = _fixture.CreateContext())
        {
            var service1 = CreateService(ctx1);
            var res1 = await service1.CompleteAsync(tenantId, userId, saleId, new CompleteSaleDto { IdempotencyKey = idempotencyKey }, CancellationToken.None);
            res1.Status.Should().Be("completed");
        }

        // Act 2: Retry imediato com a mesma chave (ex: timeout de rede ou duplo clique)
        using (var ctx2 = _fixture.CreateContext())
        {
            var service2 = CreateService(ctx2);
            var res2 = await service2.CompleteAsync(tenantId, userId, saleId, new CompleteSaleDto { IdempotencyKey = idempotencyKey }, CancellationToken.None);
            res2.Status.Should().Be("completed");
        }

        // Assert: Nenhuma OS duplicada, nenhuma baixa duplicada
        using (var verifyCtx = _fixture.CreateContext())
        {
            var osCount = await verifyCtx.OpticalServiceOrders.CountAsync(o => o.TenantId == tenantId && o.SaleId == saleId);
            osCount.Should().Be(1, "o retry com mesma chave de idempotÃƒÂªncia NÃƒÆ’O deve gerar duplicidade de OS");

            var stockBalance = await verifyCtx.StockBalances.FirstAsync(b => b.ProductId == frameProductId && b.BranchId == branchId);
            stockBalance.PhysicalQuantity.Should().Be(4m, "o retry NÃƒÆ’O deve provocar dupla baixa de estoque");
        }
    }

    [Fact]
    public async Task CompleteAsync_OpticalSaleWithoutPrescription_ExplicitlyMarksPendingPrescriptionAndDoesNotCreateFakeOS()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var frameProductId = Guid.NewGuid();
        var cashSessionId = Guid.NewGuid();
        var saleId = Guid.NewGuid();

        using (var setupCtx = _fixture.CreateContext())
        {
            await PostgresTestBase.SeedRequiredRelationsAsync(setupCtx, tenantId, branchId);

            // Standard Active Warehouse for strict stock deduction
            var warehouseId = Guid.NewGuid();
            setupCtx.Warehouses.Add(new Warehouse
            {
                Id = warehouseId,
                TenantId = tenantId,
                BranchId = branchId,
                Name = "DepÃƒÂ³sito Principal",
                Type = "STANDARD",
                IsActive = true
            });

            setupCtx.Users.Add(new User { Id = userId, TenantId = tenantId, Email = $"user_{Guid.NewGuid():N}@o.com", Name = "User", PasswordHash = "h" });
            setupCtx.Customers.Add(new Customer { Id = customerId, TenantId = tenantId, Name = "Cliente Sem Receita", Cpf = "55566677788" });
            setupCtx.Products.Add(new Product { Id = frameProductId, TenantId = tenantId, Name = "ArmaÃƒÂ§ÃƒÂ£o de Sol", Sku = "SOL-01", ProductType = "frame" });
            setupCtx.StockBalances.Add(new StockBalance { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId,
                WarehouseId = warehouseId, ProductId = frameProductId, PhysicalQuantity = 5m, AverageCost = 50m });
            setupCtx.CashSessions.Add(new CashSession { Id = cashSessionId, TenantId = tenantId, BranchId = branchId, Status = "open", OpenedAt = DateTimeOffset.UtcNow, OpenedBy = userId, OpeningAmount = 200m });

            var sale = new Sale
            {
                Id = saleId,
                TenantId = tenantId,
                BranchId = branchId,
                CustomerId = customerId,
                SellerUserId = userId,
                CashSessionId = cashSessionId,
                CustomerOpticalPrescriptionId = null, // Sem receita!
                Status = "draft",
                Type = "sale",
                SubtotalAmount = 150m,
                TotalAmount = 150m
            };
            sale.Items.Add(new SaleItem { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId, SaleId = saleId, ProductId = frameProductId, Description = "ArmaÃƒÂ§ÃƒÂ£o", Quantity = 1m, UnitPrice = 150m, LineTotal = 150m });
            setupCtx.Sales.Add(sale);
            setupCtx.SalePayments.Add(new SalePayment { TenantId = tenantId, BranchId = branchId, CashSessionId = cashSessionId, SaleId = saleId, Method = "pix", Amount = 150m, PaidAt = DateTimeOffset.UtcNow });

            await setupCtx.SaveChangesAsync();
        }

        // Act
        using (var actCtx = _fixture.CreateContext())
        {
            var service = CreateService(actCtx);
            var completed = await service.CompleteAsync(tenantId, userId, saleId, new CompleteSaleDto { IdempotencyKey = $"PENDING_{saleId:N}" }, CancellationToken.None);
            completed.OpticalServiceRequired.Should().BeTrue();
            completed.OpticalDataStatus.Should().Be("pending_prescription");
        }

        // Assert: Nenhuma OS fictÃƒÂ­cia criada
        using (var assertCtx = _fixture.CreateContext())
        {
            var osCount = await assertCtx.OpticalServiceOrders.CountAsync(o => o.TenantId == tenantId && o.SaleId == saleId);
            osCount.Should().Be(0, "venda ÃƒÂ³ptica sem receita NÃƒÆ’O deve gerar OS fictÃƒÂ­cia; deve explicitar a pendÃƒÂªncia de receita");

            var saleInDb = await assertCtx.Sales.FirstAsync(s => s.Id == saleId);
            saleInDb.OpticalDataStatus.Should().Be("pending_prescription");
            saleInDb.OpticalServiceRequired.Should().BeTrue();
        }
    }

    [Fact]
    public async Task CompleteAsync_PureAccessorySale_MarksNotRequiredAndDoesNotCreateOS()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var accProductId = Guid.NewGuid();
        var cashSessionId = Guid.NewGuid();
        var saleId = Guid.NewGuid();

        using (var setupCtx = _fixture.CreateContext())
        {
            await PostgresTestBase.SeedRequiredRelationsAsync(setupCtx, tenantId, branchId);

            // Standard Active Warehouse for strict stock deduction
            var warehouseId = Guid.NewGuid();
            setupCtx.Warehouses.Add(new Warehouse
            {
                Id = warehouseId,
                TenantId = tenantId,
                BranchId = branchId,
                Name = "DepÃƒÂ³sito Principal",
                Type = "STANDARD",
                IsActive = true
            });

            setupCtx.Users.Add(new User { Id = userId, TenantId = tenantId, Email = $"user_{Guid.NewGuid():N}@o.com", Name = "User", PasswordHash = "h" });
            setupCtx.Customers.Add(new Customer { Id = customerId, TenantId = tenantId, Name = "Cliente AcessÃƒÂ³rio", Cpf = "99988877766" });
            
            // AcessÃƒÂ³rio nÃƒÂ£o ÃƒÂ³ptico
            setupCtx.Products.Add(new Product { Id = accProductId, TenantId = tenantId, Name = "Flanela de Microfibra", Sku = "FLAN-01", ProductType = "accessory" });
            setupCtx.StockBalances.Add(new StockBalance { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId,
                WarehouseId = warehouseId, ProductId = accProductId, PhysicalQuantity = 50m, AverageCost = 5m });
            setupCtx.CashSessions.Add(new CashSession { Id = cashSessionId, TenantId = tenantId, BranchId = branchId, Status = "open", OpenedAt = DateTimeOffset.UtcNow, OpenedBy = userId, OpeningAmount = 200m });

            var sale = new Sale
            {
                Id = saleId,
                TenantId = tenantId,
                BranchId = branchId,
                CustomerId = customerId,
                SellerUserId = userId,
                CashSessionId = cashSessionId,
                Status = "draft",
                Type = "sale",
                SubtotalAmount = 25m,
                TotalAmount = 25m
            };
            sale.Items.Add(new SaleItem { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId, SaleId = saleId, ProductId = accProductId, Description = "Flanela", Quantity = 1m, UnitPrice = 25m, LineTotal = 25m });
            setupCtx.Sales.Add(sale);
            setupCtx.SalePayments.Add(new SalePayment { TenantId = tenantId, BranchId = branchId, CashSessionId = cashSessionId, SaleId = saleId, Method = "cash", Amount = 25m, PaidAt = DateTimeOffset.UtcNow });

            await setupCtx.SaveChangesAsync();
        }

        // Act
        using (var actCtx = _fixture.CreateContext())
        {
            var service = CreateService(actCtx);
            var completed = await service.CompleteAsync(tenantId, userId, saleId, new CompleteSaleDto { IdempotencyKey = $"ACC_{saleId:N}" }, CancellationToken.None);
            completed.OpticalServiceRequired.Should().BeFalse();
            completed.OpticalDataStatus.Should().Be("not_required");
        }

        // Assert: Nenhuma OS criada e status correto
        using (var assertCtx = _fixture.CreateContext())
        {
            var osCount = await assertCtx.OpticalServiceOrders.CountAsync(o => o.TenantId == tenantId && o.SaleId == saleId);
            osCount.Should().Be(0);

            var saleInDb = await assertCtx.Sales.FirstAsync(s => s.Id == saleId);
            saleInDb.OpticalServiceRequired.Should().BeFalse();
            saleInDb.OpticalDataStatus.Should().Be("not_required");
        }
    }

    [Fact]
    public async Task AttachPrescriptionAndGenerateOSAsync_WhenPrescriptionProvidedLater_AtomicallyCreatesOSAndResolvesPendingStatus()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var frameProductId = Guid.NewGuid();
        var prescriptionId = Guid.NewGuid();
        var cashSessionId = Guid.NewGuid();
        var saleId = Guid.NewGuid();

        using (var setupCtx = _fixture.CreateContext())
        {
            await PostgresTestBase.SeedRequiredRelationsAsync(setupCtx, tenantId, branchId);

            // Standard Active Warehouse for strict stock deduction
            var warehouseId = Guid.NewGuid();
            setupCtx.Warehouses.Add(new Warehouse
            {
                Id = warehouseId,
                TenantId = tenantId,
                BranchId = branchId,
                Name = "DepÃƒÂ³sito Principal",
                Type = "STANDARD",
                IsActive = true
            });

            setupCtx.Users.Add(new User { Id = userId, TenantId = tenantId, Email = $"user_{Guid.NewGuid():N}@o.com", Name = "User", PasswordHash = "h" });
            setupCtx.Customers.Add(new Customer { Id = customerId, TenantId = tenantId, Name = "Cliente PendÃƒÂªncia", Cpf = "11122233344" });
            setupCtx.Products.Add(new Product { Id = frameProductId, TenantId = tenantId, Name = "ArmaÃƒÂ§ÃƒÂ£o Ãƒâ€œptica", Sku = "ARM-01", ProductType = "frame" });
            setupCtx.StockBalances.Add(new StockBalance { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId,
                WarehouseId = warehouseId, ProductId = frameProductId, PhysicalQuantity = 10m, AverageCost = 100m });
            setupCtx.CashSessions.Add(new CashSession { Id = cashSessionId, TenantId = tenantId, BranchId = branchId, Status = "open", OpenedAt = DateTimeOffset.UtcNow, OpenedBy = userId, OpeningAmount = 500m });

            // Receita do cliente
            setupCtx.CustomerOpticalPrescriptions.Add(new CustomerOpticalPrescription
            {
                Id = prescriptionId,
                TenantId = tenantId,
                CustomerId = customerId,
                PrescriberName = "Dr. Oftalmo",
                PrescriptionDate = DateOnly.FromDateTime(DateTime.UtcNow),
                RightEye = new OpticalEyePrescription(-2.00m, -0.50m, 90, 0m),
                LeftEye = new OpticalEyePrescription(-2.25m, -0.75m, 85, 0m),
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId
            });

            // Venda concluÃƒÂ­da inicialmente SEM receita
            var sale = new Sale
            {
                Id = saleId,
                TenantId = tenantId,
                BranchId = branchId,
                CustomerId = customerId,
                SellerUserId = userId,
                CashSessionId = cashSessionId,
                CustomerOpticalPrescriptionId = null,
                Status = "draft",
                Type = "sale",
                SubtotalAmount = 300m,
                TotalAmount = 300m
            };
            sale.Items.Add(new SaleItem { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId, SaleId = saleId, ProductId = frameProductId, Description = "ArmaÃƒÂ§ÃƒÂ£o", Quantity = 1m, UnitPrice = 300m, LineTotal = 300m });
            setupCtx.Sales.Add(sale);
            setupCtx.SalePayments.Add(new SalePayment { TenantId = tenantId, BranchId = branchId, CashSessionId = cashSessionId, SaleId = saleId, Method = "cash", Amount = 300m, PaidAt = DateTimeOffset.UtcNow });

            await setupCtx.SaveChangesAsync();
        }

        // 1. Concluir a venda inicialmente sem receita -> Deve ficar pending_prescription e 0 OS
        using (var actCtx = _fixture.CreateContext())
        {
            var service = CreateService(actCtx);
            var completed = await service.CompleteAsync(tenantId, userId, saleId, new CompleteSaleDto { IdempotencyKey = $"LATE_{saleId:N}" }, CancellationToken.None);
            completed.OpticalDataStatus.Should().Be("pending_prescription");
            completed.OpticalServiceRequired.Should().BeTrue();
        }

        using (var verifyCtx = _fixture.CreateContext())
        {
            var osCountBefore = await verifyCtx.OpticalServiceOrders.CountAsync(o => o.TenantId == tenantId && o.SaleId == saleId);
            osCountBefore.Should().Be(0, "nenhuma OS deve existir antes do fornecimento da receita");
        }

        // 2. Recuperar a pendÃƒÂªncia: vincular receita ÃƒÂ  venda concluÃƒÂ­da -> Deve gerar a OS real atomicamente
        using (var recoverCtx = _fixture.CreateContext())
        {
            var service = CreateService(recoverCtx);
            var os = await service.AttachPrescriptionAndGenerateOSAsync(tenantId, userId, saleId, prescriptionId, CancellationToken.None);
            os.Should().NotBeNull();
            os.SaleId.Should().Be(saleId);
            os.CustomerId.Should().Be(customerId);
            os.PrescriptionSnapshot.Should().NotBeNull();
            os.PrescriptionSnapshot.RightEye.Sphere.Should().Be(-2.00m);
            os.Status.Should().Be(ServiceOrderStatus.DRAFT);
        }

        // 3. Assert final no PostgreSQL
        using (var assertCtx = _fixture.CreateContext())
        {
            var saleInDb = await assertCtx.Sales.FirstAsync(s => s.Id == saleId);
            saleInDb.OpticalDataStatus.Should().Be("complete", "status da venda agora deve estar 100% completo");
            saleInDb.CustomerOpticalPrescriptionId.Should().Be(prescriptionId);

            var osInDb = await assertCtx.OpticalServiceOrders
                .Include(o => o.Items)
                .SingleAsync(o => o.TenantId == tenantId && o.SaleId == saleId);
            osInDb.OrderNumber.Should().StartWith("OS-");
            osInDb.Items.Should().NotBeEmpty();
        }
    }

    [Fact]
    public async Task CompleteAsync_CrossSaleIdempotencyKeyReuse_ThrowsConflictAndDoesNotCorruptSecondSale()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var cashSessionId = Guid.NewGuid();
        var accProductId = Guid.NewGuid();
        var sale1Id = Guid.NewGuid();
        var sale2Id = Guid.NewGuid();
        var sharedKey = $"SHARED_IDEMP_{Guid.NewGuid():N}";

        using (var setupCtx = _fixture.CreateContext())
        {
            await PostgresTestBase.SeedRequiredRelationsAsync(setupCtx, tenantId, branchId);

            // Standard Active Warehouse for strict stock deduction
            var warehouseId = Guid.NewGuid();
            setupCtx.Warehouses.Add(new Warehouse
            {
                Id = warehouseId,
                TenantId = tenantId,
                BranchId = branchId,
                Name = "DepÃƒÂ³sito Principal",
                Type = "STANDARD",
                IsActive = true
            });

            setupCtx.Users.Add(new User { Id = userId, TenantId = tenantId, Email = $"user_{Guid.NewGuid():N}@o.com", Name = "User", PasswordHash = "h" });
            setupCtx.Customers.Add(new Customer { Id = customerId, TenantId = tenantId, Name = "Cliente Teste", Cpf = "44455566677" });
            setupCtx.Products.Add(new Product { Id = accProductId, TenantId = tenantId, Name = "AcessÃƒÂ³rio", Sku = "ACC-02", ProductType = "accessory" });
            setupCtx.StockBalances.Add(new StockBalance { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId,
                WarehouseId = warehouseId, ProductId = accProductId, PhysicalQuantity = 100m, AverageCost = 10m });
            setupCtx.CashSessions.Add(new CashSession { Id = cashSessionId, TenantId = tenantId, BranchId = branchId, Status = "open", OpenedAt = DateTimeOffset.UtcNow, OpenedBy = userId, OpeningAmount = 500m });

            // Venda 1
            var sale1 = new Sale { Id = sale1Id, TenantId = tenantId, BranchId = branchId, CustomerId = customerId, SellerUserId = userId, CashSessionId = cashSessionId, Status = "draft", Type = "sale", SubtotalAmount = 50m, TotalAmount = 50m };
            sale1.Items.Add(new SaleItem { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId, SaleId = sale1Id, ProductId = accProductId, Description = "AcessÃƒÂ³rio", Quantity = 1m, UnitPrice = 50m, LineTotal = 50m });
            setupCtx.Sales.Add(sale1);
            setupCtx.SalePayments.Add(new SalePayment { TenantId = tenantId, BranchId = branchId, CashSessionId = cashSessionId, SaleId = sale1Id, Method = "cash", Amount = 50m, PaidAt = DateTimeOffset.UtcNow });

            // Venda 2
            var sale2 = new Sale { Id = sale2Id, TenantId = tenantId, BranchId = branchId, CustomerId = customerId, SellerUserId = userId, CashSessionId = cashSessionId, Status = "draft", Type = "sale", SubtotalAmount = 50m, TotalAmount = 50m };
            sale2.Items.Add(new SaleItem { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId, SaleId = sale2Id, ProductId = accProductId, Description = "AcessÃƒÂ³rio", Quantity = 1m, UnitPrice = 50m, LineTotal = 50m });
            setupCtx.Sales.Add(sale2);
            setupCtx.SalePayments.Add(new SalePayment { TenantId = tenantId, BranchId = branchId, CashSessionId = cashSessionId, SaleId = sale2Id, Method = "cash", Amount = 50m, PaidAt = DateTimeOffset.UtcNow });

            await setupCtx.SaveChangesAsync();
        }

        // 1. Finalizar Venda 1 com sharedKey -> Sucesso
        using (var actCtx1 = _fixture.CreateContext())
        {
            var service = CreateService(actCtx1);
            var completed1 = await service.CompleteAsync(tenantId, userId, sale1Id, new CompleteSaleDto { IdempotencyKey = sharedKey }, CancellationToken.None);
            completed1.Status.Should().Be("completed");
        }

        // 2. Tentar finalizar Venda 2 com a MESMA sharedKey -> Deve lanÃƒÂ§ar InvalidOperationException
        using (var actCtx2 = _fixture.CreateContext())
        {
            var service = CreateService(actCtx2);
            var act = async () => await service.CompleteAsync(tenantId, userId, sale2Id, new CompleteSaleDto { IdempotencyKey = sharedKey }, CancellationToken.None);
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage($"*{sharedKey}*");
        }

        // 3. Confirmar no banco que Venda 2 continua em rascunho e nÃƒÂ£o foi corrompida nem consumiu estoque adicional
        using (var assertCtx = _fixture.CreateContext())
        {
            var sale2InDb = await assertCtx.Sales.FirstAsync(s => s.Id == sale2Id);
            sale2InDb.Status.Should().Be("draft");

            var stockMovements = await assertCtx.StockMovements.Where(m => m.ReferenceId == sale2Id).ToListAsync();
            stockMovements.Should().BeEmpty();
        }
    }

    [Fact]
    public async Task CompleteAsync_SimultaneousDoubleComplete_HandlesRaceConditionGracefullyWithoutDuplicates()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var cashSessionId = Guid.NewGuid();
        var accProductId = Guid.NewGuid();
        var saleId = Guid.NewGuid();
        var idempotencyKey = $"CONCURRENT_{saleId:N}";

        using (var setupCtx = _fixture.CreateContext())
        {
            await PostgresTestBase.SeedRequiredRelationsAsync(setupCtx, tenantId, branchId);

            // Standard Active Warehouse for strict stock deduction
            var warehouseId = Guid.NewGuid();
            setupCtx.Warehouses.Add(new Warehouse
            {
                Id = warehouseId,
                TenantId = tenantId,
                BranchId = branchId,
                Name = "DepÃƒÂ³sito Principal",
                Type = "STANDARD",
                IsActive = true
            });

            setupCtx.Users.Add(new User { Id = userId, TenantId = tenantId, Email = $"user_{Guid.NewGuid():N}@o.com", Name = "User", PasswordHash = "h" });
            setupCtx.Customers.Add(new Customer { Id = customerId, TenantId = tenantId, Name = "Cliente Concorrente", Cpf = "55566677788" });
            setupCtx.Products.Add(new Product { Id = accProductId, TenantId = tenantId, Name = "AcessÃƒÂ³rio", Sku = "ACC-03", ProductType = "accessory" });
            setupCtx.StockBalances.Add(new StockBalance { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId,
                WarehouseId = warehouseId, ProductId = accProductId, PhysicalQuantity = 100m, AverageCost = 10m });
            setupCtx.CashSessions.Add(new CashSession { Id = cashSessionId, TenantId = tenantId, BranchId = branchId, Status = "open", OpenedAt = DateTimeOffset.UtcNow, OpenedBy = userId, OpeningAmount = 500m });

            var sale = new Sale { Id = saleId, TenantId = tenantId, BranchId = branchId, CustomerId = customerId, SellerUserId = userId, CashSessionId = cashSessionId, Status = "draft", Type = "sale", SubtotalAmount = 50m, TotalAmount = 50m };
            sale.Items.Add(new SaleItem { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId, SaleId = saleId, ProductId = accProductId, Description = "AcessÃƒÂ³rio", Quantity = 1m, UnitPrice = 50m, LineTotal = 50m });
            setupCtx.Sales.Add(sale);
            setupCtx.SalePayments.Add(new SalePayment { TenantId = tenantId, BranchId = branchId, CashSessionId = cashSessionId, SaleId = saleId, Method = "cash", Amount = 50m, PaidAt = DateTimeOffset.UtcNow });

            await setupCtx.SaveChangesAsync();
        }

        // Act: Disparar duas requisiÃƒÂ§ÃƒÂµes simultÃƒÂ¢neas em contextos separados (simulando duplo clique concorrente na rede)
        var task1 = Task.Run(async () =>
        {
            using var ctx1 = _fixture.CreateContext();
            var service1 = CreateService(ctx1);
            return await service1.CompleteAsync(tenantId, userId, saleId, new CompleteSaleDto { IdempotencyKey = idempotencyKey }, CancellationToken.None);
        });

        var task2 = Task.Run(async () =>
        {
            using var ctx2 = _fixture.CreateContext();
            var service2 = CreateService(ctx2);
            return await service2.CompleteAsync(tenantId, userId, saleId, new CompleteSaleDto { IdempotencyKey = idempotencyKey }, CancellationToken.None);
        });

        var results = await Task.WhenAll(task1, task2);

        // Assert: Ambas as chamadas retornam a mesma venda finalizada sem lanÃƒÂ§ar exceÃƒÂ§ÃƒÂ£o nÃƒÂ£o tratada
        results[0].Status.Should().Be("completed");
        results[1].Status.Should().Be("completed");
        results[0].Id.Should().Be(saleId);
        results[1].Id.Should().Be(saleId);

        // No banco de dados: apenas 1 movimento de estoque foi efetuado e saldo reduzido exatamente 1 vez
        using (var assertCtx = _fixture.CreateContext())
        {
            var balance = await assertCtx.StockBalances.FirstAsync(b => b.ProductId == accProductId && b.BranchId == branchId);
            balance.PhysicalQuantity.Should().Be(99m, "estoque foi baixado exatamente uma vez mesmo sob duas requisiÃƒÂ§ÃƒÂµes simultÃƒÂ¢neas");

            var movements = await assertCtx.StockMovements.Where(m => m.ReferenceId == saleId).ToListAsync();
            movements.Should().HaveCount(1);

            var idempotencies = await assertCtx.SaleIdempotencies.Where(i => i.TenantId == tenantId && i.SaleId == saleId).ToListAsync();
            idempotencies.Should().HaveCount(1);
        }
    }

    [Fact]
    public async Task CompleteAsync_WhenTransactionFailsBeforeCommit_RollsBackAllEntitiesLeavingNoOrphans()
    {
        // Arrange: Configurar venda ÃƒÂ³ptica vÃƒÂ¡lida com receita
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var frameProductId = Guid.NewGuid();
        var prescriptionId = Guid.NewGuid();
        var cashSessionId = Guid.NewGuid();
        var saleId = Guid.NewGuid();
        var idempotencyKey = $"ROLLBACK_{saleId:N}";

        using (var setupCtx = _fixture.CreateContext())
        {
            await PostgresTestBase.SeedRequiredRelationsAsync(setupCtx, tenantId, branchId);

            // Standard Active Warehouse for strict stock deduction
            var warehouseId = Guid.NewGuid();
            setupCtx.Warehouses.Add(new Warehouse
            {
                Id = warehouseId,
                TenantId = tenantId,
                BranchId = branchId,
                Name = "DepÃƒÂ³sito Principal",
                Type = "STANDARD",
                IsActive = true
            });

            setupCtx.Users.Add(new User { Id = userId, TenantId = tenantId, Email = $"user_{Guid.NewGuid():N}@o.com", Name = "User", PasswordHash = "h" });
            setupCtx.Customers.Add(new Customer { Id = customerId, TenantId = tenantId, Name = "Cliente Rollback", Cpf = "77788899900" });
            setupCtx.Products.Add(new Product { Id = frameProductId, TenantId = tenantId, Name = "ArmaÃƒÂ§ÃƒÂ£o", Sku = "ARM-RB", ProductType = "frame" });
            setupCtx.StockBalances.Add(new StockBalance { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId,
                WarehouseId = warehouseId, ProductId = frameProductId, PhysicalQuantity = 10m, AverageCost = 100m });
            setupCtx.CashSessions.Add(new CashSession { Id = cashSessionId, TenantId = tenantId, BranchId = branchId, Status = "open", OpenedAt = DateTimeOffset.UtcNow, OpenedBy = userId, OpeningAmount = 500m });

            setupCtx.CustomerOpticalPrescriptions.Add(new CustomerOpticalPrescription
            {
                Id = prescriptionId,
                TenantId = tenantId,
                CustomerId = customerId,
                PrescriberName = "Dr. Oftalmo",
                PrescriptionDate = DateOnly.FromDateTime(DateTime.UtcNow),
                RightEye = new OpticalEyePrescription(-1.00m, 0m, null, 0m),
                LeftEye = new OpticalEyePrescription(-1.00m, 0m, null, 0m),
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId
            });

            var sale = new Sale
            {
                Id = saleId,
                TenantId = tenantId,
                BranchId = branchId,
                CustomerId = customerId,
                SellerUserId = userId,
                CashSessionId = cashSessionId,
                CustomerOpticalPrescriptionId = prescriptionId,
                Status = "draft",
                Type = "sale",
                SubtotalAmount = 200m,
                TotalAmount = 200m
            };
            sale.Items.Add(new SaleItem { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId, SaleId = saleId, ProductId = frameProductId, Description = "ArmaÃƒÂ§ÃƒÂ£o", Quantity = 1m, UnitPrice = 200m, LineTotal = 200m });
            setupCtx.Sales.Add(sale);
            setupCtx.SalePayments.Add(new SalePayment { TenantId = tenantId, BranchId = branchId, CashSessionId = cashSessionId, SaleId = saleId, Method = "cash", Amount = 200m, PaidAt = DateTimeOffset.UtcNow });

            await setupCtx.SaveChangesAsync();
        }

        // Simular falha forÃƒÂ§ando cancelamento de token durante a execuÃƒÂ§ÃƒÂ£o
        using (var actCtx = _fixture.CreateContext())
        {
            var service = CreateService(actCtx);
            using var cts = new CancellationTokenSource();
            cts.Cancel(); // Token jÃƒÂ¡ cancelado provoca OperationCanceledException dentro da transaÃƒÂ§ÃƒÂ£o antes do commit

            var act = async () => await service.CompleteAsync(tenantId, userId, saleId, new CompleteSaleDto { IdempotencyKey = idempotencyKey }, cts.Token);
            await act.Should().ThrowAsync<OperationCanceledException>();
        }

        // Assert: Garantir no PostgreSQL que NADA foi persistido ou alterado (Rollback limpo e total)
        using (var assertCtx = _fixture.CreateContext())
        {
            var saleInDb = await assertCtx.Sales.FirstAsync(s => s.Id == saleId);
            saleInDb.Status.Should().Be("draft", "status da venda deve continuar draft");
            saleInDb.OpticalDataStatus.Should().BeNull();

            var osCount = await assertCtx.OpticalServiceOrders.CountAsync(o => o.SaleId == saleId);
            osCount.Should().Be(0, "nenhuma OS deve ter sido commitada");

            var stockMovements = await assertCtx.StockMovements.Where(m => m.ReferenceId == saleId).ToListAsync();
            stockMovements.Should().BeEmpty("nenhuma movimentaÃƒÂ§ÃƒÂ£o de estoque deve ter sido persistida");

            var stockBalance = await assertCtx.StockBalances.FirstAsync(b => b.ProductId == frameProductId && b.BranchId == branchId);
            stockBalance.PhysicalQuantity.Should().Be(10m, "saldo fÃƒÂ­sico do estoque deve permanecer intocado em 10");

            var idempotency = await assertCtx.SaleIdempotencies.FirstOrDefaultAsync(i => i.IdempotencyKey == idempotencyKey);
            idempotency.Should().BeNull("registro de idempotÃƒÂªncia nÃƒÂ£o deve existir");
        }
    }
}
