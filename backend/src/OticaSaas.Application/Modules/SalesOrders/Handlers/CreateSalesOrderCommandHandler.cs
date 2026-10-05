using OticaSaas.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common.Interfaces;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.SalesOrders.Handlers;

public class CreateSalesOrderCommandHandler : IRequestHandler<Commands.CreateSalesOrderCommand, Guid>
{
    private readonly AppDbContext _context;
    private readonly ISalesOrderNumberGenerator _numberGenerator;
    private readonly ICurrentUserService _currentUser;

    public CreateSalesOrderCommandHandler(AppDbContext context, ISalesOrderNumberGenerator numberGenerator, ICurrentUserService currentUser)
    {
        _context = context;
        _numberGenerator = numberGenerator;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(Commands.CreateSalesOrderCommand request, CancellationToken cancellationToken)
    {
        var currentYear = System.DateTimeOffset.Now.Year;
        // TenantId would ideally come from request/context, but for this snippet we assume it's available or we pass Guid.Empty
        var tenantId = request.TenantId != Guid.Empty ? request.TenantId : Guid.NewGuid(); 
        
        var orderNumber = await _numberGenerator.GenerateNumberAsync(tenantId, request.BranchId, currentYear, cancellationToken);

        var order = new SalesOrder
        {
            BranchId = request.BranchId,
            CustomerId = request.CustomerId,
            SellerId = request.SellerId ?? _currentUser.UserId,
            OrderNumber = orderNumber,
            Status = SalesOrderStatus.Draft,
            Notes = request.Notes,
        };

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

        order.AddEvent(new SalesOrderEventLog
        {
            EventType = "CREATED",
            Reason = "Criado manualmente",
            UserId = _currentUser.UserId
        });

        _context.SalesOrders.Add(order);
        await _context.SaveChangesAsync(cancellationToken);

        return order.Id;
    }
}
