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

public class ConvertQuoteToSalesOrderCommandHandler : IRequestHandler<Commands.ConvertQuoteToSalesOrderCommand, Guid>
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTime _dateTime;
    private readonly ISalesOrderNumberGenerator _numberGenerator;

    public ConvertQuoteToSalesOrderCommandHandler(
        AppDbContext context,
        ICurrentUserService currentUser,
        IDateTime dateTime,
        ISalesOrderNumberGenerator numberGenerator)
    {
        _context = context;
        _currentUser = currentUser;
        _dateTime = dateTime;
        _numberGenerator = numberGenerator;
    }

    public async Task<Guid> Handle(Commands.ConvertQuoteToSalesOrderCommand request, CancellationToken cancellationToken)
    {
        var quote = await _context.Quotes
            .Include(q => q.Items)
            .FirstOrDefaultAsync(q => q.Id == request.QuoteId, cancellationToken);

        if (quote == null)
            throw new NotFoundException(nameof(Quote), request.QuoteId);

        if (quote.Status != QuoteStatus.Accepted && quote.Status != QuoteStatus.Open)
            throw new ValidationException($"Não é possível converter um orçamento com status {quote.Status}.");

        var sellerId = request.AssignedSellerId ?? quote.SellerId;
        var currentYear = _dateTime.Now.Year;
        
        using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        
        var orderNumber = await _numberGenerator.GenerateNumberAsync(quote.TenantId, request.BranchId, currentYear, cancellationToken);

        var salesOrder = new SalesOrder
        {
            BranchId = request.BranchId,
            CustomerId = quote.CustomerId,
            SellerId = sellerId,
            SourceQuoteId = quote.Id,
            OrderNumber = orderNumber,
            Status = SalesOrderStatus.Draft, // We can start as Draft or Confirmed depending on rules. Let's say Draft.
            ValidUntil = quote.ValidUntil,
            PaymentTermsSnapshot = quote.PaymentTermsSnapshot,
            ConventionSnapshot = quote.ConventionSnapshot,
            Notes = quote.ExternalObservation,
            GlobalDiscountType = quote.GlobalDiscountType,
            GlobalDiscountValue = quote.GlobalDiscountValue,
            GlobalDiscountAmount = quote.GlobalDiscountAmount,
            TotalAmount = quote.TotalAmount,
            IdempotencyKey = Guid.NewGuid().ToString()
        };

        foreach (var item in quote.Items)
        {
            salesOrder.AddItem(new SalesOrderItem
            {
                ItemType = item.ItemType,
                ProductId = item.ProductId,
                ProductVariantId = item.ProductVariantId,
                Description = item.Description,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                DiscountType = item.DiscountType,
                DiscountValue = item.DiscountValue,
                DiscountAmount = item.DiscountAmount,
                LineTotal = item.LineTotal
            });
        }

        // Marcar quote como Convertido
        quote.Status = QuoteStatus.Converted;
        salesOrder.AddEvent(new SalesOrderEventLog
        {
            EventType = "CREATED_FROM_QUOTE",
            Reason = $"Criado a partir do orçamento {quote.QuoteNumber}",
            UserId = _currentUser.UserId
        });
        
        quote.Status = QuoteStatus.Converted;

        _context.SalesOrders.Add(salesOrder);
        await _context.SaveChangesAsync(cancellationToken);
        
        await tx.CommitAsync(cancellationToken);

        return salesOrder.Id;
    }
}
