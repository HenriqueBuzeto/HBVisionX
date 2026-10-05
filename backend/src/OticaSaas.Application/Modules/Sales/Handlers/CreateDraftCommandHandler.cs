using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Sales.Commands;
using OticaSaas.Application.Modules.Sales.DTOs;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Sales.Handlers;

public class CreateDraftCommandHandler : ICommandHandler<CreateDraftCommand, Result<Guid>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly SalesRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CreateDraftCommandHandler> _logger;

    public CreateDraftCommandHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        SalesRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<CreateDraftCommandHandler> logger)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<Guid>> Handle(CreateDraftCommand command, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
            return Result<Guid>.Failure("Tenant não autenticado");

        if (!_currentUser.IsAuthenticated)
            return Result<Guid>.Failure("Usuário não autenticado");

        var request = command.Request;

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _currentTenant.TenantId!.Value,
            BranchId = request.BranchId,
            CustomerId = request.CustomerId,
            DoctorId = request.DoctorId,
            SellerUserId = _currentUser.UserId!.Value,
            SellerProfileId = request.SellerProfileId,
            CashSessionId = request.CashSessionId,
            SaleNumber = null,
            Type = "sale",
            Status = "draft",
            SubtotalAmount = 0,
            DiscountAmount = 0,
            TotalAmount = 0,
            Notes = request.Notes,
            SoldAt = null,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _repository.Add(sale);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Draft de venda criado - TenantId: {TenantId} - SaleId: {SaleId} - BranchId: {BranchId}",
            _currentTenant.TenantId, sale.Id, sale.BranchId);

        return Result<Guid>.Success(sale.Id);
    }
}
