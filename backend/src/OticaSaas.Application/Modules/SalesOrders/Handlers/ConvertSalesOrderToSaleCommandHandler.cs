using OticaSaas.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Application.Common.Interfaces;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.SalesOrders.Handlers;

public class ConvertSalesOrderToSaleCommandHandler : IRequestHandler<Commands.ConvertSalesOrderToSaleCommand, Guid>
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTime _dateTime;

    public ConvertSalesOrderToSaleCommandHandler(
        AppDbContext context,
        ICurrentUserService currentUser,
        IDateTime dateTime)
    {
        _context = context;
        _currentUser = currentUser;
        _dateTime = dateTime;
    }

    public async Task<Guid> Handle(Commands.ConvertSalesOrderToSaleCommand request, CancellationToken cancellationToken)
    {

        var order = await _context.SalesOrders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == request.SalesOrderId, cancellationToken);

        if (order == null)
            throw new NotFoundException(nameof(SalesOrder), request.SalesOrderId);

        if (order.Version != request.Version)
            throw new ConcurrencyException("O pedido foi alterado por outro usuário.");

        if (order.Status == SalesOrderStatus.Converted || order.Status == SalesOrderStatus.Canceled)
            throw new ValidationException($"Não é possível converter pedido com status {order.Status}.");

        var sale = new Sale
        {
            BranchId = order.BranchId,
            CustomerId = order.CustomerId,
            SellerUserId = order.SellerId,
            Type = "sale",
            Status = "draft", // Creates a Draft Sale, ZERO side effects on Finance/Stock
            SubtotalAmount = order.SubtotalAmount,
            DiscountAmount = order.GlobalDiscountAmount,
            TotalAmount = order.TotalAmount,
            Notes = order.Notes,
            SoldAt = _dateTime.Now
        };

        foreach (var item in order.Items)
        {
            sale.Items.Add(new SaleItem
            {
                ProductId = item.ProductId,
                ProductVariantId = item.ProductVariantId,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                DiscountAmount = item.DiscountAmount,
                TotalAmount = item.LineTotal
            });
        }

        order.Status = SalesOrderStatus.Converted;
        order.ConvertedAt = _dateTime.Now;
        order.Version++;

        order.AddEvent(new SalesOrderEventLog
        {
            EventType = "CONVERTED_TO_SALE",
            Reason = $"Convertido para venda {sale.SaleNumber}",
            UserId = _currentUser.UserId
        });

        _context.Sales.Add(sale);
        await _context.SaveChangesAsync(cancellationToken);

        return sale.Id;
    }
}
