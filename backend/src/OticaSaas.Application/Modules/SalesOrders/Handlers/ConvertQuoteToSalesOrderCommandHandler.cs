using OticaSaas.Application.Common;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Application.Common.Interfaces;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Services;
using OticaSaas.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.SalesOrders.Handlers;

public class ConvertQuoteToSalesOrderCommandHandler : IRequestHandler<Commands.ConvertQuoteToSalesOrderCommand, Guid>
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTime _dateTime;
    private readonly ISalesOrderNumberGenerator _numberGenerator;
    private readonly IQuoteStatusEvaluator _quoteStatusEvaluator;

    public ConvertQuoteToSalesOrderCommandHandler(
        AppDbContext context,
        ICurrentTenant currentTenant,
        ICurrentUserService currentUser,
        IDateTime dateTime,
        ISalesOrderNumberGenerator numberGenerator,
        IQuoteStatusEvaluator quoteStatusEvaluator)
    {
        _context = context;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _dateTime = dateTime;
        _numberGenerator = numberGenerator;
        _quoteStatusEvaluator = quoteStatusEvaluator;
    }

    public async Task<Guid> Handle(Commands.ConvertQuoteToSalesOrderCommand request, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId ?? Guid.Empty;
        if (tenantId == Guid.Empty)
        {
            throw new UnauthorizedAccessException("TenantId inválido ou não autenticado.");
        }

        await using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);

            // 1. Pessimistic lock FOR UPDATE no PostgreSQL na linha do Quote
            var quote = await _context.Quotes
                .FromSqlInterpolated($"SELECT * FROM quotes WHERE tenant_id = {tenantId} AND id = {request.QuoteId} FOR UPDATE")
                .Include(q => q.Items)
                .FirstOrDefaultAsync(cancellationToken);

            if (quote == null)
            {
                throw new NotFoundException(nameof(Quote), request.QuoteId);
            }

            // 2. Validação de Filial (Cross-branch check)
            if (request.BranchId != Guid.Empty && quote.BranchId != request.BranchId)
            {
                throw new ValidationException($"Orçamento pertence à filial {quote.BranchId}, divergente da filial solicitada {request.BranchId}.");
            }

            var branchId = quote.BranchId;

            // 3. Checagem de Idempotência: Se o Quote já foi convertido, verificar se já existe o SalesOrder gerado
            if (quote.Status == QuoteStatus.Converted)
            {
                var existingOrder = await _context.SalesOrders
                    .AsNoTracking()
                    .FirstOrDefaultAsync(so => so.TenantId == tenantId && so.SourceQuoteId == quote.Id, cancellationToken);

                if (existingOrder != null)
                {
                    await tx.RollbackAsync(cancellationToken);
                    return existingOrder.Id;
                }

                throw new ValidationException("Orçamento já foi convertido, mas o pedido de venda correspondente não foi localizado.");
            }

            // 4. Checagem se já existe SalesOrder para este SourceQuoteId mesmo antes de commit
            var alreadyCreatedOrder = await _context.SalesOrders
                .AsNoTracking()
                .FirstOrDefaultAsync(so => so.TenantId == tenantId && so.SourceQuoteId == quote.Id, cancellationToken);

            if (alreadyCreatedOrder != null)
            {
                var nowIso = _dateTime.Now;
                await _context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE quotes SET status = {QuoteStatus.Converted}, version = version + 1, updated_at = {nowIso} WHERE tenant_id = {tenantId} AND id = {quote.Id}",
                    cancellationToken);
                _context.Entry(quote).State = EntityState.Unchanged;
                await tx.CommitAsync(cancellationToken);
                return alreadyCreatedOrder.Id;
            }

            // 5. Validação de OCC se version foi informada
            if (request.Version.HasValue && quote.Version != request.Version.Value)
            {
                throw new ConcurrencyException("O orçamento foi alterado por outro usuário (conflito de versão).");
            }

            // 6. Validação de Status e Validade via Evaluator
            var effectiveStatus = _quoteStatusEvaluator.GetEffectiveStatus(quote);
            if (effectiveStatus == QuoteStatus.Expired)
            {
                var nowIso = _dateTime.Now;
                await _context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE quotes SET status = {QuoteStatus.Expired}, version = version + 1, updated_at = {nowIso} WHERE tenant_id = {tenantId} AND id = {quote.Id}",
                    cancellationToken);
                _context.Entry(quote).State = EntityState.Unchanged;
                await tx.CommitAsync(cancellationToken);
                throw new ValidationException("Não é possível converter um orçamento expirado.");
            }

            if (quote.Status != QuoteStatus.Accepted && quote.Status != QuoteStatus.Open)
            {
                throw new ValidationException($"Não é possível converter um orçamento com status '{quote.Status}'. Apenas 'open' ou 'accepted' são conversíveis.");
            }

            // 7. Resolução de Cliente / Promoção de Prospect se CustomerId for nulo
            var customerId = quote.CustomerId;
            if (!customerId.HasValue)
            {
                var prospectName = !string.IsNullOrWhiteSpace(quote.ProspectNameSnapshot)
                    ? quote.ProspectNameSnapshot.Trim()
                    : "Cliente sem cadastro (Prospect)";

                var newCustomer = new Customer
                {
                    TenantId = tenantId,
                    OriginBranchId = branchId,
                    Name = prospectName,
                    Notes = $"Promovido automaticamente a partir do Orçamento #{quote.QuoteNumber}",
                    CustomerType = "individual"
                };

                _context.Customers.Add(newCustomer);
                await _context.SaveChangesAsync(cancellationToken);

                customerId = newCustomer.Id;
                quote.CustomerId = customerId;
            }

            // 8. Determinar Vendedor e Gerar Número do Pedido
            var sellerId = request.AssignedSellerId ?? quote.SellerId;
            var currentYear = _dateTime.Now.Year;
            var orderNumber = await _numberGenerator.GenerateNumberAsync(tenantId, branchId, currentYear, cancellationToken);

            var idempotencyKey = !string.IsNullOrWhiteSpace(request.IdempotencyKey)
                ? request.IdempotencyKey
                : $"quote-conv-{quote.Id}-{Guid.NewGuid()}";

            // 9. Instanciar SalesOrder com preservação integral de valores e snapshots
            var salesOrder = new SalesOrder
            {
                TenantId = tenantId,
                BranchId = branchId,
                CustomerId = customerId,
                SellerId = sellerId,
                SourceQuoteId = quote.Id,
                OrderNumber = orderNumber,
                Status = SalesOrderStatus.Draft,
                ValidUntil = quote.ValidUntil,
                PaymentTermsSnapshot = quote.PaymentTermsSnapshot,
                ConventionSnapshot = quote.ConventionSnapshot,
                Notes = quote.ExternalObservation,
                GlobalDiscountType = quote.GlobalDiscountType,
                GlobalDiscountValue = quote.GlobalDiscountValue,
                GlobalDiscountAmount = quote.GlobalDiscountAmount,
                SubtotalAmount = quote.SubtotalAmount,
                TotalAmount = quote.TotalAmount,
                IdempotencyKey = idempotencyKey,
                Version = 1
            };

            // 10. Mapear Itens do Orçamento com fidelidade matemática e snapshots
            foreach (var item in quote.Items)
            {
                var itemName = !string.IsNullOrWhiteSpace(item.ProductNameSnapshot)
                    ? item.ProductNameSnapshot
                    : (!string.IsNullOrWhiteSpace(item.Description) ? item.Description : "Produto Óptico");

                var itemUnitPrice = item.UnitPriceSnapshot > 0 ? item.UnitPriceSnapshot : item.UnitPrice;
                var itemLineTotal = item.LineTotal > 0 ? item.LineTotal : ((item.Quantity * itemUnitPrice) - item.DiscountAmount);

                salesOrder.AddItem(new SalesOrderItem
                {
                    TenantId = tenantId,
                    ItemType = !string.IsNullOrWhiteSpace(item.ItemType) ? item.ItemType : "PRODUCT",
                    ProductId = item.ProductId,
                    ProductVariantId = item.ProductVariantId,
                    Description = itemName,
                    Quantity = item.Quantity,
                    UnitPrice = itemUnitPrice,
                    DiscountType = item.DiscountType,
                    DiscountValue = item.DiscountValue,
                    DiscountAmount = item.DiscountAmount,
                    LineTotal = itemLineTotal
                });
            }

            // 11. Atualizar Quote via comando SQL atômico sob o lock FOR UPDATE e registrar eventos
            var oldQuoteStatus = quote.Status;
            var newQuoteVersion = quote.Version + 1;
            var now = _dateTime.Now;

            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE quotes SET status = {QuoteStatus.Converted}, version = {newQuoteVersion}, customer_id = {customerId}, updated_at = {now} WHERE tenant_id = {tenantId} AND id = {quote.Id}",
                cancellationToken);

            _context.Entry(quote).State = EntityState.Unchanged;

            var quoteEvent = new QuoteEventLog
            {
                QuoteId = quote.Id,
                EventType = QuoteEventType.StatusChanged,
                UserId = _currentUser.UserId,
                BranchId = branchId,
                FromStatus = oldQuoteStatus,
                ToStatus = QuoteStatus.Converted,
                Reason = $"Convertido para o Pedido de Venda {salesOrder.OrderNumber} (Id: {salesOrder.Id})",
                OccurredAt = now
            };
            _context.QuoteEventLogs.Add(quoteEvent);

            salesOrder.AddEvent(new SalesOrderEventLog
            {
                TenantId = tenantId,
                EventType = "CREATED_FROM_QUOTE",
                Reason = $"Criado a partir do orçamento {quote.QuoteNumber}",
                UserId = _currentUser.UserId,
                OldValue = null,
                NewValue = salesOrder.Status
            });

            _context.SalesOrders.Add(salesOrder);
            await _context.SaveChangesAsync(cancellationToken);

            await tx.CommitAsync(cancellationToken);

            return salesOrder.Id;
    }
}
