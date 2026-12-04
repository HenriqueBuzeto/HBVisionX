using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Commands.Replenishment;

public class IgnoreReplenishmentSuggestionCommand : IRequest<ReplenishmentDecision>
{
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public IgnoreReplenishmentSuggestionDto Dto { get; set; } = null!;
}

public class IgnoreReplenishmentSuggestionCommandHandler : IRequestHandler<IgnoreReplenishmentSuggestionCommand, ReplenishmentDecision>
{
    private readonly AppDbContext _dbContext;

    public IgnoreReplenishmentSuggestionCommandHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ReplenishmentDecision> Handle(IgnoreReplenishmentSuggestionCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Dto;

        if (string.IsNullOrWhiteSpace(dto.Reason))
            throw new ValidationException("O motivo para ignorar a sugestão é obrigatório.");

        var policy = await _dbContext.ReplenishmentPolicies
            .FirstOrDefaultAsync(p => p.TenantId == request.TenantId && p.BranchId == dto.BranchId && p.ProductId == dto.ProductId, cancellationToken);

        var decision = new ReplenishmentDecision
        {
            TenantId = request.TenantId,
            BranchId = dto.BranchId,
            ProductId = dto.ProductId,
            PolicyId = policy?.Id,
            SuggestionType = ReplenishmentConstants.SuggestionTypeNone,
            SuggestedQuantity = 0m,
            ApprovedQuantity = 0m,
            Status = ReplenishmentConstants.DecisionStatusIgnored,
            RejectionReason = dto.Reason,
            DecidedByUserId = request.UserId,
            DecidedAt = DateTimeOffset.UtcNow,
            CreatedBy = request.UserId,
            UpdatedBy = request.UserId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.ReplenishmentDecisions.Add(decision);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return decision;
    }
}
