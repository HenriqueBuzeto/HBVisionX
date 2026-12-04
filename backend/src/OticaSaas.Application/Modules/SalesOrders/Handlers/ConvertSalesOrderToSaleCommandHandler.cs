using OticaSaas.Application.Common;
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
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTime _dateTime;

    public ConvertSalesOrderToSaleCommandHandler(
        AppDbContext context,
        ICurrentTenant currentTenant,
        ICurrentUserService currentUser,
        IDateTime dateTime)
    {
        _context = context;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _dateTime = dateTime;
    }

    public async Task<Guid> Handle(Commands.ConvertSalesOrderToSaleCommand request, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId ?? Guid.Empty;
        if (tenantId == Guid.Empty)
        {
            throw new UnauthorizedAccessException("TenantId inválido ou não autenticado.");
        }

        await using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);

            // 1. Pessimistic lock FOR UPDATE na linha do SalesOrder
            var order = await _context.SalesOrders
                .FromSqlInterpolated($"SELECT * FROM sales_orders WHERE tenant_id = {tenantId} AND id = {request.SalesOrderId} FOR UPDATE")
                .Include(o => o.Items)
                .FirstOrDefaultAsync(cancellationToken);

            if (order == null)
            {
                throw new NotFoundException(nameof(SalesOrder), request.SalesOrderId);
            }

            // 2. Validação de OCC
            if (request.Version > 0 && order.Version != request.Version)
            {
                throw new ConcurrencyException("O pedido foi alterado por outro usuário (conflito de versão).");
            }

            // 3. Checagem de Idempotência: se já convertido, buscar a venda correspondente gerada
            if (order.Status == SalesOrderStatus.Converted)
            {
                // Procurar venda associada a este pedido via nota/observação ou já existente
                var existingSale = await _context.Sales
                    .AsNoTracking()
                    .Where(s => s.TenantId == tenantId && s.BranchId == order.BranchId && s.Notes != null && s.Notes.Contains(order.OrderNumber))
                    .OrderByDescending(s => s.CreatedAt)
                    .FirstOrDefaultAsync(cancellationToken);

                if (existingSale != null)
                {
                    await tx.RollbackAsync(cancellationToken);
                    return existingSale.Id;
                }

                throw new ValidationException($"Não é possível converter pedido com status {order.Status}.");
            }

            if (order.Status == SalesOrderStatus.Canceled || order.Status == SalesOrderStatus.Expired)
            {
                throw new ValidationException($"Não é possível converter pedido com status {order.Status}.");
            }

            // 4. Instancia a Venda (Draft) - ZERO efeito colateral financeiro ou físico de estoque neste momento
            var sale = new Sale
            {
                TenantId = tenantId,
                BranchId = order.BranchId,
                CustomerId = order.CustomerId,
                SellerUserId = order.SellerId,
                SellerProfileId = order.SellerProfileId,
                Type = "sale",
                Status = "draft",
                SubtotalAmount = order.SubtotalAmount,
                DiscountAmount = order.GlobalDiscountAmount,
                TotalAmount = order.TotalAmount,
                Notes = $"Origem: Pedido {order.OrderNumber}" + (!string.IsNullOrWhiteSpace(order.Notes) ? $" | {order.Notes}" : ""),
                SoldAt = _dateTime.Now
            };

            // 5. Mapear itens com preenchimento correto das propriedades persistidas (Description, LineTotal, DiscountValue)
            foreach (var item in order.Items)
            {
                var itemDesc = !string.IsNullOrWhiteSpace(item.Description) ? item.Description : "Item Comercial";
                var lineTotal = item.LineTotal > 0 ? item.LineTotal : ((item.Quantity * item.UnitPrice) - item.DiscountAmount);

                sale.Items.Add(new SaleItem
                {
                    TenantId = tenantId,
                    BranchId = order.BranchId,
                    ProductId = item.ProductId,
                    ProductVariantId = item.ProductVariantId,
                    Description = itemDesc,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    DiscountValue = item.DiscountAmount,
                    LineTotal = lineTotal
                });
            }

            // 6. Atualizar status e versão do SalesOrder
            var oldStatus = order.Status;
            order.Status = SalesOrderStatus.Converted;
            order.ConvertedAt = _dateTime.Now;
            order.Version++;

            order.AddEvent(new SalesOrderEventLog
            {
                TenantId = tenantId,
                EventType = "CONVERTED_TO_SALE",
                Reason = $"Convertido para venda rascunho com sucesso (ID: {sale.Id})",
                UserId = _currentUser.UserId,
                OldValue = oldStatus,
                NewValue = SalesOrderStatus.Converted
            });

            _context.Sales.Add(sale);
            await _context.SaveChangesAsync(cancellationToken);

            await tx.CommitAsync(cancellationToken);

            return sale.Id;
    }
}
