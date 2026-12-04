using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Application.Services.Returns;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.Returns.Handlers;

public class CreateReturnCommandHandler : IRequestHandler<Commands.CreateReturnCommand, Guid>
{
    private readonly AppDbContext _context;
    private readonly IReturnNumberGenerator _numberGenerator;

    public CreateReturnCommandHandler(AppDbContext context, IReturnNumberGenerator numberGenerator)
    {
        _context = context;
        _numberGenerator = numberGenerator;
    }

    public async Task<Guid> Handle(Commands.CreateReturnCommand request, CancellationToken cancellationToken)
    {
        using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);

        // Pessimistic lock to prevent concurrent over-returns
        // This ensures sequential evaluation of alreadyReturnedQty
        await _context.Database.ExecuteSqlRawAsync(
            "SELECT 1 FROM \"Sales\" WHERE \"Id\" = {0} AND \"TenantId\" = {1} FOR UPDATE", 
            request.OriginalSaleId, request.TenantId);

        var sale = await _context.Set<Sale>()
            .Include(s => s.Items)
            .FirstOrDefaultAsync(s => s.Id == request.OriginalSaleId && s.TenantId == request.TenantId, cancellationToken);

        if (sale == null)
            throw new NotFoundException(nameof(Sale), request.OriginalSaleId);

        // Consider only Draft, Pending, Approved, Completed (NOT Canceled, NOT Rejected)
        var existingReturns = await _context.Returns
            .Include(r => r.Items)
            .Where(r => r.OriginalSaleId == sale.Id 
                     && r.Status != ReturnStatus.Canceled 
                     && r.Status != "REJECTED")
            .ToListAsync(cancellationToken);

        var newReturn = new Return
        {
            Id = Guid.NewGuid(),
            TenantId = request.TenantId,
            BranchId = request.BranchId,
            CustomerId = request.CustomerId,
            SellerId = request.SellerId,
            OriginalSaleId = request.OriginalSaleId,
            Reason = request.Reason,
            Notes = request.Notes,
            Status = ReturnStatus.Draft,
            RefundStatus = RefundStatus.NoRefund,
            TotalRefundAmount = 0
        };

        decimal totalRefund = 0;

        foreach (var reqItem in request.Items)
        {
            var saleItem = sale.Items.FirstOrDefault(i => i.Id == reqItem.OriginalSaleItemId);
            if (saleItem == null)
                throw new ValidationException($"Item original {reqItem.OriginalSaleItemId} não encontrado na venda.");

            var alreadyReturnedQty = existingReturns
                .SelectMany(r => r.Items)
                .Where(i => i.OriginalSaleItemId == saleItem.Id)
                .Sum(i => i.Quantity);

            var remainingQty = saleItem.Quantity - alreadyReturnedQty;

            var prodName = !string.IsNullOrWhiteSpace(saleItem.ProductNameSnapshot) 
                ? saleItem.ProductNameSnapshot 
                : (!string.IsNullOrWhiteSpace(saleItem.Description) ? saleItem.Description : "Produto");

            if (reqItem.Quantity <= 0 || reqItem.Quantity > remainingQty)
                throw new ValidationException($"Quantidade {reqItem.Quantity} inválida para o item {prodName}. Disponível para devolução: {remainingQty}");

            // Uses original snapshot values
            var refundAmt = saleItem.UnitPriceSnapshot * reqItem.Quantity;
            // Optionally subtract discounts if pro-rated, assuming UnitPriceSnapshot already accounts for it or we just calculate straight.

            var retItem = new ReturnItem
            {
                Id = Guid.NewGuid(),
                ReturnId = newReturn.Id,
                TenantId = request.TenantId,
                OriginalSaleItemId = saleItem.Id,
                ProductId = saleItem.ProductId ?? Guid.Empty,
                ProductVariantId = saleItem.ProductVariantId,
                SellerId = Guid.Empty,
                ProductNameSnapshot = prodName,
                Quantity = reqItem.Quantity,
                UnitPriceSnapshot = saleItem.UnitPriceSnapshot,
                RefundAmount = refundAmt,
                HistoricalUnitCost = saleItem.UnitCostSnapshot,
                HistoricalTotalCost = saleItem.UnitCostSnapshot.HasValue ? Math.Round(reqItem.Quantity * saleItem.UnitCostSnapshot.Value, 4) : null,
                InventoryDisposition = reqItem.InventoryDisposition
            };

            newReturn.AddItem(retItem);
            totalRefund += refundAmt;
        }

        newReturn.TotalRefundAmount = totalRefund;

        var currentYear = DateTime.UtcNow.Year;
        newReturn.ReturnNumber = await _numberGenerator.GenerateNumberAsync(request.TenantId, request.BranchId, currentYear, cancellationToken);

        newReturn.AddEvent(new ReturnEventLog
        {
            ReturnId = newReturn.Id,
            BranchId = request.BranchId,
            TenantId = request.TenantId,
            UserId = request.UserId,
            EventType = "CREATED",
            ToStatus = ReturnStatus.Draft,
            Reason = request.Reason
        });

        _context.Returns.Add(newReturn);
        await _context.SaveChangesAsync(cancellationToken);

        await tx.CommitAsync(cancellationToken);

        return newReturn.Id;
    }
}
