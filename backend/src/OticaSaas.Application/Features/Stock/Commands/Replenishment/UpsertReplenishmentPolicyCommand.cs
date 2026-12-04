using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Commands.Replenishment;

public class UpsertReplenishmentPolicyCommand : IRequest<ReplenishmentPolicy>
{
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public UpsertReplenishmentPolicyDto Dto { get; set; } = null!;
}

public class UpsertReplenishmentPolicyCommandHandler : IRequestHandler<UpsertReplenishmentPolicyCommand, ReplenishmentPolicy>
{
    private readonly AppDbContext _dbContext;

    public UpsertReplenishmentPolicyCommandHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ReplenishmentPolicy> Handle(UpsertReplenishmentPolicyCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Dto;

        // Valida limites lógicos
        if (dto.MinimumStock < 0 || dto.MaximumStock < 0 || dto.SafetyStock < 0)
            throw new ValidationException("Os valores de estoque mínimo, máximo e segurança não podem ser negativos.");

        if (dto.MaximumStock > 0 && dto.MinimumStock > dto.MaximumStock)
            throw new ValidationException("O estoque mínimo não pode ser superior ao estoque máximo.");

        if (dto.MinLotSize <= 0 || dto.MultipleLotSize <= 0)
            throw new ValidationException("O lote mínimo e o múltiplo de reposição devem ser maiores que zero.");

        var existing = await _dbContext.ReplenishmentPolicies
            .FirstOrDefaultAsync(p => p.TenantId == request.TenantId &&
                                      p.BranchId == dto.BranchId &&
                                      p.ProductId == dto.ProductId &&
                                      p.ProductVariantId == dto.ProductVariantId,
                                 cancellationToken);

        if (existing == null)
        {
            var policy = new ReplenishmentPolicy
            {
                TenantId = request.TenantId,
                BranchId = dto.BranchId,
                WarehouseId = dto.WarehouseId,
                ProductId = dto.ProductId,
                ProductVariantId = dto.ProductVariantId,
                PreferredSupplierId = dto.PreferredSupplierId,
                Method = dto.Method,
                MinimumStock = dto.MinimumStock,
                MaximumStock = dto.MaximumStock,
                SafetyStock = dto.SafetyStock,
                ReorderPoint = dto.ReorderPoint ?? 0m,
                LeadTimeDays = dto.LeadTimeDays > 0 ? dto.LeadTimeDays : 7,
                ReviewPeriodDays = dto.ReviewPeriodDays > 0 ? dto.ReviewPeriodDays : 30,
                MinLotSize = dto.MinLotSize,
                MultipleLotSize = dto.MultipleLotSize,
                Notes = dto.Notes,
                Version = 1,
                CreatedBy = request.UserId,
                UpdatedBy = request.UserId,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };

            _dbContext.ReplenishmentPolicies.Add(policy);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return policy;
        }
        else
        {
            // Optimistic Concurrency Control (OCC) Check
            if (dto.ExpectedVersion.HasValue && existing.Version != dto.ExpectedVersion.Value)
            {
                throw new ConcurrencyException("A política de reposição foi modificada concorrentemente por outro usuário.");
            }

            existing.WarehouseId = dto.WarehouseId;
            existing.PreferredSupplierId = dto.PreferredSupplierId;
            existing.Method = dto.Method;
            existing.MinimumStock = dto.MinimumStock;
            existing.MaximumStock = dto.MaximumStock;
            existing.SafetyStock = dto.SafetyStock;
            existing.ReorderPoint = dto.ReorderPoint ?? existing.ReorderPoint;
            existing.LeadTimeDays = dto.LeadTimeDays > 0 ? dto.LeadTimeDays : existing.LeadTimeDays;
            existing.ReviewPeriodDays = dto.ReviewPeriodDays > 0 ? dto.ReviewPeriodDays : existing.ReviewPeriodDays;
            existing.MinLotSize = dto.MinLotSize;
            existing.MultipleLotSize = dto.MultipleLotSize;
            existing.Notes = dto.Notes;
            existing.Version += 1;
            existing.UpdatedBy = request.UserId;
            existing.UpdatedAt = DateTimeOffset.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);
            return existing;
        }
    }
}
