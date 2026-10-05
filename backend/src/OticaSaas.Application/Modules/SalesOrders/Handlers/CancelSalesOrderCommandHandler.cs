using OticaSaas.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Application.Common.Interfaces;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.SalesOrders.Handlers;

public class CancelSalesOrderCommandHandler : IRequestHandler<Commands.CancelSalesOrderCommand, Unit>
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public CancelSalesOrderCommandHandler(AppDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Unit> Handle(Commands.CancelSalesOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _context.SalesOrders
            .FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken);

        if (order == null)
            throw new NotFoundException(nameof(SalesOrder), request.Id);

        if (order.Version != request.Version)
            throw new ConcurrencyException("O pedido foi alterado por outro usuário.");

        if (order.Status == SalesOrderStatus.Converted || order.Status == SalesOrderStatus.Canceled || order.Status == SalesOrderStatus.Expired)
            throw new ValidationException($"Não é possível cancelar pedido com status {order.Status}.");

        order.Status = SalesOrderStatus.Canceled;
        order.Version++;

        order.AddEvent(new SalesOrderEventLog
        {
            EventType = "CANCELED",
            Reason = request.Reason,
            UserId = _currentUser.UserId
        });

        order.Version++;

        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
