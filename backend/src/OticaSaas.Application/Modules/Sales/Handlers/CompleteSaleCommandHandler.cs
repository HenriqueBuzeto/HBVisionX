using MediatR;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Sales.Commands;
using OticaSaas.Application.Modules.Sales.Services;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.Sales.Handlers;

public class CompleteSaleCommandHandler : IRequestHandler<CompleteSaleCommand, Result<Guid>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ISaleCompletionService _saleCompletionService;
    private readonly ILogger<CompleteSaleCommandHandler> _logger;

    public CompleteSaleCommandHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ISaleCompletionService saleCompletionService,
        ILogger<CompleteSaleCommandHandler> logger)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _saleCompletionService = saleCompletionService;
        _logger = logger;
    }

    public async Task<Result<Guid>> Handle(CompleteSaleCommand command, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated) return Result<Guid>.Failure("Tenant não autenticado");
        if (!_currentUser.IsAuthenticated) return Result<Guid>.Failure("Usuário não autenticado");
        if (!_currentTenant.TenantId.HasValue) return Result<Guid>.Failure("Tenant ID não encontrado");
        if (!_currentUser.UserId.HasValue) return Result<Guid>.Failure("User ID não encontrado");

        try
        {
            var sale = await _saleCompletionService.CompleteAsync(
                _currentTenant.TenantId.Value,
                _currentUser.UserId.Value,
                command.SaleId,
                command.Request,
                cancellationToken);

            _logger.LogInformation("Venda concluída com sucesso via pipeline canônico - SaleId: {SaleId}", sale.Id);
            return Result<Guid>.Success(sale.Id);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Erro de validação ao concluir venda {SaleId}: {Message}", command.SaleId, ex.Message);
            return Result<Guid>.Failure(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro interno ao concluir venda {SaleId}", command.SaleId);
            return Result<Guid>.Failure("Ocorreu um erro ao concluir a venda.");
        }
    }
}
