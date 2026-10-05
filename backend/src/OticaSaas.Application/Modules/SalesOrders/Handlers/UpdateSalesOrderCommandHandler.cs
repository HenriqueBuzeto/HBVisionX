using OticaSaas.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Application.Common.Interfaces;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.SalesOrders.Handlers;

public class UpdateSalesOrderCommandHandler : IRequestHandler<Commands.UpdateSalesOrderCommand, Unit>
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public UpdateSalesOrderCommandHandler(AppDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Unit> Handle(Commands.UpdateSalesOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _context.SalesOrders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken);

        if (order == null)
            throw new NotFoundException(nameof(SalesOrder), request.Id);

        if (order.Version != request.Version)
            throw new ConcurrencyException("O pedido foi alterado por outro usuário.");

        if (order.Status != SalesOrderStatus.Draft)
            throw new ConcurrencyException("Ordem de serviço foi modificada por outro usuário.");

        if (order.Status != SalesOrderStatus.Draft)
            throw new ValidationException($"Não é possível editar pedido com status {order.Status}.");

        order.CustomerId = request.CustomerId;
        order.Notes = request.Notes;

        order.ClearItems();
        
        decimal subtotal = 0;
        foreach (var item in request.Items)
        {
            var lineTotal = item.Quantity * item.UnitPrice;
            subtotal += lineTotal;

            order.AddItem(new SalesOrderItem
            {
                ItemType = item.ItemType,
                ProductId = item.ProductId,
                ProductVariantId = item.ProductVariantId,
                Description = item.Description,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                LineTotal = lineTotal
            });
        }

        order.SubtotalAmount = subtotal;
        order.TotalAmount = subtotal;

        order.Version++;

        order.AddEvent(new SalesOrderEventLog
        {
            EventType = "UPDATED",
            Reason = "Edição manual",
            UserId = _currentUser.UserId
        });

        order.Version++;

        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
