using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Sales.Commands;
using OticaSaas.Application.Modules.Sales.DTOs;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using MediatR;

namespace OticaSaas.Application.Modules.Sales.Handlers;

public class AddSalePaymentCommandHandler : ICommandHandler<AddSalePaymentCommand, Result<Guid>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly AppDbContext _context;
    private readonly ISender _mediator;
    private readonly ILogger<AddSalePaymentCommandHandler> _logger;

    public AddSalePaymentCommandHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        AppDbContext context,
        ISender mediator,
        ILogger<AddSalePaymentCommandHandler> logger)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _context = context;
        _mediator = mediator;
        _logger = logger;
    }

    public async Task<Result<Guid>> Handle(AddSalePaymentCommand command, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
            return Result<Guid>.Failure("Tenant não autenticado");

        if (!_currentUser.IsAuthenticated)
            return Result<Guid>.Failure("Usuário não autenticado");

        await using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var sale = await _context.Sales
                .FirstOrDefaultAsync(s => s.Id == command.SaleId && s.TenantId == _currentTenant.TenantId, cancellationToken);

        if (sale == null)
        {
            _logger.LogWarning("Venda não encontrada - TenantId: {TenantId} - SaleId: {SaleId}", _currentTenant.TenantId, command.SaleId);
            return Result<Guid>.Failure("Venda não encontrada.");
        }

        if (sale.Status != "draft" && sale.Status != "pending_payment")
        {
            _logger.LogWarning("Venda não está em draft ou pending_payment - TenantId: {TenantId} - SaleId: {SaleId} - Status: {Status}", _currentTenant.TenantId, sale.Id, sale.Status);
            return Result<Guid>.Failure("Apenas vendas em draft ou pending_payment podem ter pagamentos adicionados.");
        }

        var request = command.Request;

        // Validate cash session
        var cashSessionId = request.CashSessionId ?? sale.CashSessionId;
        if (!cashSessionId.HasValue)
        {
            _logger.LogWarning("Venda sem caixa vinculado - TenantId: {TenantId} - SaleId: {SaleId}", _currentTenant.TenantId, sale.Id);
            return Result<Guid>.Failure("Venda sem caixa vinculado.");
        }

        var cashSession = await _context.CashSessions
            .FirstOrDefaultAsync(cs => cs.Id == cashSessionId.Value && cs.TenantId == _currentTenant.TenantId.Value, cancellationToken);

        if (cashSession == null)
        {
            _logger.LogWarning("Caixa não encontrado - TenantId: {TenantId} - CashSessionId: {CashSessionId}", _currentTenant.TenantId, cashSessionId);
            return Result<Guid>.Failure("Caixa não encontrado.");
        }

        if (cashSession.Status != "open")
        {
            _logger.LogWarning("Caixa não está aberto - TenantId: {TenantId} - CashSessionId: {CashSessionId} - Status: {Status}", _currentTenant.TenantId, cashSessionId, cashSession.Status);
            return Result<Guid>.Failure("Caixa não está aberto.");
        }

        if (cashSession.BranchId != sale.BranchId)
        {
            _logger.LogWarning("Caixa pertence a outra filial - TenantId: {TenantId} - SaleId: {SaleId} - CashSessionId: {CashSessionId} - SaleBranchId: {SaleBranchId} - CashBranchId: {CashBranchId}", 
                _currentTenant.TenantId, sale.Id, cashSessionId, sale.BranchId, cashSession.BranchId);
            return Result<Guid>.Failure("Caixa pertence a outra filial.");
        }

        var payment = new SalePayment
        {
            Id = Guid.NewGuid(),
            TenantId = _currentTenant.TenantId.Value,
            SaleId = sale.Id,
            BranchId = sale.BranchId,
            CashSessionId = request.CashSessionId ?? sale.CashSessionId,
            Method = request.Method,
            Amount = request.Amount,
            PaidAt = DateTimeOffset.UtcNow,
            ProviderRef = request.ProviderRef,
            Notes = request.Notes,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = _currentUser.UserId!.Value
        };

        var isGiftCard = string.Equals(request.Method, "GiftCard", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(request.Method, "gift_card", StringComparison.OrdinalIgnoreCase);

        if (isGiftCard)
        {
            if (string.IsNullOrWhiteSpace(request.ProviderRef))
            {
                return Result<Guid>.Failure("Código do Vale-presente (ProviderRef) é obrigatório.");
            }
            
            var redeemCmd = new GiftCards.Commands.RedeemGiftCardCommand
            {
                TenantId = _currentTenant.TenantId.Value,
                RedeemingBranchId = sale.BranchId,
                SaleId = sale.Id,
                Code = request.ProviderRef.Trim(),
                Amount = request.Amount,
                IdempotencyKey = $"REDEEM_{sale.Id}_{payment.Id}"
            };
            
            try 
            {
                await _mediator.Send(redeemCmd, cancellationToken);
            }  
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro no resgate de vale-presente: {Code}", request.ProviderRef);
                return Result<Guid>.Failure("Falha ao resgatar o Vale-presente (Saldo insuficiente ou código inválido).");
            }
        }

        _context.SalePayments.Add(payment);
        await _context.SaveChangesAsync(cancellationToken);
        
        await tx.CommitAsync(cancellationToken);

        _logger.LogInformation("Pagamento adicionado à venda - TenantId: {TenantId} - SaleId: {SaleId} - PaymentId: {PaymentId} - Amount: {Amount}",
            _currentTenant.TenantId, sale.Id, payment.Id, payment.Amount);

        return Result<Guid>.Success(payment.Id);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Erro transacional ao adicionar pagamento para a venda {SaleId}", command.SaleId);
            return Result<Guid>.Failure("Ocorreu um erro interno ao processar o pagamento.");
        }
    }
}
