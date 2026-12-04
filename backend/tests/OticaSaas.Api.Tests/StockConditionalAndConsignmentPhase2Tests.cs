using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Application.Features.Stock.Commands.Conditional;
using OticaSaas.Application.Features.Stock.Commands.Consignment;
using OticaSaas.Application.Services.Inventory;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests;

[Collection("Postgres collection")]
public class StockConditionalAndConsignmentPhase2Tests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public StockConditionalAndConsignmentPhase2Tests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task OpticalConditional_FullLifecycle_Dispatch_PartialReturn_And_SaleConversion_Without_Duplicate_Stock_Deduction()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        // 1. Setup Base: Filial, Depósito, Cliente e Produto com Saldo Inicial = 3 unidades
        using (var setupDb = _fixture.CreateContext())
        {
            setupDb.Tenants.Add(new Tenant { Id = tenantId, Name = "Tenant Condicional" });
            setupDb.Branches.Add(new Branch { Id = branchId, TenantId = tenantId, Name = "Ótica Matriz", Cnpj = "11222333000181" });
            setupDb.Warehouses.Add(new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "Depósito Principal", IsActive = true });
            setupDb.Customers.Add(new Customer { Id = customerId, TenantId = tenantId, Name = "Cliente Prova" });
            setupDb.Products.Add(new Product { Id = productId, TenantId = tenantId, Name = "Armação Ray-Ban Aviator", Sku = "RB-3025", ProductType = "frame" });
            await setupDb.SaveChangesAsync();
        }

        using (var initStockDb = _fixture.CreateContext())
        {
            var movService = new StockMovementService(initStockDb);
            await movService.AdjustPhysicalQuantityAsync(new StockAdjustmentRequestDto
            {
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                ProductId = productId,
                TargetPhysicalQuantity = 3,
                ReasonCode = "INITIAL_STOCK",
                PostingId = Guid.NewGuid().ToString()
            });
        }

        // Verifica saldo inicial: Physical = 3, Available = 3
        using (var verifyInitDb = _fixture.CreateContext())
        {
            var b = await verifyInitDb.StockBalances.SingleAsync(sb => sb.WarehouseId == warehouseId && sb.ProductId == productId);
            b.PhysicalQuantity.Should().Be(3);
            b.AvailableQuantity.Should().Be(3);
        }

        Guid conditionalId;

        // 2. Criação da Condicional (3 armações)
        using (var db = _fixture.CreateContext())
        {
            var handler = new OpticalConditionalCommandHandlers(db, new StockMovementService(db));
            conditionalId = await handler.Handle(new CreateOpticalConditionalCommand
            {
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                CustomerId = customerId,
                UserId = userId,
                ReturnDaysLimit = 7,
                Notes = "Cliente levou 3 modelos para escolher com a família",
                Items = [
                    new CreateConditionalItemDto
                    {
                        ProductId = productId,
                        Quantity = 3,
                        ReferencePrice = 450
                    }
                ]
            }, CancellationToken.None);
        }

        // 3. Despacho (Saída física para as mãos do cliente)
        using (var db = _fixture.CreateContext())
        {
            var handler = new OpticalConditionalCommandHandlers(db, new StockMovementService(db));
            var res = await handler.Handle(new DispatchOpticalConditionalCommand
            {
                TenantId = tenantId,
                ConditionalId = conditionalId,
                UserId = userId,
                TermAcceptedHash = "TERMO_ASSINADO_HASH_VALIDO"
            }, CancellationToken.None);

            res.Success.Should().BeTrue();
        }

        // Verifica saldo após despacho: Physical = 0, Available = 0
        using (var db = _fixture.CreateContext())
        {
            var b = await db.StockBalances.SingleAsync(sb => sb.WarehouseId == warehouseId && sb.ProductId == productId);
            b.PhysicalQuantity.Should().Be(0);
            b.AvailableQuantity.Should().Be(0);

            var c = await db.OpticalConditionals.SingleAsync(x => x.Id == conditionalId);
            c.Status.Should().Be(ConditionalConstants.StatusOutWithCustomer);
        }

        // 4. Devolução parcial com inspeção: Cliente devolve 2 (1 íntegra volta ao disponível, 1 com avaria vai para bloqueado)
        Guid itemId;
        using (var db = _fixture.CreateContext())
        {
            var c = await db.OpticalConditionals.Include(x => x.Items).SingleAsync(x => x.Id == conditionalId);
            itemId = c.Items.First().Id;

            var handler = new OpticalConditionalCommandHandlers(db, new StockMovementService(db));
            var res = await handler.Handle(new ReturnOpticalConditionalCommand
            {
                TenantId = tenantId,
                ConditionalId = conditionalId,
                UserId = userId,
                Items = [
                    new ReturnConditionalItemDto
                    {
                        ItemId = itemId,
                        ReturnedQuantity = 1,
                        DamagedQuantity = 1,
                        InspectionNotes = "1 haste torta identificada na inspeção de retorno"
                    }
                ]
            }, CancellationToken.None);

            res.Success.Should().BeTrue();
        }

        // Verifica saldos após retorno parcial:
        // Physical = 2 (1 íntegra + 1 avariada)
        // Blocked = 1 (a avariada)
        // Available = 1 (a íntegra disponível para nova venda)
        using (var db = _fixture.CreateContext())
        {
            var b = await db.StockBalances.SingleAsync(sb => sb.WarehouseId == warehouseId && sb.ProductId == productId);
            b.PhysicalQuantity.Should().Be(2);
            b.BlockedQuantity.Should().Be(1);
            b.AvailableQuantity.Should().Be(1);

            var c = await db.OpticalConditionals.SingleAsync(x => x.Id == conditionalId);
            c.Status.Should().Be(ConditionalConstants.StatusPartiallyReturned);
        }

        // 5. Conversão em Venda da 3ª armação que o cliente decidiu comprar
        // Invariante: NÃO deve haver segunda baixa física de PhysicalDelta, pois a mercadoria já saiu no despacho!
        using (var db = _fixture.CreateContext())
        {
            var handler = new OpticalConditionalCommandHandlers(db, new StockMovementService(db));
            var res = await handler.Handle(new ConvertOpticalConditionalToSaleCommand
            {
                TenantId = tenantId,
                ConditionalId = conditionalId,
                UserId = userId,
                Items = [
                    new ConvertConditionalItemDto
                    {
                        ItemId = itemId,
                        QuantityToConvert = 1,
                        FinalSalePrice = 420
                    }
                ]
            }, CancellationToken.None);

            res.Success.Should().BeTrue();
        }

        // 6. Verificação Final:
        // - Condicional concluída como CONVERTED_TO_SALE
        // - Saldo Físico mantido em 2 (pois 1 foi vendida definitivamente sem dupla dedução)
        // - Saldo Bloqueado mantido em 1 (avariada)
        // - Saldo Disponível mantido em 1 (íntegra)
        using (var db = _fixture.CreateContext())
        {
            var c = await db.OpticalConditionals.Include(x => x.Items).SingleAsync(x => x.Id == conditionalId);
            c.Status.Should().Be(ConditionalConstants.StatusConvertedToSale);
            var item = c.Items.Single();
            item.DeliveredQuantity.Should().Be(3);
            item.ReturnedQuantity.Should().Be(1);
            item.DamagedQuantity.Should().Be(1);
            item.ConvertedQuantity.Should().Be(1);

            var b = await db.StockBalances.SingleAsync(sb => sb.WarehouseId == warehouseId && sb.ProductId == productId);
            b.PhysicalQuantity.Should().Be(2);
            b.BlockedQuantity.Should().Be(1);
            b.AvailableQuantity.Should().Be(1);

            // Verifica criação efetiva da Venda no Módulo Comercial
            var sale = await db.Sales.Include(s => s.Items).SingleOrDefaultAsync(s => s.CustomerId == customerId);
            sale.Should().NotBeNull();
            sale!.TotalAmount.Should().Be(420);
            sale.Status.Should().Be("completed");
            sale.Items.Should().HaveCount(1);
            sale.Items.First().Quantity.Should().Be(1);
            sale.Items.First().UnitPrice.Should().Be(420);

            // Verifica Timeline de Eventos e Auditoria
            var events = await db.OpticalConditionalEvents.Where(e => e.OpticalConditionalId == conditionalId).ToListAsync();
            events.Should().Contain(e => e.EventType == "DISPATCHED");
            events.Should().Contain(e => e.EventType == "RETURNED");
            events.Should().Contain(e => e.EventType == "CONVERTED");
        }
    }

    [Fact]
    public async Task Consignment_Inbound_ThirdPartyStock_Activation_Sale_And_Return_Integrity()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var supplierId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        using (var setupDb = _fixture.CreateContext())
        {
            setupDb.Tenants.Add(new Tenant { Id = tenantId, Name = "Tenant Consignação" });
            setupDb.Branches.Add(new Branch { Id = branchId, TenantId = tenantId, Name = "Ótica Shopping", Cnpj = "11222333000181" });
            setupDb.Warehouses.Add(new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "Depósito Mostruário", IsActive = true });
            setupDb.Suppliers.Add(new Supplier { Id = supplierId, TenantId = tenantId, Name = "Luxottica Brasil", Document = "00000000000191" });
            setupDb.Products.Add(new Product { Id = productId, TenantId = tenantId, Name = "Armação Emporio Armani", Sku = "EA-100", ProductType = "frame" });
            await setupDb.SaveChangesAsync();
        }

        Guid agreementId;

        // 1. Cria Acordo de Consignação Recebida (Inbound: 10 armações)
        using (var db = _fixture.CreateContext())
        {
            var handler = new ConsignmentCommandHandlers(db, new StockMovementService(db));
            agreementId = await handler.Handle(new CreateConsignmentAgreementCommand
            {
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                Modality = ConsignmentConstants.ModalityInbound,
                SupplierId = supplierId,
                StartDate = DateTimeOffset.UtcNow,
                CommissionPercentage = 20,
                UserId = userId,
                Items = [
                    new CreateConsignmentItemDto
                    {
                        ProductId = productId,
                        Quantity = 10,
                        UnitAgreedPrice = 200
                    }
                ]
            }, CancellationToken.None);
        }

        // 2. Ativação da Consignação Inbound (Mercadoria de terceiro entra fisicamente na loja)
        using (var db = _fixture.CreateContext())
        {
            var handler = new ConsignmentCommandHandlers(db, new StockMovementService(db));
            var res = await handler.Handle(new ReceiveOrShipConsignmentCommand
            {
                TenantId = tenantId,
                AgreementId = agreementId,
                UserId = userId,
                FiscalDocumentKey = "35261000000000000000550010000000011000000010"
            }, CancellationToken.None);

            res.Success.Should().BeTrue();
        }

        // Verifica: físico na loja aumentou para 10
        using (var db = _fixture.CreateContext())
        {
            var b = await db.StockBalances.SingleAsync(sb => sb.WarehouseId == warehouseId && sb.ProductId == productId);
            b.PhysicalQuantity.Should().Be(10);
            b.AvailableQuantity.Should().Be(10);
        }

        // 3. Venda de 3 armações consignadas (deve baixar do estoque físico da ótica)
        Guid csgItemId;
        using (var db = _fixture.CreateContext())
        {
            var ag = await db.ConsignmentAgreements.Include(x => x.Items).SingleAsync(x => x.Id == agreementId);
            csgItemId = ag.Items.First().Id;

            var handler = new ConsignmentCommandHandlers(db, new StockMovementService(db));
            var res = await handler.Handle(new RecordConsignmentSaleCommand
            {
                TenantId = tenantId,
                AgreementId = agreementId,
                UserId = userId,
                Items = [
                    new ConsignmentSaleItemDto
                    {
                        ItemId = csgItemId,
                        QuantitySold = 3
                    }
                ]
            }, CancellationToken.None);

            res.Success.Should().BeTrue();
        }

        // Físico restante na loja = 7
        using (var db = _fixture.CreateContext())
        {
            var b = await db.StockBalances.SingleAsync(sb => sb.WarehouseId == warehouseId && sb.ProductId == productId);
            b.PhysicalQuantity.Should().Be(7);
            b.AvailableQuantity.Should().Be(7);
        }

        // 4. Devolução das 7 armações não vendidas de volta para o fornecedor
        using (var db = _fixture.CreateContext())
        {
            var handler = new ConsignmentCommandHandlers(db, new StockMovementService(db));
            var res = await handler.Handle(new ReturnConsignmentCommand
            {
                TenantId = tenantId,
                AgreementId = agreementId,
                UserId = userId,
                Items = [
                    new ConsignmentReturnItemDto
                    {
                        ItemId = csgItemId,
                        QuantityReturned = 7
                    }
                ]
            }, CancellationToken.None);

            res.Success.Should().BeTrue();
        }

        // 5. Acerto Financeiro das 3 armações vendidas (Gera conta a pagar para o fornecedor Luxottica)
        using (var db = _fixture.CreateContext())
        {
            var handler = new ConsignmentCommandHandlers(db, new StockMovementService(db));
            var res = await handler.Handle(new SettleConsignmentCommand
            {
                TenantId = tenantId,
                AgreementId = agreementId,
                UserId = userId,
                Notes = "Acerto das 3 armações vendidas"
            }, CancellationToken.None);

            res.Success.Should().BeTrue();
        }

        // 6. Verificação Final do Acordo, Título a Pagar e Saldos:
        // - Físico na loja = 0 (3 vendidas, 7 devolvidas ao fornecedor)
        // - Contrato com status COMPLETED
        // - Título a pagar gerado no Financeiro para o fornecedor (3 * 200 - 20% comissão = 600 - 120 = 480)
        using (var db = _fixture.CreateContext())
        {
            var ag = await db.ConsignmentAgreements.Include(x => x.Items).SingleAsync(x => x.Id == agreementId);
            ag.Status.Should().Be(ConsignmentConstants.StatusCompleted);
            var item = ag.Items.Single();
            item.AgreedQuantity.Should().Be(10);
            item.ReceivedOrShippedQuantity.Should().Be(10);
            item.SoldQuantity.Should().Be(3);
            item.ReturnedQuantity.Should().Be(7);

            var payable = await db.FinancialPayables.FirstOrDefaultAsync(p => p.SupplierId == supplierId && p.TenantId == tenantId);
            payable.Should().NotBeNull();
            payable!.Amount.Should().Be(480m);
            payable.SupplierId.Should().Be(supplierId);
            payable.Status.Should().Be("OPEN");

            var b = await db.StockBalances.SingleAsync(sb => sb.WarehouseId == warehouseId && sb.ProductId == productId);
            b.PhysicalQuantity.Should().Be(0);
            b.AvailableQuantity.Should().Be(0);
        }
    }

    [Fact]
    public async Task OpticalConditional_OCC_Conflict_On_Concurrent_Updates_Throws_DbUpdateConcurrencyException()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        using (var setupDb = _fixture.CreateContext())
        {
            setupDb.Tenants.Add(new Tenant { Id = tenantId, Name = "Tenant OCC" });
            setupDb.Branches.Add(new Branch { Id = branchId, TenantId = tenantId, Name = "Ótica OCC", Cnpj = "11222333000181" });
            setupDb.Warehouses.Add(new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "Depósito OCC", IsActive = true });
            setupDb.Customers.Add(new Customer { Id = customerId, TenantId = tenantId, Name = "Cliente OCC" });
            setupDb.Products.Add(new Product { Id = productId, TenantId = tenantId, Name = "Armação OCC", Sku = "OCC-1", ProductType = "frame" });
            await setupDb.SaveChangesAsync();
        }

        using (var initStockDb = _fixture.CreateContext())
        {
            var movService = new StockMovementService(initStockDb);
            await movService.AdjustPhysicalQuantityAsync(new StockAdjustmentRequestDto
            {
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                ProductId = productId,
                TargetPhysicalQuantity = 5,
                ReasonCode = "INITIAL_STOCK",
                PostingId = Guid.NewGuid().ToString()
            });
        }

        Guid conditionalId;
        using (var db = _fixture.CreateContext())
        {
            var handler = new OpticalConditionalCommandHandlers(db, new StockMovementService(db));
            conditionalId = await handler.Handle(new CreateOpticalConditionalCommand
            {
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                CustomerId = customerId,
                UserId = userId,
                ReturnDaysLimit = 5,
                Items = [new CreateConditionalItemDto { ProductId = productId, Quantity = 2, ReferencePrice = 300 }]
            }, CancellationToken.None);
        }

        // Simula duas instâncias concorrentes lendo a mesma condicional (Version = 1)
        using var clientAContext = _fixture.CreateContext();
        using var clientBContext = _fixture.CreateContext();

        var condA = await clientAContext.OpticalConditionals.SingleAsync(c => c.Id == conditionalId);
        var condB = await clientBContext.OpticalConditionals.SingleAsync(c => c.Id == conditionalId);

        // Cliente A despacha e incrementa Version para 2 com sucesso
        condA.Status = ConditionalConstants.StatusOutWithCustomer;
        condA.Version++;
        await clientAContext.SaveChangesAsync();

        // Cliente B tenta alterar o registro mantendo a versão original defasada (Version = 1)
        condB.Status = ConditionalConstants.StatusCancelled;
        condB.Version++; // tentará salvar com Version original 1, que agora é 2 no banco!

        Func<Task> act = async () => await clientBContext.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    [Fact]
    public async Task OpticalConditional_StatusGuard_Blocks_Invalid_Actions()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        using (var setupDb = _fixture.CreateContext())
        {
            setupDb.Tenants.Add(new Tenant { Id = tenantId, Name = "Tenant Guard" });
            setupDb.Branches.Add(new Branch { Id = branchId, TenantId = tenantId, Name = "Ótica Guard", Cnpj = "11222333000181" });
            setupDb.Warehouses.Add(new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "Depósito Guard", IsActive = true });
            setupDb.Customers.Add(new Customer { Id = customerId, TenantId = tenantId, Name = "Cliente Guard" });
            setupDb.Products.Add(new Product { Id = productId, TenantId = tenantId, Name = "Armação Guard", Sku = "GRD-1", ProductType = "frame" });
            await setupDb.SaveChangesAsync();
        }

        using (var initStockDb = _fixture.CreateContext())
        {
            var movService = new StockMovementService(initStockDb);
            await movService.AdjustPhysicalQuantityAsync(new StockAdjustmentRequestDto
            {
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                ProductId = productId,
                TargetPhysicalQuantity = 2,
                ReasonCode = "INITIAL_STOCK",
                PostingId = Guid.NewGuid().ToString()
            });
        }

        Guid conditionalId;
        using (var db = _fixture.CreateContext())
        {
            var handler = new OpticalConditionalCommandHandlers(db, new StockMovementService(db));
            conditionalId = await handler.Handle(new CreateOpticalConditionalCommand
            {
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                CustomerId = customerId,
                UserId = userId,
                ReturnDaysLimit = 5,
                Items = [new CreateConditionalItemDto { ProductId = productId, Quantity = 1, ReferencePrice = 200 }]
            }, CancellationToken.None);
        }

        // Tentar converter em venda diretamente quando ainda está em DRAFT (sem despacho) deve falhar
        using (var db = _fixture.CreateContext())
        {
            var c = await db.OpticalConditionals.Include(x => x.Items).SingleAsync(x => x.Id == conditionalId);
            var handler = new OpticalConditionalCommandHandlers(db, new StockMovementService(db));
            var res = await handler.Handle(new ConvertOpticalConditionalToSaleCommand
            {
                TenantId = tenantId,
                ConditionalId = conditionalId,
                UserId = userId,
                Items = [new ConvertConditionalItemDto { ItemId = c.Items.First().Id, QuantityToConvert = 1, FinalSalePrice = 200 }]
            }, CancellationToken.None);

            res.Success.Should().BeFalse();
            res.ErrorCode.Should().Be("INVALID_STATUS");
        }
    }

    [Fact]
    public async Task Consignment_Outbound_OwnStock_Shipment_Sale_Return_And_Settlement_Integrity()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var partnerBranchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        using (var setupDb = _fixture.CreateContext())
        {
            setupDb.Tenants.Add(new Tenant { Id = tenantId, Name = "Tenant Outbound Consign" });
            setupDb.Branches.Add(new Branch { Id = branchId, TenantId = tenantId, Name = "Matriz Distribuidora", Cnpj = "11222333000181" });
            setupDb.Branches.Add(new Branch { Id = partnerBranchId, TenantId = tenantId, Name = "Parceiro Quiosque", Cnpj = "44555666000199" });
            setupDb.Warehouses.Add(new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "Depósito Central", IsActive = true });
            setupDb.Products.Add(new Product { Id = productId, TenantId = tenantId, Name = "Armação RayBan Outbound", Sku = "RB-OUT-1", ProductType = "frame" });
            await setupDb.SaveChangesAsync();
        }

        // Inicializa estoque próprio: 10 unidades com custo médio 150
        using (var initStockDb = _fixture.CreateContext())
        {
            var movService = new StockMovementService(initStockDb);
            await movService.AdjustPhysicalQuantityAsync(new StockAdjustmentRequestDto
            {
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                ProductId = productId,
                TargetPhysicalQuantity = 10,
                ReasonCode = "INITIAL_STOCK",
                PostingId = Guid.NewGuid().ToString()
            });

            var balance = await initStockDb.StockBalances.SingleAsync(sb => sb.WarehouseId == warehouseId && sb.ProductId == productId);
            balance.AverageCost = 150;
            await initStockDb.SaveChangesAsync();
        }

        Guid agreementId;

        // 1. Cria Contrato de Consignação Enviada (Outbound: 6 armações)
        using (var db = _fixture.CreateContext())
        {
            var handler = new ConsignmentCommandHandlers(db, new StockMovementService(db));
            agreementId = await handler.Handle(new CreateConsignmentAgreementCommand
            {
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                Modality = ConsignmentConstants.ModalityOutbound,
                PartnerBranchId = partnerBranchId,
                StartDate = DateTimeOffset.UtcNow,
                CommissionPercentage = 15,
                UserId = userId,
                Items = [
                    new CreateConsignmentItemDto
                    {
                        ProductId = productId,
                        Quantity = 6,
                        UnitAgreedPrice = 300
                    }
                ]
            }, CancellationToken.None);
        }

        // 2. Remessa Outbound (Mercadoria própria sai fisicamente para o parceiro)
        using (var db = _fixture.CreateContext())
        {
            var handler = new ConsignmentCommandHandlers(db, new StockMovementService(db));
            var res = await handler.Handle(new ReceiveOrShipConsignmentCommand
            {
                TenantId = tenantId,
                AgreementId = agreementId,
                UserId = userId,
                FiscalDocumentKey = "35261000000000000000550010000000022000000020"
            }, CancellationToken.None);

            res.Success.Should().BeTrue();
        }

        // Verifica: físico na matriz baixou de 10 para 4 (6 saíram em consignação para o parceiro)
        using (var db = _fixture.CreateContext())
        {
            var b = await db.StockBalances.SingleAsync(sb => sb.WarehouseId == warehouseId && sb.ProductId == productId);
            b.PhysicalQuantity.Should().Be(4);
            b.AvailableQuantity.Should().Be(4);
        }

        // 3. Venda de 4 armações pelo parceiro
        Guid csgItemId;
        using (var db = _fixture.CreateContext())
        {
            var ag = await db.ConsignmentAgreements.Include(x => x.Items).SingleAsync(x => x.Id == agreementId);
            csgItemId = ag.Items.First().Id;

            var handler = new ConsignmentCommandHandlers(db, new StockMovementService(db));
            var res = await handler.Handle(new RecordConsignmentSaleCommand
            {
                TenantId = tenantId,
                AgreementId = agreementId,
                UserId = userId,
                Items = [new ConsignmentSaleItemDto { ItemId = csgItemId, QuantitySold = 4 }]
            }, CancellationToken.None);

            res.Success.Should().BeTrue();
        }

        // 4. Devolução de 2 armações não vendidas pelo parceiro de volta à matriz
        using (var db = _fixture.CreateContext())
        {
            var handler = new ConsignmentCommandHandlers(db, new StockMovementService(db));
            var res = await handler.Handle(new ReturnConsignmentCommand
            {
                TenantId = tenantId,
                AgreementId = agreementId,
                UserId = userId,
                Items = [new ConsignmentReturnItemDto { ItemId = csgItemId, QuantityReturned = 2 }]
            }, CancellationToken.None);

            res.Success.Should().BeTrue();
        }

        // Verifica: matriz recebeu 2 de volta (físico voltou para 4 + 2 = 6)
        using (var db = _fixture.CreateContext())
        {
            var b = await db.StockBalances.SingleAsync(sb => sb.WarehouseId == warehouseId && sb.ProductId == productId);
            b.PhysicalQuantity.Should().Be(6);
            b.AvailableQuantity.Should().Be(6);
        }

        // 5. Acerto Financeiro das 4 armações vendidas (Gera conta a receber no Financeiro)
        using (var db = _fixture.CreateContext())
        {
            var handler = new ConsignmentCommandHandlers(db, new StockMovementService(db));
            var res = await handler.Handle(new SettleConsignmentCommand
            {
                TenantId = tenantId,
                AgreementId = agreementId,
                UserId = userId,
                Notes = "Acerto mensal parceiro quiosque"
            }, CancellationToken.None);

            res.Success.Should().BeTrue();
        }

        // 6. Validação Completa:
        // - Contrato finalizado como COMPLETED
        // - Conta a receber gerada no Financeiro com valor líquido (4 * 300 - 15% comissão = 1200 - 180 = 1020)
        // - Timeline de eventos completa (CREATED, SHIPPED, SOLD, RETURNED, SETTLED)
        using (var db = _fixture.CreateContext())
        {
            var ag = await db.ConsignmentAgreements.Include(x => x.Items).SingleAsync(x => x.Id == agreementId);
            ag.Status.Should().Be(ConsignmentConstants.StatusCompleted);
            var item = ag.Items.Single();
            item.AgreedQuantity.Should().Be(6);
            item.ReceivedOrShippedQuantity.Should().Be(6);
            item.SoldQuantity.Should().Be(4);
            item.ReturnedQuantity.Should().Be(2);

            var receivable = await db.FinancialReceivables.FirstOrDefaultAsync(r => r.OriginId == agreementId && r.TenantId == tenantId);
            receivable.Should().NotBeNull();
            receivable!.Amount.Should().Be(1020m);
            receivable.Status.Should().Be("OPEN");

            var events = await db.ConsignmentEvents.Where(e => e.ConsignmentAgreementId == agreementId).ToListAsync();
            events.Should().Contain(e => e.EventType == "CREATED");
            events.Should().Contain(e => e.EventType == "SHIPPED");
            events.Should().Contain(e => e.EventType == "SOLD");
            events.Should().Contain(e => e.EventType == "RETURNED");
            events.Should().Contain(e => e.EventType == "SETTLED");
        }
    }

    [Fact]
    public async Task Consignment_OCC_Conflict_On_Concurrent_Updates_Throws_DbUpdateConcurrencyException()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var supplierId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        using (var setupDb = _fixture.CreateContext())
        {
            setupDb.Tenants.Add(new Tenant { Id = tenantId, Name = "Tenant OCC Consign" });
            setupDb.Branches.Add(new Branch { Id = branchId, TenantId = tenantId, Name = "Ótica OCC", Cnpj = "11222333000181" });
            setupDb.Warehouses.Add(new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "Depósito OCC", IsActive = true });
            setupDb.Suppliers.Add(new Supplier { Id = supplierId, TenantId = tenantId, Name = "Fornecedor OCC", Document = "22333444000155" });
            setupDb.Products.Add(new Product { Id = productId, TenantId = tenantId, Name = "Armação OCC", Sku = "OCC-1", ProductType = "frame" });
            await setupDb.SaveChangesAsync();
        }

        Guid agreementId;
        using (var db = _fixture.CreateContext())
        {
            var handler = new ConsignmentCommandHandlers(db, new StockMovementService(db));
            agreementId = await handler.Handle(new CreateConsignmentAgreementCommand
            {
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                Modality = ConsignmentConstants.ModalityInbound,
                SupplierId = supplierId,
                StartDate = DateTimeOffset.UtcNow,
                UserId = userId,
                Items = [new CreateConsignmentItemDto { ProductId = productId, Quantity = 5, UnitAgreedPrice = 100 }]
            }, CancellationToken.None);
        }

        // Simula duas instâncias concorrentes modificando o mesmo contrato
        using var client1Context = _fixture.CreateContext();
        using var client2Context = _fixture.CreateContext();

        var agreementLoadedByClient1 = await client1Context.ConsignmentAgreements.SingleAsync(c => c.Id == agreementId);
        var agreementLoadedByClient2 = await client2Context.ConsignmentAgreements.SingleAsync(c => c.Id == agreementId);

        // Cliente 1 atualiza e salva
        agreementLoadedByClient1.Notes = "Observação atualizada pelo Cliente 1";
        agreementLoadedByClient1.Version++;
        await client1Context.SaveChangesAsync();

        // Cliente 2 tenta salvar em cima da versão obsoleta
        agreementLoadedByClient2.Notes = "Observação concorrente do Cliente 2";
        agreementLoadedByClient2.Version++;

        var act = async () => await client2Context.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    [Fact]
    public async Task Consignment_StatusGuards_Prevent_Illegal_Transitions()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var supplierId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        using (var setupDb = _fixture.CreateContext())
        {
            setupDb.Tenants.Add(new Tenant { Id = tenantId, Name = "Tenant Guard Consign" });
            setupDb.Branches.Add(new Branch { Id = branchId, TenantId = tenantId, Name = "Ótica Guard", Cnpj = "11222333000181" });
            setupDb.Warehouses.Add(new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "Depósito Guard", IsActive = true });
            setupDb.Suppliers.Add(new Supplier { Id = supplierId, TenantId = tenantId, Name = "Fornecedor Guard", Document = "33444555000166" });
            setupDb.Products.Add(new Product { Id = productId, TenantId = tenantId, Name = "Armação Guard", Sku = "CSG-GRD-1", ProductType = "frame" });
            await setupDb.SaveChangesAsync();
        }

        Guid agreementId;
        using (var db = _fixture.CreateContext())
        {
            var handler = new ConsignmentCommandHandlers(db, new StockMovementService(db));
            agreementId = await handler.Handle(new CreateConsignmentAgreementCommand
            {
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                Modality = ConsignmentConstants.ModalityInbound,
                SupplierId = supplierId,
                StartDate = DateTimeOffset.UtcNow,
                UserId = userId,
                Items = [new CreateConsignmentItemDto { ProductId = productId, Quantity = 4, UnitAgreedPrice = 120 }]
            }, CancellationToken.None);
        }

        // 1. Tentar vender mercadoria quando o contrato ainda está em DRAFT (sem recebimento) deve falhar
        using (var db = _fixture.CreateContext())
        {
            var ag = await db.ConsignmentAgreements.Include(x => x.Items).SingleAsync(x => x.Id == agreementId);
            var handler = new ConsignmentCommandHandlers(db, new StockMovementService(db));
            var res = await handler.Handle(new RecordConsignmentSaleCommand
            {
                TenantId = tenantId,
                AgreementId = agreementId,
                UserId = userId,
                Items = [new ConsignmentSaleItemDto { ItemId = ag.Items.First().Id, QuantitySold = 1 }]
            }, CancellationToken.None);

            res.Success.Should().BeFalse();
            res.ErrorCode.Should().Be("INVALID_STATUS");
        }

        // 2. Tentar realizar acerto financeiro quando o contrato está em DRAFT deve falhar
        using (var db = _fixture.CreateContext())
        {
            var handler = new ConsignmentCommandHandlers(db, new StockMovementService(db));
            var res = await handler.Handle(new SettleConsignmentCommand
            {
                TenantId = tenantId,
                AgreementId = agreementId,
                UserId = userId
            }, CancellationToken.None);

            res.Success.Should().BeFalse();
            res.ErrorCode.Should().Be("INVALID_STATUS");
        }

        // 3. Cancelamento em DRAFT deve suceder sem movimentações indevidas
        using (var db = _fixture.CreateContext())
        {
            var handler = new ConsignmentCommandHandlers(db, new StockMovementService(db));
            var res = await handler.Handle(new CancelConsignmentCommand
            {
                TenantId = tenantId,
                AgreementId = agreementId,
                UserId = userId,
                Reason = "Cancelado por desistência das partes"
            }, CancellationToken.None);

            res.Success.Should().BeTrue();

            var ag = await db.ConsignmentAgreements.SingleAsync(x => x.Id == agreementId);
            ag.Status.Should().Be(ConsignmentConstants.StatusCancelled);
        }
    }
}

