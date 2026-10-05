using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Sales.DTOs;
using OticaSaas.Application.Modules.Sales.Queries;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Sales.Handlers;

public class GetSaleByIdQueryHandler : IQueryHandler<GetSaleByIdQuery, Result<SaleDto>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly SalesRepository _repository;
    private readonly ILogger<GetSaleByIdQueryHandler> _logger;

    public GetSaleByIdQueryHandler(
        ICurrentTenant currentTenant,
        SalesRepository repository,
        ILogger<GetSaleByIdQueryHandler> logger)
    {
        _currentTenant = currentTenant;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<SaleDto>> Handle(GetSaleByIdQuery query, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
            return Result<SaleDto>.Failure("Tenant não autenticado");

        var sale = await _repository.GetByIdAsync(query.Id, _currentTenant.TenantId!.Value, cancellationToken);

        if (sale == null)
        {
            _logger.LogWarning("Venda não encontrada - TenantId: {TenantId} - SaleId: {SaleId}", _currentTenant.TenantId, query.Id);
            return Result<SaleDto>.Failure("Venda não encontrada.");
        }

        var dto = new SaleDto
        {
            Id = sale.Id,
            TenantId = sale.TenantId,
            BranchId = sale.BranchId,
            CustomerId = sale.CustomerId,
            DoctorId = sale.DoctorId,
            SellerUserId = sale.SellerUserId,
            SellerProfileId = sale.SellerProfileId,
            CashSessionId = sale.CashSessionId,
            SaleNumber = sale.SaleNumber,
            Type = sale.Type,
            Status = sale.Status,
            SubtotalAmount = sale.SubtotalAmount,
            DiscountAmount = sale.DiscountAmount,
            TotalAmount = sale.TotalAmount,
            Notes = sale.Notes,
            SoldAt = sale.SoldAt,
            CreatedAt = sale.CreatedAt,
            UpdatedAt = sale.UpdatedAt,
            BranchName = sale.Branch?.Name,
            CustomerName = sale.Customer?.Name,
            DoctorName = sale.Doctor?.Name,
            SellerUserName = sale.SellerUser?.Name,
            SellerProfileName = sale.SellerProfile?.User?.Name
        };

        _logger.LogInformation("Venda obtida - TenantId: {TenantId} - SaleId: {SaleId} - SaleNumber: {SaleNumber}", _currentTenant.TenantId, sale.Id, sale.SaleNumber);

        return Result<SaleDto>.Success(dto);
    }
}
