using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Application.Services.Inventory;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Commands.Consignment;

public class ConsignmentCommandHandlers :
    IRequestHandler<CreateConsignmentAgreementCommand, Guid>,
    IRequestHandler<ReceiveOrShipConsignmentCommand, StockMovementResultDto>,
    IRequestHandler<RecordConsignmentSaleCommand, StockMovementResultDto>,
    IRequestHandler<ReturnConsignmentCommand, StockMovementResultDto>,
    IRequestHandler<SettleConsignmentCommand, StockMovementResultDto>,
    IRequestHandler<CancelConsignmentCommand, StockMovementResultDto>
{
    private readonly AppDbContext _dbContext;
    private readonly StockMovementService _stockMovementService;

    public ConsignmentCommandHandlers(AppDbContext dbContext, StockMovementService stockMovementService)
    {
        _dbContext = dbContext;
        _stockMovementService = stockMovementService;
    }

    // 1. CREATE CONSIGNMENT AGREEMENT
    public async Task<Guid> Handle(CreateConsignmentAgreementCommand request, CancellationToken cancellationToken)
    {
        if (request.Items == null || !request.Items.Any())
            throw new ArgumentException("O contrato de consignação deve possuir ao menos um produto.");

        var branch = await _dbContext.Branches
            .FirstOrDefaultAsync(b => b.Id == request.BranchId && b.TenantId == request.TenantId, cancellationToken);
        if (branch == null || branch.DeletedAt.HasValue)
            throw new InvalidOperationException("Filial informada está inválida ou inativa.");

        var warehouse = await _dbContext.Warehouses
            .FirstOrDefaultAsync(w => w.Id == request.WarehouseId && w.TenantId == request.TenantId, cancellationToken);
        if (warehouse == null || !warehouse.IsActive || warehouse.BranchId != branch.Id)
            throw new InvalidOperationException("Depósito não pertence à filial selecionada.");

        if (request.Modality == ConsignmentConstants.ModalityInbound)
        {
            if (!request.SupplierId.HasValue)
                throw new ArgumentException("Consignação recebida exige a identificação do fornecedor consignante.");

            var supplier = await _dbContext.Suppliers
                .FirstOrDefaultAsync(s => s.Id == request.SupplierId.Value && s.TenantId == request.TenantId, cancellationToken);
            if (supplier == null)
                throw new InvalidOperationException("Fornecedor informado não encontrado.");
        }
        else if (request.Modality == ConsignmentConstants.ModalityOutbound)
        {
            if (!request.PartnerBranchId.HasValue)
                throw new ArgumentException("Consignação enviada exige a identificação da empresa/parceiro consignatário.");
        }

        var count = await _dbContext.ConsignmentAgreements
            .CountAsync(c => c.TenantId == request.TenantId && c.CreatedAt >= DateTimeOffset.UtcNow.Date, cancellationToken);

        var number = $"CSG-{DateTime.UtcNow:yyyyMMdd}-{count + 1:D4}";

        var agreement = new ConsignmentAgreement
        {
            Id = Guid.NewGuid(),
            TenantId = request.TenantId,
            AgreementNumber = number,
            Modality = request.Modality,
            BranchId = request.BranchId,
            WarehouseId = request.WarehouseId,
            SupplierId = request.SupplierId,
            PartnerBranchId = request.PartnerBranchId,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            CommissionPercentage = request.CommissionPercentage,
            SettlementTerms = request.SettlementTerms,
            Notes = request.Notes,
            Status = ConsignmentConstants.StatusDraft,
            FiscalStatus = ConsignmentConstants.FiscalStatusNotRequired,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        foreach (var reqItem in request.Items)
        {
            agreement.Items.Add(new ConsignmentAgreementItem
            {
                Id = Guid.NewGuid(),
                TenantId = request.TenantId,
                ConsignmentAgreementId = agreement.Id,
                ProductId = reqItem.ProductId,
                ProductVariantId = reqItem.ProductVariantId,
                AgreedQuantity = reqItem.Quantity,
                ReceivedOrShippedQuantity = 0,
                SoldQuantity = 0,
                ReturnedQuantity = 0,
                UnitAgreedPrice = reqItem.UnitAgreedPrice,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });
        }

        agreement.Events.Add(new ConsignmentEvent
        {
            Id = Guid.NewGuid(),
            TenantId = request.TenantId,
            ConsignmentAgreementId = agreement.Id,
            EventType = "CREATED",
            Description = $"Contrato de consignação criado ({request.Modality}) com {agreement.Items.Count} itens.",
            UserId = request.UserId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });

        _dbContext.ConsignmentAgreements.Add(agreement);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return agreement.Id;
    }

    // 2. RECEIVE (INBOUND) OR SHIP (OUTBOUND)
    public async Task<StockMovementResultDto> Handle(ReceiveOrShipConsignmentCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var agreement = await _dbContext.ConsignmentAgreements
                .Include(a => a.Items)
                .FirstOrDefaultAsync(a => a.Id == request.AgreementId && a.TenantId == request.TenantId, cancellationToken);

            if (agreement == null)
                return new StockMovementResultDto { Success = false, ErrorCode = "NOT_FOUND", ErrorMessage = "Contrato de consignação não encontrado." };

            if (agreement.Status != ConsignmentConstants.StatusDraft)
            {
                return new StockMovementResultDto
                {
                    Success = false,
                    ErrorCode = "INVALID_STATUS",
                    ErrorMessage = $"Contrato de consignação no status '{agreement.Status}' não pode ser ativado."
                };
            }

            if (agreement.Modality == ConsignmentConstants.ModalityInbound)
            {
                // Mercadoria de TERCEIROS entra na ótica:
                // Dá entrada física, mas com custo zero / patrimônio de terceiro não valorizado como próprio
                foreach (var item in agreement.Items)
                {
                    item.ReceivedOrShippedQuantity = item.AgreedQuantity;
                    var postingId = $"AUTO:CONSIGN_IN:{agreement.Id}:{item.Id}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

                    var movRequest = new StockMovementRequestDto
                    {
                        TenantId = request.TenantId,
                        BranchId = agreement.BranchId,
                        WarehouseId = agreement.WarehouseId,
                        ProductId = item.ProductId,
                        ProductVariantId = item.ProductVariantId,
                        PhysicalDelta = item.AgreedQuantity,
                        ReservedDelta = 0,
                        BlockedDelta = 0,
                        QuarantineDelta = 0,
                        UnitCost = 0, // Custo contábil zero para patrimônio de terceiros
                        ValuationSource = "UNAVAILABLE",
                        MovementType = StockMovementTypes.ConsignmentReceipt,
                        ReferenceType = "CONSIGNMENT",
                        ReferenceId = agreement.Id,
                        SourceModule = "inventory",
                        UserId = request.UserId,
                        CorrelationId = request.CorrelationId,
                        PostingId = postingId
                    };

                    var movResult = await _stockMovementService.RecordMovementAsync(movRequest, cancellationToken);
                    if (!movResult.Success)
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        return movResult;
                    }

                    item.UpdatedAt = DateTimeOffset.UtcNow;
                }
            }
            else // OUTBOUND_CONSIGNMENT: mercadoria própria enviada para parceiro
            {
                foreach (var item in agreement.Items)
                {
                    item.ReceivedOrShippedQuantity = item.AgreedQuantity;
                    var postingId = $"AUTO:CONSIGN_OUT:{agreement.Id}:{item.Id}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

                    var balance = await _dbContext.StockBalances
                        .FirstOrDefaultAsync(b => b.TenantId == request.TenantId &&
                                                  b.BranchId == agreement.BranchId &&
                                                  b.WarehouseId == agreement.WarehouseId &&
                                                  b.ProductId == item.ProductId &&
                                                  b.ProductVariantId == item.ProductVariantId, cancellationToken);

                    var unitCost = balance?.AverageCost;
                    item.UnitCost = unitCost;

                    var movRequest = new StockMovementRequestDto
                    {
                        TenantId = request.TenantId,
                        BranchId = agreement.BranchId,
                        WarehouseId = agreement.WarehouseId,
                        ProductId = item.ProductId,
                        ProductVariantId = item.ProductVariantId,
                        PhysicalDelta = -item.AgreedQuantity,
                        ReservedDelta = 0,
                        BlockedDelta = 0,
                        QuarantineDelta = 0,
                        UnitCost = unitCost,
                        ValuationSource = unitCost != null ? "INVENTORY_WEIGHTED_AVERAGE" : "UNAVAILABLE",
                        MovementType = StockMovementTypes.ConsignmentShipment,
                        ReferenceType = "CONSIGNMENT",
                        ReferenceId = agreement.Id,
                        SourceModule = "inventory",
                        UserId = request.UserId,
                        CorrelationId = request.CorrelationId,
                        PostingId = postingId
                    };

                    var movResult = await _stockMovementService.RecordMovementAsync(movRequest, cancellationToken);
                    if (!movResult.Success)
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        return movResult;
                    }
                }
            }

            agreement.Status = ConsignmentConstants.StatusActive;
            agreement.FiscalDocumentKey = request.FiscalDocumentKey;
            agreement.Version++;
            agreement.UpdatedAt = DateTimeOffset.UtcNow;

            _dbContext.ConsignmentEvents.Add(new ConsignmentEvent
            {
                Id = Guid.NewGuid(),
                TenantId = request.TenantId,
                ConsignmentAgreementId = agreement.Id,
                EventType = agreement.Modality == ConsignmentConstants.ModalityInbound ? "RECEIVED" : "SHIPPED",
                Description = $"Consignação ativada ({agreement.Modality}). Mercadorias movimentadas no Ledger.",
                UserId = request.UserId,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new StockMovementResultDto { Success = true, MovementId = agreement.Id };
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    // 3. RECORD SALE (VENDA DE PRODUTO CONSIGNADO)
    public async Task<StockMovementResultDto> Handle(RecordConsignmentSaleCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var agreement = await _dbContext.ConsignmentAgreements
                .Include(a => a.Items)
                .FirstOrDefaultAsync(a => a.Id == request.AgreementId && a.TenantId == request.TenantId, cancellationToken);

            if (agreement == null)
                return new StockMovementResultDto { Success = false, ErrorCode = "NOT_FOUND", ErrorMessage = "Contrato de consignação não encontrado." };

            if (agreement.Status != ConsignmentConstants.StatusActive)
            {
                return new StockMovementResultDto
                {
                    Success = false,
                    ErrorCode = "INVALID_STATUS",
                    ErrorMessage = $"Contrato de consignação com status '{agreement.Status}' não aceita vendas."
                };
            }

            foreach (var reqItem in request.Items)
            {
                var item = agreement.Items.FirstOrDefault(i => i.Id == reqItem.ItemId);
                if (item == null || reqItem.QuantitySold <= 0) continue;

                var availableToSell = item.ReceivedOrShippedQuantity - item.SoldQuantity - item.ReturnedQuantity;
                if (reqItem.QuantitySold > availableToSell)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return new StockMovementResultDto
                    {
                        Success = false,
                        ErrorCode = "EXCEEDS_AVAILABLE",
                        ErrorMessage = $"Quantidade vendida ({reqItem.QuantitySold}) excede o saldo em consignação ({availableToSell})."
                    };
                }

                item.SoldQuantity += reqItem.QuantitySold;

                // Se Inbound, a venda consome a mercadoria que estava fisicamente na loja
                if (agreement.Modality == ConsignmentConstants.ModalityInbound)
                {
                    var postingId = $"AUTO:CONSIGN_SALE:{agreement.Id}:{item.Id}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

                    var movRequest = new StockMovementRequestDto
                    {
                        TenantId = request.TenantId,
                        BranchId = agreement.BranchId,
                        WarehouseId = agreement.WarehouseId,
                        ProductId = item.ProductId,
                        ProductVariantId = item.ProductVariantId,
                        PhysicalDelta = -reqItem.QuantitySold,
                        ReservedDelta = 0,
                        BlockedDelta = 0,
                        QuarantineDelta = 0,
                        UnitCost = item.UnitAgreedPrice,
                        ValuationSource = "INVENTORY_WEIGHTED_AVERAGE",
                        MovementType = StockMovementTypes.ConsignmentSale,
                        ReferenceType = "CONSIGNMENT",
                        ReferenceId = agreement.Id,
                        SourceModule = "inventory",
                        UserId = request.UserId,
                        CorrelationId = request.CorrelationId,
                        PostingId = postingId
                    };

                    var movResult = await _stockMovementService.RecordMovementAsync(movRequest, cancellationToken);
                    if (!movResult.Success)
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        return movResult;
                    }
                }

                item.UpdatedAt = DateTimeOffset.UtcNow;
            }

            bool allProcessed = agreement.Items.All(i => (i.SoldQuantity + i.ReturnedQuantity) >= i.ReceivedOrShippedQuantity);
            if (allProcessed)
            {
                agreement.Status = ConsignmentConstants.StatusSettling;
            }

            agreement.Version++;
            agreement.UpdatedAt = DateTimeOffset.UtcNow;
            _dbContext.ConsignmentEvents.Add(new ConsignmentEvent
            {
                Id = Guid.NewGuid(),
                TenantId = request.TenantId,
                ConsignmentAgreementId = agreement.Id,
                EventType = "SOLD",
                Description = "Venda de mercadoria consignada registrada para posterior faturamento e acerto.",
                UserId = request.UserId,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new StockMovementResultDto { Success = true, MovementId = agreement.Id };
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    // 4. RETURN (DEVOLUÇÃO DE ITENS CONSIGNADOS NÃO VENDIDOS)
    public async Task<StockMovementResultDto> Handle(ReturnConsignmentCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var agreement = await _dbContext.ConsignmentAgreements
                .Include(a => a.Items)
                .FirstOrDefaultAsync(a => a.Id == request.AgreementId && a.TenantId == request.TenantId, cancellationToken);

            if (agreement == null)
                return new StockMovementResultDto { Success = false, ErrorCode = "NOT_FOUND", ErrorMessage = "Contrato de consignação não encontrado." };

            foreach (var reqItem in request.Items)
            {
                var item = agreement.Items.FirstOrDefault(i => i.Id == reqItem.ItemId);
                if (item == null || reqItem.QuantityReturned <= 0) continue;

                var availableToReturn = item.ReceivedOrShippedQuantity - item.SoldQuantity - item.ReturnedQuantity;
                if (reqItem.QuantityReturned > availableToReturn)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return new StockMovementResultDto
                    {
                        Success = false,
                        ErrorCode = "EXCEEDS_AVAILABLE",
                        ErrorMessage = $"Quantidade para devolução ({reqItem.QuantityReturned}) excede o saldo ({availableToReturn})."
                    };
                }

                item.ReturnedQuantity += reqItem.QuantityReturned;

                if (agreement.Modality == ConsignmentConstants.ModalityInbound)
                {
                    // Devolução para o fornecedor: sai fisicamente da nossa ótica
                    var postingId = $"AUTO:CONSIGN_RET_SUPPLIER:{agreement.Id}:{item.Id}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

                    var movRequest = new StockMovementRequestDto
                    {
                        TenantId = request.TenantId,
                        BranchId = agreement.BranchId,
                        WarehouseId = agreement.WarehouseId,
                        ProductId = item.ProductId,
                        ProductVariantId = item.ProductVariantId,
                        PhysicalDelta = -reqItem.QuantityReturned,
                        ReservedDelta = 0,
                        BlockedDelta = 0,
                        QuarantineDelta = 0,
                        UnitCost = 0,
                        ValuationSource = "UNAVAILABLE",
                        MovementType = StockMovementTypes.ConsignmentReturn,
                        ReferenceType = "CONSIGNMENT",
                        ReferenceId = agreement.Id,
                        SourceModule = "inventory",
                        UserId = request.UserId,
                        CorrelationId = request.CorrelationId,
                        PostingId = postingId
                    };

                    var movResult = await _stockMovementService.RecordMovementAsync(movRequest, cancellationToken);
                    if (!movResult.Success)
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        return movResult;
                    }
                }
                else
                {
                    // Devolução recebida do parceiro: mercadoria própria volta ao nosso estoque
                    var postingId = $"AUTO:CONSIGN_RET_PARTNER:{agreement.Id}:{item.Id}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

                    var movRequest = new StockMovementRequestDto
                    {
                        TenantId = request.TenantId,
                        BranchId = agreement.BranchId,
                        WarehouseId = agreement.WarehouseId,
                        ProductId = item.ProductId,
                        ProductVariantId = item.ProductVariantId,
                        PhysicalDelta = reqItem.QuantityReturned,
                        ReservedDelta = 0,
                        BlockedDelta = 0,
                        QuarantineDelta = 0,
                        UnitCost = item.UnitCost,
                        ValuationSource = item.UnitCost != null ? "INVENTORY_WEIGHTED_AVERAGE" : "UNAVAILABLE",
                        MovementType = StockMovementTypes.ConsignmentShipmentReturn,
                        ReferenceType = "CONSIGNMENT",
                        ReferenceId = agreement.Id,
                        SourceModule = "inventory",
                        UserId = request.UserId,
                        CorrelationId = request.CorrelationId,
                        PostingId = postingId
                    };

                    var movResult = await _stockMovementService.RecordMovementAsync(movRequest, cancellationToken);
                    if (!movResult.Success)
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        return movResult;
                    }
                }

                item.UpdatedAt = DateTimeOffset.UtcNow;
            }

            bool allProcessed = agreement.Items.All(i => (i.SoldQuantity + i.ReturnedQuantity) >= i.ReceivedOrShippedQuantity);
            if (allProcessed)
            {
                var hasSold = agreement.Items.Any(i => i.SoldQuantity > 0);
                agreement.Status = hasSold ? ConsignmentConstants.StatusSettling : ConsignmentConstants.StatusCompleted;
            }

            agreement.Version++;
            agreement.UpdatedAt = DateTimeOffset.UtcNow;
            _dbContext.ConsignmentEvents.Add(new ConsignmentEvent
            {
                Id = Guid.NewGuid(),
                TenantId = request.TenantId,
                ConsignmentAgreementId = agreement.Id,
                EventType = "RETURNED",
                Description = "Devolução física de mercadorias consignadas registrada.",
                UserId = request.UserId,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new StockMovementResultDto { Success = true, MovementId = agreement.Id };
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    // 5. SETTLE (ACERTO FINANCEIRO DAS VENDAS REALIZADAS)
    public async Task<StockMovementResultDto> Handle(SettleConsignmentCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var agreement = await _dbContext.ConsignmentAgreements
                .Include(a => a.Items)
                .FirstOrDefaultAsync(a => a.Id == request.AgreementId && a.TenantId == request.TenantId, cancellationToken);

            if (agreement == null)
                return new StockMovementResultDto { Success = false, ErrorCode = "NOT_FOUND", ErrorMessage = "Contrato de consignação não encontrado." };

            if (agreement.Status != ConsignmentConstants.StatusActive &&
                agreement.Status != ConsignmentConstants.StatusSettling &&
                agreement.Status != ConsignmentConstants.StatusSettlementPending)
            {
                return new StockMovementResultDto
                {
                    Success = false,
                    ErrorCode = "INVALID_STATUS",
                    ErrorMessage = $"Contrato no status '{agreement.Status}' não está apto para acerto financeiro."
                };
            }

            var totalSold = agreement.Items.Sum(i => i.SoldQuantity);
            if (totalSold <= 0)
            {
                return new StockMovementResultDto
                {
                    Success = false,
                    ErrorCode = "NO_SALES_TO_SETTLE",
                    ErrorMessage = "Não há mercadorias vendidas para realizar acerto financeiro."
                };
            }

            decimal totalSettlementValue = agreement.Items.Sum(i => i.SoldQuantity * i.UnitAgreedPrice);

            // Integração Financeira Real com Idempotência Estrita por Acordo:
            if (agreement.Modality == ConsignmentConstants.ModalityInbound)
            {
                var netPayable = totalSettlementValue * (1 - (agreement.CommissionPercentage / 100m));
                var existingPayable = await _dbContext.FinancialPayables
                    .FirstOrDefaultAsync(p => p.TenantId == request.TenantId &&
                                              p.BranchId == agreement.BranchId &&
                                              p.SupplierId == agreement.SupplierId &&
                                              p.Description.Contains(agreement.AgreementNumber), cancellationToken);

                if (existingPayable == null)
                {
                    // Inbound: Ótica deve pagar ao Fornecedor o valor das mercadorias vendidas
                    // Descontando a comissão acordada da ótica se aplicável
                    var count = await _dbContext.FinancialPayables
                        .CountAsync(p => p.TenantId == request.TenantId && p.CreatedAt >= DateTimeOffset.UtcNow.Date, cancellationToken);
                    var payableNumber = $"PAG-CSG-{DateTime.UtcNow:yyyyMMdd}-{count + 1:D4}";

                    var payable = new FinancialPayable
                    {
                        Id = Guid.NewGuid(),
                        TenantId = request.TenantId,
                        BranchId = agreement.BranchId,
                        SupplierId = agreement.SupplierId,
                        PayableNumber = payableNumber,
                        Description = $"Acerto de vendas consignadas - Contrato {agreement.AgreementNumber}",
                        OriginalAmount = netPayable,
                        Amount = netPayable,
                        CompetenceDate = DateOnly.FromDateTime(DateTime.UtcNow),
                        IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
                        DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
                        Status = "OPEN",
                        Source = "manual",
                        DocumentNumber = agreement.AgreementNumber,
                        FiscalKey = request.FiscalDocumentKey ?? agreement.FiscalDocumentKey
                    };

                    _dbContext.FinancialPayables.Add(payable);
                }
            }
            else // OUTBOUND_CONSIGNMENT
            {
                var existingReceivable = await _dbContext.FinancialReceivables
                    .FirstOrDefaultAsync(r => r.TenantId == request.TenantId && r.OriginId == agreement.Id, cancellationToken);

                if (existingReceivable == null)
                {
                    // Outbound: Parceiro deve pagar à Ótica pelas mercadorias vendidas
                    var netReceivable = totalSettlementValue * (1 - (agreement.CommissionPercentage / 100m));
                    var count = await _dbContext.FinancialReceivables
                        .CountAsync(r => r.TenantId == request.TenantId && r.CreatedAt >= DateTimeOffset.UtcNow.Date, cancellationToken);
                    var recNumber = $"REC-CSG-{DateTime.UtcNow:yyyyMMdd}-{count + 1:D4}";

                    var receivable = new FinancialReceivable
                    {
                        Id = Guid.NewGuid(),
                        TenantId = request.TenantId,
                        BranchId = agreement.BranchId,
                        ReceivableNumber = recNumber,
                        Description = $"Acerto de vendas consignadas enviadas - Contrato {agreement.AgreementNumber}",
                        OriginalAmount = netReceivable,
                        Amount = netReceivable,
                        IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
                        DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
                        Status = "OPEN",
                        Source = "manual",
                        OriginType = "ConsignmentSettlement",
                        OriginId = agreement.Id,
                        PaymentMethod = "BOLETO"
                    };

                    _dbContext.FinancialReceivables.Add(receivable);
                }
            }

            // Atualiza status do contrato
            bool allProcessed = agreement.Items.All(i => (i.SoldQuantity + i.ReturnedQuantity) >= i.ReceivedOrShippedQuantity);
            agreement.Status = allProcessed ? ConsignmentConstants.StatusCompleted : ConsignmentConstants.StatusActive;
            if (!string.IsNullOrWhiteSpace(request.FiscalDocumentKey))
            {
                agreement.FiscalDocumentKey = request.FiscalDocumentKey;
                agreement.FiscalStatus = ConsignmentConstants.FiscalStatusAuthorized;
            }

            agreement.Version++;
            agreement.UpdatedAt = DateTimeOffset.UtcNow;

            _dbContext.ConsignmentEvents.Add(new ConsignmentEvent
            {
                Id = Guid.NewGuid(),
                TenantId = request.TenantId,
                ConsignmentAgreementId = agreement.Id,
                EventType = "SETTLED",
                Description = $"Acerto financeiro realizado no valor de R$ {totalSettlementValue:N2}. Título {(agreement.Modality == ConsignmentConstants.ModalityInbound ? "a pagar" : "a receber")} gerado no Financeiro.",
                UserId = request.UserId,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new StockMovementResultDto { Success = true, MovementId = agreement.Id };
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    // 6. CANCEL (CANCELAMENTO DO CONTRATO DE CONSIGNAÇÃO)
    public async Task<StockMovementResultDto> Handle(CancelConsignmentCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var agreement = await _dbContext.ConsignmentAgreements
                .Include(a => a.Items)
                .FirstOrDefaultAsync(a => a.Id == request.AgreementId && a.TenantId == request.TenantId, cancellationToken);

            if (agreement == null)
                return new StockMovementResultDto { Success = false, ErrorCode = "NOT_FOUND", ErrorMessage = "Contrato de consignação não encontrado." };

            if (agreement.Status == ConsignmentConstants.StatusCancelled || agreement.Status == ConsignmentConstants.StatusCompleted)
            {
                return new StockMovementResultDto
                {
                    Success = false,
                    ErrorCode = "INVALID_STATUS",
                    ErrorMessage = $"Contrato no status '{agreement.Status}' não pode ser cancelado."
                };
            }

            // Se o contrato já foi ativado e movimentou estoque:
            // Não pode cancelar se houver vendas registradas
            var hasSales = agreement.Items.Any(i => i.SoldQuantity > 0);
            if (hasSales)
            {
                return new StockMovementResultDto
                {
                    Success = false,
                    ErrorCode = "HAS_SALES",
                    ErrorMessage = "Não é permitido cancelar contrato com mercadorias já vendidas. Realize o acerto ou devolução."
                };
            }

            // Se houve recebimento ou remessa, estorna as quantidades pendentes de volta
            if (agreement.Status == ConsignmentConstants.StatusActive)
            {
                foreach (var item in agreement.Items)
                {
                    var pending = item.ReceivedOrShippedQuantity - item.ReturnedQuantity;
                    if (pending <= 0) continue;

                    if (agreement.Modality == ConsignmentConstants.ModalityInbound)
                    {
                        // Estorna entrada física de terceiro
                        var postingId = $"AUTO:CONSIGN_CANCEL_IN:{agreement.Id}:{item.Id}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
                        var movRequest = new StockMovementRequestDto
                        {
                            TenantId = request.TenantId,
                            BranchId = agreement.BranchId,
                            WarehouseId = agreement.WarehouseId,
                            ProductId = item.ProductId,
                            ProductVariantId = item.ProductVariantId,
                            PhysicalDelta = -pending,
                            ReservedDelta = 0,
                            BlockedDelta = 0,
                            QuarantineDelta = 0,
                            UnitCost = 0,
                            ValuationSource = "UNAVAILABLE",
                            MovementType = StockMovementTypes.ConsignmentReturn,
                            ReferenceType = "CONSIGNMENT",
                            ReferenceId = agreement.Id,
                            SourceModule = "inventory",
                            UserId = request.UserId,
                            CorrelationId = request.CorrelationId,
                            PostingId = postingId
                        };

                        var movResult = await _stockMovementService.RecordMovementAsync(movRequest, cancellationToken);
                        if (!movResult.Success)
                        {
                            await transaction.RollbackAsync(cancellationToken);
                            return movResult;
                        }
                    }
                    else
                    {
                        // Estorna mercadoria própria enviada, retornando ao disponível da ótica
                        var postingId = $"AUTO:CONSIGN_CANCEL_OUT:{agreement.Id}:{item.Id}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
                        var movRequest = new StockMovementRequestDto
                        {
                            TenantId = request.TenantId,
                            BranchId = agreement.BranchId,
                            WarehouseId = agreement.WarehouseId,
                            ProductId = item.ProductId,
                            ProductVariantId = item.ProductVariantId,
                            PhysicalDelta = pending,
                            ReservedDelta = 0,
                            BlockedDelta = 0,
                            QuarantineDelta = 0,
                            UnitCost = item.UnitCost,
                            ValuationSource = item.UnitCost != null ? "INVENTORY_WEIGHTED_AVERAGE" : "UNAVAILABLE",
                            MovementType = StockMovementTypes.ConsignmentShipmentReturn,
                            ReferenceType = "CONSIGNMENT",
                            ReferenceId = agreement.Id,
                            SourceModule = "inventory",
                            UserId = request.UserId,
                            CorrelationId = request.CorrelationId,
                            PostingId = postingId
                        };

                        var movResult = await _stockMovementService.RecordMovementAsync(movRequest, cancellationToken);
                        if (!movResult.Success)
                        {
                            await transaction.RollbackAsync(cancellationToken);
                            return movResult;
                        }
                    }

                    item.ReturnedQuantity += pending;
                    item.UpdatedAt = DateTimeOffset.UtcNow;
                }
            }

            agreement.Status = ConsignmentConstants.StatusCancelled;
            agreement.Version++;
            agreement.UpdatedAt = DateTimeOffset.UtcNow;

            _dbContext.ConsignmentEvents.Add(new ConsignmentEvent
            {
                Id = Guid.NewGuid(),
                TenantId = request.TenantId,
                ConsignmentAgreementId = agreement.Id,
                EventType = "CANCELLED",
                Description = $"Contrato de consignação cancelado. Motivo: {request.Reason}",
                UserId = request.UserId,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new StockMovementResultDto { Success = true, MovementId = agreement.Id };
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}

