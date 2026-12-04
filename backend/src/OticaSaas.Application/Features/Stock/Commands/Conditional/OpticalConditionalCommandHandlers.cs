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

namespace OticaSaas.Application.Features.Stock.Commands.Conditional;

public class OpticalConditionalCommandHandlers :
    IRequestHandler<CreateOpticalConditionalCommand, Guid>,
    IRequestHandler<DispatchOpticalConditionalCommand, StockMovementResultDto>,
    IRequestHandler<ReturnOpticalConditionalCommand, StockMovementResultDto>,
    IRequestHandler<ConvertOpticalConditionalToSaleCommand, StockMovementResultDto>,
    IRequestHandler<CancelOpticalConditionalCommand, bool>
{
    private readonly AppDbContext _dbContext;
    private readonly StockMovementService _stockMovementService;

    public OpticalConditionalCommandHandlers(AppDbContext dbContext, StockMovementService stockMovementService)
    {
        _dbContext = dbContext;
        _stockMovementService = stockMovementService;
    }

    // 1. CREATE CONDITIONAL
    public async Task<Guid> Handle(CreateOpticalConditionalCommand request, CancellationToken cancellationToken)
    {
        if (request.Items == null || !request.Items.Any())
            throw new ArgumentException("A condicional deve conter pelo menos uma armação/óculos.");

        var customer = await _dbContext.Customers
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId && c.TenantId == request.TenantId, cancellationToken);
        if (customer == null)
            throw new InvalidOperationException("Cliente informado não encontrado no sistema.");

        var branch = await _dbContext.Branches
            .FirstOrDefaultAsync(b => b.Id == request.BranchId && b.TenantId == request.TenantId, cancellationToken);
        if (branch == null || branch.DeletedAt.HasValue)
            throw new InvalidOperationException("Filial informada está inválida ou inativa.");

        var warehouse = await _dbContext.Warehouses
            .FirstOrDefaultAsync(w => w.Id == request.WarehouseId && w.TenantId == request.TenantId, cancellationToken);
        if (warehouse == null || !warehouse.IsActive || warehouse.BranchId != branch.Id)
            throw new InvalidOperationException("Depósito não pertence à filial selecionada ou está inativo.");

        // Valida disponibilidade de estoque para cada item
        foreach (var item in request.Items)
        {
            if (item.Quantity <= 0)
                throw new ArgumentException("Quantidade do item deve ser maior que zero.");

            var balance = await _dbContext.StockBalances
                .FirstOrDefaultAsync(b => b.TenantId == request.TenantId &&
                                          b.BranchId == request.BranchId &&
                                          b.WarehouseId == request.WarehouseId &&
                                          b.ProductId == item.ProductId &&
                                          b.ProductVariantId == item.ProductVariantId, cancellationToken);

            var available = balance?.AvailableQuantity ?? 0;
            if (available < item.Quantity)
            {
                throw new InvalidOperationException($"Saldo insuficiente para o produto '{item.ProductId}'. Disponível: {available}, Solicitado: {item.Quantity}.");
            }
        }

        var countToday = await _dbContext.OpticalConditionals
            .CountAsync(c => c.TenantId == request.TenantId && c.CreatedAt >= DateTimeOffset.UtcNow.Date, cancellationToken);

        var number = $"CND-{DateTime.UtcNow:yyyyMMdd}-{countToday + 1:D4}";

        var conditional = new OpticalConditional
        {
            Id = Guid.NewGuid(),
            TenantId = request.TenantId,
            ConditionalNumber = number,
            BranchId = request.BranchId,
            WarehouseId = request.WarehouseId,
            CustomerId = request.CustomerId,
            ResponsibleUserId = request.UserId,
            DueDate = DateTimeOffset.UtcNow.AddDays(request.ReturnDaysLimit > 0 ? request.ReturnDaysLimit : 7),
            FiscalDueDate = DateTimeOffset.UtcNow.AddDays(60), // Artigo 319 do RICMS/SP (suspensão por até 60 dias)
            Status = ConditionalConstants.StatusDraft,
            FiscalFramework = request.FiscalFramework ?? ConditionalConstants.FiscalFrameworkInternalDispensed,
            FiscalStatus = ConditionalConstants.FiscalStatusNotRequired,
            Notes = request.Notes,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        foreach (var reqItem in request.Items)
        {
            conditional.Items.Add(new OpticalConditionalItem
            {
                Id = Guid.NewGuid(),
                TenantId = request.TenantId,
                OpticalConditionalId = conditional.Id,
                ProductId = reqItem.ProductId,
                ProductVariantId = reqItem.ProductVariantId,
                DeliveredQuantity = reqItem.Quantity,
                ReturnedQuantity = 0,
                ConvertedQuantity = 0,
                DamagedQuantity = 0,
                ReferencePrice = reqItem.ReferencePrice,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });
        }

        conditional.Events.Add(new OpticalConditionalEvent
        {
            Id = Guid.NewGuid(),
            TenantId = request.TenantId,
            OpticalConditionalId = conditional.Id,
            EventType = "CREATED",
            Description = $"Condicional criada com {conditional.Items.Count} itens.",
            UserId = request.UserId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });

        _dbContext.OpticalConditionals.Add(conditional);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return conditional.Id;
    }

    // 2. DISPATCH (SAÍDA DA MERCADORIA COM O CLIENTE)
    public async Task<StockMovementResultDto> Handle(DispatchOpticalConditionalCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var conditional = await _dbContext.OpticalConditionals
                .Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.Id == request.ConditionalId && c.TenantId == request.TenantId, cancellationToken);

            if (conditional == null)
                return new StockMovementResultDto { Success = false, ErrorCode = "NOT_FOUND", ErrorMessage = "Condicional não encontrada." };

            if (conditional.Status != ConditionalConstants.StatusDraft && conditional.Status != ConditionalConstants.StatusPendingApproval)
            {
                return new StockMovementResultDto
                {
                    Success = false,
                    ErrorCode = "INVALID_STATUS",
                    ErrorMessage = $"Condicional com status '{conditional.Status}' não pode ser despachada."
                };
            }

            // Exige enquadramento fiscal prévio se interestadual ou remessa com emissão requerida
            if (conditional.FiscalFramework == ConditionalConstants.FiscalFrameworkInterstateRequired && conditional.FiscalStatus != ConditionalConstants.FiscalStatusAuthorized)
            {
                return new StockMovementResultDto
                {
                    Success = false,
                    ErrorCode = "FISCAL_REQUIREMENT_UNMET",
                    ErrorMessage = "A remessa interestadual exige documento fiscal autorizado antes do despacho."
                };
            }

            // Movimenta saída física de cada armação no Ledger oficial (CONDITIONAL_OUT)
            foreach (var item in conditional.Items)
            {
                var postingId = $"AUTO:CONDITIONAL_OUT:{conditional.Id}:{item.Id}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

                var balance = await _dbContext.StockBalances
                    .FirstOrDefaultAsync(b => b.TenantId == request.TenantId &&
                                              b.BranchId == conditional.BranchId &&
                                              b.WarehouseId == conditional.WarehouseId &&
                                              b.ProductId == item.ProductId &&
                                              b.ProductVariantId == item.ProductVariantId, cancellationToken);

                var unitCost = balance?.AverageCost;

                var movRequest = new StockMovementRequestDto
                {
                    TenantId = request.TenantId,
                    BranchId = conditional.BranchId,
                    WarehouseId = conditional.WarehouseId,
                    ProductId = item.ProductId,
                    ProductVariantId = item.ProductVariantId,
                    PhysicalDelta = -item.DeliveredQuantity,
                    ReservedDelta = 0,
                    BlockedDelta = 0,
                    QuarantineDelta = 0,
                    UnitCost = unitCost,
                    ValuationSource = unitCost != null ? "INVENTORY_WEIGHTED_AVERAGE" : "UNAVAILABLE",
                    MovementType = StockMovementTypes.ConditionalOut,
                    ReferenceType = "CONDITIONAL",
                    ReferenceId = conditional.Id,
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

                item.UnitCost = unitCost;
                item.UpdatedAt = DateTimeOffset.UtcNow;
            }

            conditional.Status = ConditionalConstants.StatusOutWithCustomer;
            conditional.DispatchedAt = DateTimeOffset.UtcNow;
            conditional.TermAcceptedHash = request.TermAcceptedHash;
            conditional.TermAcceptedAt = string.IsNullOrWhiteSpace(request.TermAcceptedHash) ? null : DateTimeOffset.UtcNow;
            conditional.Version++;
            conditional.UpdatedAt = DateTimeOffset.UtcNow;

            _dbContext.OpticalConditionalEvents.Add(new OpticalConditionalEvent
            {
                Id = Guid.NewGuid(),
                TenantId = request.TenantId,
                OpticalConditionalId = conditional.Id,
                EventType = "DISPATCHED",
                Description = "Armações entregues ao cliente para prova e experimentação.",
                UserId = request.UserId,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new StockMovementResultDto { Success = true, MovementId = conditional.Id };
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    // 3. RETURN (DEVOLUÇÃO DAS ARMAÇÕES NÃO ADQUIRIDAS)
    public async Task<StockMovementResultDto> Handle(ReturnOpticalConditionalCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var conditional = await _dbContext.OpticalConditionals
                .Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.Id == request.ConditionalId && c.TenantId == request.TenantId, cancellationToken);

            if (conditional == null)
                return new StockMovementResultDto { Success = false, ErrorCode = "NOT_FOUND", ErrorMessage = "Condicional não encontrada." };

            if (conditional.Status != ConditionalConstants.StatusOutWithCustomer &&
                conditional.Status != ConditionalConstants.StatusPartiallyReturned &&
                conditional.Status != ConditionalConstants.StatusPartiallyConverted &&
                conditional.Status != ConditionalConstants.StatusOverdue)
            {
                return new StockMovementResultDto
                {
                    Success = false,
                    ErrorCode = "INVALID_STATUS",
                    ErrorMessage = $"Condicional no status '{conditional.Status}' não aceita devoluções."
                };
            }

            foreach (var reqItem in request.Items)
            {
                var item = conditional.Items.FirstOrDefault(i => i.Id == reqItem.ItemId);
                if (item == null) continue;

                var totalToReturn = reqItem.ReturnedQuantity + reqItem.DamagedQuantity;
                if (totalToReturn <= 0) continue;

                var pendingQuantity = item.DeliveredQuantity - item.ReturnedQuantity - item.ConvertedQuantity - item.DamagedQuantity;
                if (totalToReturn > pendingQuantity)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return new StockMovementResultDto
                    {
                        Success = false,
                        ErrorCode = "EXCEEDS_PENDING",
                        ErrorMessage = $"Quantidade informada para devolução ({totalToReturn}) excede o saldo pendente ({pendingQuantity}) do item."
                    };
                }

                // 1. Itens íntegros retornam ao estoque disponível
                if (reqItem.ReturnedQuantity > 0)
                {
                    item.ReturnedQuantity += reqItem.ReturnedQuantity;
                    var postingId = $"AUTO:CONDITIONAL_RETURN:{conditional.Id}:{item.Id}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

                    var movRequest = new StockMovementRequestDto
                    {
                        TenantId = request.TenantId,
                        BranchId = conditional.BranchId,
                        WarehouseId = conditional.WarehouseId,
                        ProductId = item.ProductId,
                        ProductVariantId = item.ProductVariantId,
                        PhysicalDelta = reqItem.ReturnedQuantity,
                        ReservedDelta = 0,
                        BlockedDelta = 0,
                        QuarantineDelta = 0,
                        UnitCost = item.UnitCost,
                        ValuationSource = item.UnitCost != null ? "INVENTORY_WEIGHTED_AVERAGE" : "UNAVAILABLE",
                        MovementType = StockMovementTypes.ConditionalReturn,
                        ReferenceType = "CONDITIONAL",
                        ReferenceId = conditional.Id,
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

                // 2. Itens avariados retornam como Bloqueados (BlockedQuantity) para inspeção/conserto
                if (reqItem.DamagedQuantity > 0)
                {
                    item.DamagedQuantity += reqItem.DamagedQuantity;
                    var postingId = $"AUTO:CONDITIONAL_DAMAGED:{conditional.Id}:{item.Id}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

                    var movRequest = new StockMovementRequestDto
                    {
                        TenantId = request.TenantId,
                        BranchId = conditional.BranchId,
                        WarehouseId = conditional.WarehouseId,
                        ProductId = item.ProductId,
                        ProductVariantId = item.ProductVariantId,
                        PhysicalDelta = reqItem.DamagedQuantity,
                        ReservedDelta = 0,
                        BlockedDelta = reqItem.DamagedQuantity,
                        QuarantineDelta = 0,
                        UnitCost = item.UnitCost,
                        ValuationSource = item.UnitCost != null ? "INVENTORY_WEIGHTED_AVERAGE" : "UNAVAILABLE",
                        MovementType = StockMovementTypes.Block,
                        ReferenceType = "CONDITIONAL",
                        ReferenceId = conditional.Id,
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

                if (!string.IsNullOrWhiteSpace(reqItem.InspectionNotes))
                {
                    item.ReturnInspectionNotes = reqItem.InspectionNotes;
                }
                item.UpdatedAt = DateTimeOffset.UtcNow;
            }

            // Atualiza status da condicional
            bool allResolved = conditional.Items.All(i => (i.ReturnedQuantity + i.ConvertedQuantity + i.DamagedQuantity) >= i.DeliveredQuantity);
            bool hasConverted = conditional.Items.Any(i => i.ConvertedQuantity > 0);

            if (allResolved)
            {
                conditional.Status = hasConverted ? ConditionalConstants.StatusConvertedToSale : ConditionalConstants.StatusReturned;
            }
            else
            {
                conditional.Status = ConditionalConstants.StatusPartiallyReturned;
            }

            conditional.Version++;
            conditional.UpdatedAt = DateTimeOffset.UtcNow;
            _dbContext.OpticalConditionalEvents.Add(new OpticalConditionalEvent
            {
                Id = Guid.NewGuid(),
                TenantId = request.TenantId,
                OpticalConditionalId = conditional.Id,
                EventType = "RETURNED",
                Description = "Devolução física registrada e inspecionada.",
                UserId = request.UserId,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new StockMovementResultDto { Success = true, MovementId = conditional.Id };
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    // 4. CONVERT TO SALE (CONVERSÃO EM VENDA SEM DUPLA BAIXA FÍSICA)
    public async Task<StockMovementResultDto> Handle(ConvertOpticalConditionalToSaleCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var conditional = await _dbContext.OpticalConditionals
                .Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.Id == request.ConditionalId && c.TenantId == request.TenantId, cancellationToken);

            if (conditional == null)
                return new StockMovementResultDto { Success = false, ErrorCode = "NOT_FOUND", ErrorMessage = "Condicional não encontrada." };

            if (conditional.Status != ConditionalConstants.StatusOutWithCustomer &&
                conditional.Status != ConditionalConstants.StatusPartiallyReturned &&
                conditional.Status != ConditionalConstants.StatusPartiallyConverted &&
                conditional.Status != ConditionalConstants.StatusOverdue)
            {
                return new StockMovementResultDto
                {
                    Success = false,
                    ErrorCode = "INVALID_STATUS",
                    ErrorMessage = $"Condicional no status '{conditional.Status}' não pode ser convertida em venda."
                };
            }

            foreach (var reqItem in request.Items)
            {
                var item = conditional.Items.FirstOrDefault(i => i.Id == reqItem.ItemId);
                if (item == null || reqItem.QuantityToConvert <= 0) continue;

                var pendingQuantity = item.DeliveredQuantity - item.ReturnedQuantity - item.ConvertedQuantity - item.DamagedQuantity;
                if (reqItem.QuantityToConvert > pendingQuantity)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return new StockMovementResultDto
                    {
                        Success = false,
                        ErrorCode = "EXCEEDS_PENDING",
                        ErrorMessage = $"Quantidade para conversão ({reqItem.QuantityToConvert}) excede o saldo pendente ({pendingQuantity})."
                    };
                }

                // O item JÁ saiu fisicamente do estoque no despacho (CONDITIONAL_OUT).
                // Portanto, não realizamos uma segunda baixa física de PhysicalDelta.
                // Registramos o evento contábil e comercial de efetivação da venda.
                item.ConvertedQuantity += reqItem.QuantityToConvert;
                item.UpdatedAt = DateTimeOffset.UtcNow;
            }

            // Integração Comercial Real: Criação da Venda Oficial no Módulo Comercial
            var saleId = Guid.NewGuid();
            var saleNumber = $"VND-CND-{DateTime.UtcNow:yyyyMMdd}-{conditional.ConditionalNumber.Split('-').Last()}";

            Guid? validSellerUserId = null;
            if (request.UserId != Guid.Empty && await _dbContext.Users.AnyAsync(u => u.Id == request.UserId, cancellationToken))
            {
                validSellerUserId = request.UserId;
            }

            var sale = new Sale
            {
                Id = saleId,
                TenantId = request.TenantId,
                BranchId = conditional.BranchId,
                CustomerId = conditional.CustomerId,
                SellerUserId = validSellerUserId,
                SaleNumber = saleNumber,
                Type = "sale",
                Status = "completed",
                Notes = $"Venda gerada por conversão da condicional óptica {conditional.ConditionalNumber}",
                SoldAt = DateTimeOffset.UtcNow
            };

            decimal subtotal = 0;
            foreach (var reqItem in request.Items)
            {
                var item = conditional.Items.FirstOrDefault(i => i.Id == reqItem.ItemId);
                if (item == null || reqItem.QuantityToConvert <= 0) continue;

                var unitPrice = reqItem.FinalSalePrice > 0 ? reqItem.FinalSalePrice : item.ReferencePrice;
                var lineTotal = unitPrice * reqItem.QuantityToConvert;
                subtotal += lineTotal;

                sale.Items.Add(new SaleItem
                {
                    Id = Guid.NewGuid(),
                    TenantId = request.TenantId,
                    SaleId = saleId,
                    BranchId = conditional.BranchId,
                    ProductId = item.ProductId,
                    ProductVariantId = item.ProductVariantId,
                    Description = $"Armação/Óculos (Conversão CND {conditional.ConditionalNumber})",
                    Quantity = reqItem.QuantityToConvert,
                    UnitPrice = unitPrice,
                    LineTotal = lineTotal,
                    UnitCostSnapshot = item.UnitCost,
                    TotalCostSnapshot = item.UnitCost.HasValue ? item.UnitCost.Value * reqItem.QuantityToConvert : null,
                    CostSource = item.UnitCost != null ? "INVENTORY_WEIGHTED_AVERAGE" : "UNAVAILABLE",
                    CostStatus = item.UnitCost != null ? "FINAL" : "UNAVAILABLE",
                    CostCapturedAt = DateTimeOffset.UtcNow
                });
            }

            sale.SubtotalAmount = subtotal;
            sale.TotalAmount = subtotal;
            _dbContext.Sales.Add(sale);

            bool allResolved = conditional.Items.All(i => (i.ReturnedQuantity + i.ConvertedQuantity + i.DamagedQuantity) >= i.DeliveredQuantity);
            conditional.Status = allResolved ? ConditionalConstants.StatusConvertedToSale : ConditionalConstants.StatusPartiallyConverted;
            conditional.Version++;
            conditional.UpdatedAt = DateTimeOffset.UtcNow;

            _dbContext.OpticalConditionalEvents.Add(new OpticalConditionalEvent
            {
                Id = Guid.NewGuid(),
                TenantId = request.TenantId,
                OpticalConditionalId = conditional.Id,
                EventType = "CONVERTED",
                Description = $"Itens selecionados convertidos em venda comercial definitiva ({saleNumber}).",
                UserId = request.UserId,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new StockMovementResultDto { Success = true, MovementId = conditional.Id };
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    // 5. CANCEL CONDITIONAL
    public async Task<bool> Handle(CancelOpticalConditionalCommand request, CancellationToken cancellationToken)
    {
        var conditional = await _dbContext.OpticalConditionals
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.Id == request.ConditionalId && c.TenantId == request.TenantId, cancellationToken);

        if (conditional == null)
            throw new InvalidOperationException("Condicional não encontrada.");

        // Condicional só pode ser cancelada diretamente se ainda não saiu fisicamente (DRAFT ou PENDING_APPROVAL)
        if (conditional.Status != ConditionalConstants.StatusDraft && conditional.Status != ConditionalConstants.StatusPendingApproval)
        {
            throw new InvalidOperationException($"Condicional com status '{conditional.Status}' não pode ser cancelada sem a devolução prévia dos produtos.");
        }

        conditional.Status = ConditionalConstants.StatusCancelled;
        conditional.Version++;
        conditional.UpdatedAt = DateTimeOffset.UtcNow;

        _dbContext.OpticalConditionalEvents.Add(new OpticalConditionalEvent
        {
            Id = Guid.NewGuid(),
            TenantId = request.TenantId,
            OpticalConditionalId = conditional.Id,
            EventType = "CANCELLED",
            Description = $"Condicional cancelada. Motivo: {request.Reason ?? "Cancelamento pelo operador."}",
            UserId = request.UserId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
