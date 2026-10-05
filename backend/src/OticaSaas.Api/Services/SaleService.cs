using OticaSaas.Api.Contracts.Sales;
using OticaSaas.Domain.Entities;
using OticaSaas.Application.Modules.Sales.Services;

namespace OticaSaas.Api.Services;

public sealed class SaleService
{
    private readonly SaleDraftService _draftService;
    private readonly SalePaymentService _paymentService;
    private readonly SaleCancellationService _cancellationService;
    private readonly ISaleCompletionService _completionService;

    public SaleService(
        SaleDraftService draftService,
        SalePaymentService paymentService,
        SaleCancellationService cancellationService,
        ISaleCompletionService completionService)
    {
        _draftService = draftService;
        _paymentService = paymentService;
        _cancellationService = cancellationService;
        _completionService = completionService;
    }

    public async Task<Sale> CreateDraftAsync(Guid tenantId, Guid userId, CreateSaleDraftRequest request, CancellationToken cancellationToken)
    {
        return await _draftService.CreateDraftAsync(tenantId, userId, request, cancellationToken);
    }

    public async Task<Sale> AddItemAsync(Guid tenantId, Guid userId, Guid saleId, AddSaleItemRequest request, CancellationToken cancellationToken)
    {
        return await _draftService.AddItemAsync(tenantId, userId, saleId, request, cancellationToken);
    }

    public async Task<SalePayment> AddPaymentAsync(Guid tenantId, Guid userId, Guid saleId, AddSalePaymentRequest request, CancellationToken cancellationToken)
    {
        return await _paymentService.AddPaymentAsync(tenantId, userId, saleId, request, cancellationToken);
    }

    public async Task ResetPaymentsAsync(Guid tenantId, Guid saleId, CancellationToken cancellationToken)
    {
        await _paymentService.ResetPaymentsAsync(tenantId, saleId, cancellationToken);
    }

    public async Task<Sale> CompleteAsync(Guid tenantId, Guid userId, Guid saleId, CompleteSaleRequest request, CancellationToken cancellationToken)
    {
        var dto = new OticaSaas.Application.Modules.Sales.DTOs.CompleteSaleDto
        {
            IdempotencyKey = request.IdempotencyKey ?? Guid.NewGuid().ToString(),
            SaleNumber = null
        };
        return await _completionService.CompleteAsync(tenantId, userId, saleId, dto, cancellationToken);
    }

    public async Task<Sale> CancelAsync(Guid tenantId, Guid userId, Guid saleId, CancellationToken cancellationToken)
    {
        return await _cancellationService.CancelAsync(tenantId, userId, saleId, cancellationToken);
    }
}
