using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Contracts.Sales;
using OticaSaas.Api.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public sealed class SalePaymentService
{
    private readonly AppDbContext _dbContext;
    private readonly AuditLogService _auditLogService;

    public SalePaymentService(AppDbContext dbContext, AuditLogService auditLogService)
    {
        _dbContext = dbContext;
        _auditLogService = auditLogService;
    }

    public async Task<SalePayment> AddPaymentAsync(Guid tenantId, Guid userId, Guid saleId, AddSalePaymentRequest request, CancellationToken cancellationToken)
    {
        if (request.Amount <= 0) throw new InvalidOperationException("Valor inválido.");

        var sale = await _dbContext.Sales
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == saleId && x.DeletedAt == null, cancellationToken);

        if (sale is null) throw new InvalidOperationException("Venda não encontrada.");
        if (!string.Equals(sale.Status, "draft", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Apenas vendas em rascunho podem ser alteradas.");

        if (!sale.CashSessionId.HasValue) throw new InvalidOperationException("Venda sem caixa vinculado.");

        var method = NormalizePaymentMethod(request.Method);

        var payment = new SalePayment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleId = sale.Id,
            BranchId = sale.BranchId,
            CashSessionId = sale.CashSessionId.Value,
            Method = method,
            Amount = request.Amount,
            PaidAt = DateTimeOffset.UtcNow,
            ProviderRef = request.ProviderRef,
            Notes = request.Notes,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
        };

        _dbContext.SalePayments.Add(payment);
        await _dbContext.SaveChangesAsync(cancellationToken);

        // Audit log
        await _auditLogService.LogAsync(
            tenantId: tenantId,
            action: "sale.payment_added",
            entityType: "SalePayment",
            entityId: payment.Id,
            actorUserId: userId,
            branchId: sale.BranchId,
            before: null,
            after: new { payment.Id, payment.SaleId, payment.Method, payment.Amount, payment.PaidAt, payment.ProviderRef },
            metadata: new Dictionary<string, object?>
            {
                ["sale_id"] = saleId,
                ["cash_session_id"] = sale.CashSessionId,
                ["source"] = "pdv"
            },
            cancellationToken: cancellationToken);

        return payment;
    }

    public async Task ResetPaymentsAsync(Guid tenantId, Guid saleId, CancellationToken cancellationToken)
    {
        await _dbContext.SalePayments
            .Where(x => x.TenantId == tenantId && x.SaleId == saleId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    private static string NormalizePaymentMethod(string? raw)
    {
        var m = (raw ?? "").Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(m)) m = PaymentMethodType.Pix;

        return m switch
        {
            PaymentMethodType.Pix => PaymentMethodType.Pix,
            PaymentMethodType.Cash => PaymentMethodType.Cash,
            PaymentMethodType.Card => PaymentMethodType.Card,
            PaymentMethodType.Credit => PaymentMethodType.Card,
            PaymentMethodType.Debit => PaymentMethodType.Card,
            "transfer" => "transfer",
            "boleto" => "boleto",
            _ => "other",
        };
    }
}
