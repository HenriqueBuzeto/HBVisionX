using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Application.Features.Stock.Commands.Transfers;
using OticaSaas.Application.Services.Inventory;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Services;
using Xunit;

namespace OticaSaas.Api.Tests;

[Collection("Postgres collection")]
public class StockTransferEnterprisePhase1Tests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public StockTransferEnterprisePhase1Tests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public void CnpjValidator_ShouldSupport_Numeric_And_Alphanumeric_2026_Formats()
    {
        // 1. CNPJ Numérico Válido clássico
        var validNumeric = "11222333000181";
        CnpjValidator.IsValid(validNumeric).Should().BeTrue();
        CnpjValidator.ExtractRoot(validNumeric).Should().Be("11222333");

        // 2. CNPJ Alfanumérico Válido (Formato oficial IN RFB 2026: raiz com letras/números e DVs calculados pela tabela ASCII)
        // Raiz "12ABC3450001" -> pesos e DVs correspondentes
        var cleanAlphanumeric = "12ABC3450001";
        // Calculando DV esperado para a string via regra oficial
        int[] w1 = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
        int s1 = 0;
        for (int i = 0; i < 12; i++) s1 += (cleanAlphanumeric[i] - 48) * w1[i];
        int dv1 = (s1 % 11) < 2 ? 0 : 11 - (s1 % 11);

        var temp13 = cleanAlphanumeric + dv1;
        int[] w2 = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
        int s2 = 0;
        for (int i = 0; i < 13; i++) s2 += (temp13[i] - 48) * w2[i];
        int dv2 = (s2 % 11) < 2 ? 0 : 11 - (s2 % 11);

        var validAlphaCnpj = cleanAlphanumeric + dv1 + dv2;

        CnpjValidator.IsValid(validAlphaCnpj).Should().BeTrue();
        CnpjValidator.ExtractRoot(validAlphaCnpj).Should().Be("12ABC345");

        // 3. CNPJs Inválidos
        CnpjValidator.IsValid("00000000000000").Should().BeFalse();
        CnpjValidator.IsValid("11222333000100").Should().BeFalse();
        CnpjValidator.IsValid("123").Should().BeFalse();
        CnpjValidator.IsValid("").Should().BeFalse();
    }

    [Fact]
    public async Task ClassificationService_ShouldClassify_InternalWarehouse_SameOwner_And_Intercompany()
    {
        var tenantId = Guid.NewGuid();
        var classifier = new StockOperationClassificationService();

        var b1 = new Branch { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Matriz SP", Cnpj = "11222333000181" };
        var b2 = new Branch { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Filial Campinas", Cnpj = "11222333000262" }; // Mesmo CNPJ raiz 11222333
        var b3 = new Branch { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Outra Empresa", Cnpj = "00000000000191" }; // Outro titular (CNPJ válido do BB)

        var w1 = new Warehouse { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = b1.Id, Name = "W1", IsActive = true };
        var w2 = new Warehouse { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = b1.Id, Name = "W2", IsActive = true };
        var wDestSameOwner = new Warehouse { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = b2.Id, Name = "W_Campinas", IsActive = true };
        var wDestOtherOwner = new Warehouse { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = b3.Id, Name = "W_Other", IsActive = true };

        // 1. Cenário A: Mesmo Estabelecimento, depósitos distintos
        var resInternal = classifier.Classify(tenantId, b1, w1, b1, w2);
        resInternal.IsAllowed.Should().BeTrue();
        resInternal.Classification.Should().Be(StockTransferConstants.ClassificationInternalWarehouse);
        resInternal.RequiresFiscalDocument.Should().BeFalse();

        // 2. Cenário B: Estabelecimentos diferentes da mesma pessoa jurídica (Mesmo Titular)
        var resSameOwner = classifier.Classify(tenantId, b1, w1, b2, wDestSameOwner);
        resSameOwner.IsAllowed.Should().BeTrue();
        resSameOwner.Classification.Should().Be(StockTransferConstants.ClassificationSameOwnerTransfer);
        resSameOwner.RequiresFiscalDocument.Should().BeTrue();
        resSameOwner.OriginCnpjRoot.Should().Be(resSameOwner.DestinationCnpjRoot);

        // 3. Cenário C: Pessoas Jurídicas Distintas -> Bloqueado para transferência simples, requer venda intercompany
        var resIntercompany = classifier.Classify(tenantId, b1, w1, b3, wDestOtherOwner);
        resIntercompany.IsAllowed.Should().BeFalse();
        resIntercompany.Classification.Should().Be(StockTransferConstants.ClassificationIntercompanySaleRequired);
        resIntercompany.BlockReason.Should().Be("INTERCOMPANY_OPERATION_REQUIRED");

        // 4. Bloqueio Multi-Tenant
        var otherTenantId = Guid.NewGuid();
        var bOtherTenant = new Branch { Id = Guid.NewGuid(), TenantId = otherTenantId, Name = "B Cross", Cnpj = "11222333000181" };
        var wOtherTenant = new Warehouse { Id = Guid.NewGuid(), TenantId = otherTenantId, BranchId = bOtherTenant.Id, Name = "W Cross", IsActive = true };
        var resCrossTenant = classifier.Classify(tenantId, b1, w1, bOtherTenant, wOtherTenant);
        resCrossTenant.IsAllowed.Should().BeFalse();
        resCrossTenant.BlockReason.Should().Be("MULTI_TENANT_VIOLATION");
    }

    [Fact]
    public async Task Transfer_FullLifecycle_With_Approval_Dispatch_And_ConferenceDiscrepancies()
    {
        var tenantId = Guid.NewGuid();
        var originBranchId = Guid.NewGuid();
        var destBranchId = Guid.NewGuid();
        var originWhId = Guid.NewGuid();
        var destWhId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        // Seed das entidades com CNPJ válido do mesmo titular
        using (var setupDb = _fixture.CreateContext())
        {
            setupDb.Tenants.Add(new Tenant { Id = tenantId, Name = "Tenant Enterprise" });
            setupDb.Branches.Add(new Branch { Id = originBranchId, TenantId = tenantId, Name = "Loja Matriz", Cnpj = "11222333000181" });
            setupDb.Branches.Add(new Branch { Id = destBranchId, TenantId = tenantId, Name = "Loja Filial 02", Cnpj = "11222333000262" });
            setupDb.Warehouses.Add(new Warehouse { Id = originWhId, TenantId = tenantId, BranchId = originBranchId, Name = "Depósito Central", IsActive = true });
            setupDb.Warehouses.Add(new Warehouse { Id = destWhId, TenantId = tenantId, BranchId = destBranchId, Name = "Depósito Loja", IsActive = true });
            setupDb.Products.Add(new Product { Id = productId, TenantId = tenantId, Name = "Armação RayBan Aviator", Sku = "RB-AVIATOR-01", ProductType = "frame" });
            await setupDb.SaveChangesAsync();
        }

        // Saldo inicial de 10 unidades na origem
        using (var dbInit = _fixture.CreateContext())
        {
            var s = new StockMovementService(dbInit);
            await s.AdjustPhysicalQuantityAsync(new StockAdjustmentRequestDto
            {
                TenantId = tenantId,
                BranchId = originBranchId,
                WarehouseId = originWhId,
                ProductId = productId,
                TargetPhysicalQuantity = 10,
                ReasonCode = "INITIAL_BALANCE",
                PostingId = Guid.NewGuid().ToString()
            });
        }

        Guid transferId;

        // 1. Solicitação de Transferência de 6 unidades
        using (var db = _fixture.CreateContext())
        {
            var classifier = new StockOperationClassificationService();
            var handler = new RequestStockTransferCommandHandler(db, classifier);
            var cmd = new RequestStockTransferCommand
            {
                TenantId = tenantId,
                OriginBranchId = originBranchId,
                DestinationBranchId = destBranchId,
                OriginWarehouseId = originWhId,
                DestinationWarehouseId = destWhId,
                UserId = userId,
                Reason = "Abastecimento Filial 02",
                Items = [new TransferItemDto { ProductId = productId, RequestedQuantity = 6 }]
            };
            transferId = await handler.Handle(cmd, CancellationToken.None);
            transferId.Should().NotBeEmpty();
        }

        // Validar Estado Inicial
        using (var db = _fixture.CreateContext())
        {
            var t = await db.StockTransfers.Include(x => x.Items).SingleAsync(x => x.Id == transferId);
            t.Status.Should().Be(StockTransferConstants.StatusRequested);
            t.LegalClassification.Should().Be(StockTransferConstants.ClassificationSameOwnerTransfer);
            t.FiscalStatus.Should().Be(StockTransferConstants.FiscalStatusAwaitingIssue);
        }

        // 2. Aprovação da Transferência
        using (var db = _fixture.CreateContext())
        {
            var approveHandler = new ApproveStockTransferCommandHandler(db);
            var res = await approveHandler.Handle(new ApproveStockTransferCommand
            {
                TenantId = tenantId,
                TransferId = transferId,
                UserId = userId,
                Notes = "Aprovado pela gerência de suprimentos"
            }, CancellationToken.None);
            res.Success.Should().BeTrue();
        }

        // Validar Estado Aprovado
        using (var db = _fixture.CreateContext())
        {
            var t = await db.StockTransfers.SingleAsync(x => x.Id == transferId);
            t.Status.Should().Be(StockTransferConstants.StatusApproved);
            t.ApprovedBy.Should().Be(userId);
        }

        // 3. Expedição (Despacho físico)
        using (var db = _fixture.CreateContext())
        {
            var movementService = new StockMovementService(db);
            var dispatchHandler = new DispatchStockTransferCommandHandler(db, movementService);
            var res = await dispatchHandler.Handle(new DispatchStockTransferCommand
            {
                TenantId = tenantId,
                TransferId = transferId,
                UserId = userId
            }, CancellationToken.None);
            res.Success.Should().BeTrue();
        }

        // Verificar Saldos após DESPACHO:
        // Origem = 10 - 6 = 4. Destino = 0. Em trânsito = 6.
        using (var db = _fixture.CreateContext())
        {
            var t = await db.StockTransfers.Include(x => x.Items).SingleAsync(x => x.Id == transferId);
            t.Status.Should().Be(StockTransferConstants.StatusDispatched);

            var originBal = await db.StockBalances.SingleAsync(b => b.WarehouseId == originWhId && b.ProductId == productId);
            originBal.PhysicalQuantity.Should().Be(4);
            originBal.AvailableQuantity.Should().Be(4);

            var destBal = await db.StockBalances.SingleOrDefaultAsync(b => b.WarehouseId == destWhId && b.ProductId == productId);
            (destBal?.PhysicalQuantity ?? 0).Should().Be(0);
        }

        // 4. Recebimento com Conferência Profissional:
        // Despachadas 6 un. Na conferência chegam:
        // 4 íntegras (entram no disponível destino)
        // 1 avariada (entra em bloqueio destino + gera divergência DAMAGED)
        // 1 em falta (gera divergência SHORTAGE)
        using (var db = _fixture.CreateContext())
        {
            var t = await db.StockTransfers.Include(x => x.Items).SingleAsync(x => x.Id == transferId);
            var itemId = t.Items.First().Id;

            var movementService = new StockMovementService(db);
            var receiveHandler = new ReceiveStockTransferCommandHandler(db, movementService);
            var res = await receiveHandler.Handle(new ReceiveStockTransferCommand
            {
                TenantId = tenantId,
                TransferId = transferId,
                UserId = userId,
                Items = [
                    new ReceiveTransferItemDto
                    {
                        TransferItemId = itemId,
                        ReceivedQuantity = 4,
                        DamagedQuantity = 1,
                        ShortageQuantity = 1,
                        Notes = "Caixa recebida com 1 armação quebrada e 1 faltante"
                    }
                ]
            }, CancellationToken.None);

            res.Success.Should().BeTrue();
        }

        // 5. Verificação Final da Integridade do Kardex, Saldos e Divergências
        using (var db = _fixture.CreateContext())
        {
            var t = await db.StockTransfers
                .Include(x => x.Items)
                .Include(x => x.Discrepancies)
                .SingleAsync(x => x.Id == transferId);

            // Status final com registro de divergência
            t.Status.Should().Be(StockTransferConstants.StatusReceiptDiscrepancy);
            t.Discrepancies.Should().HaveCount(2);

            var damagedDiscrepancy = t.Discrepancies.Single(d => d.DiscrepancyType == StockTransferConstants.DiscrepancyDamaged);
            damagedDiscrepancy.DiscrepancyQuantity.Should().Be(1);

            var shortageDiscrepancy = t.Discrepancies.Single(d => d.DiscrepancyType == StockTransferConstants.DiscrepancyShortage);
            shortageDiscrepancy.DiscrepancyQuantity.Should().Be(1);

            // Saldos no Destino:
            // Físico total recebido = 5 (4 íntegras + 1 avariada)
            // Bloqueado = 1 (a avariada)
            // Disponível = 4 (somente as íntegras para venda comercial)
            var destBal = await db.StockBalances.SingleAsync(b => b.WarehouseId == destWhId && b.ProductId == productId);
            destBal.PhysicalQuantity.Should().Be(5);
            destBal.BlockedQuantity.Should().Be(1);
            destBal.AvailableQuantity.Should().Be(4);

            // Origem permanece intacta em 4
            var originBal = await db.StockBalances.SingleAsync(b => b.WarehouseId == originWhId && b.ProductId == productId);
            originBal.PhysicalQuantity.Should().Be(4);

            // Ledger Append-Only:
            // Deve conter TRANSFER_OUT na origem e os lançamentos no destino
            var movements = await db.StockMovements
                .Where(m => m.ReferenceId == transferId && m.ReferenceType == "TRANSFER")
                .ToListAsync();

            movements.Should().HaveCount(3); // 1 OUT (origem) + 1 IN íntegro (destino) + 1 IN avariado bloqueado (destino)
        }
    }
}
