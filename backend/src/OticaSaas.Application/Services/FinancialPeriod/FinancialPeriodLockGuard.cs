using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.FinancialPeriod;

public sealed class FinancialPeriodLockGuard : IFinancialPeriodLockGuard
{
    private readonly AppDbContext _context;
    private readonly ILogger<FinancialPeriodLockGuard> _logger;

    public FinancialPeriodLockGuard(AppDbContext context, ILogger<FinancialPeriodLockGuard> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task ValidateCanMutateAsync(
        Guid tenantId,
        Guid branchId,
        DateOnly competencyDate,
        string operationName,
        string? sourceEntityId = null,
        CancellationToken cancellationToken = default)
    {
        int year = competencyDate.Year;
        int month = competencyDate.Month;

        var periodClose = await _context.FinancialPeriodCloses
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.TenantId == tenantId 
                                   && p.BranchId == branchId 
                                   && p.Year == year 
                                   && p.Month == month, cancellationToken);

        if (periodClose != null && periodClose.Status == FinancialPeriodStatus.CLOSED)
        {
            _logger.LogWarning("Tentativa de mutação financeira bloqueada em período encerrado. Tenant: {TenantId}, Branch: {BranchId}, Competência: {Month}/{Year}, Operação: {Operation}, Entidade: {EntityId}",
                tenantId, branchId, month, year, operationName, sourceEntityId ?? "N/A");

            // Persist blocked mutation audit log asynchronously
            try
            {
                var auditLog = new FinancialPeriodLog
                {
                    PeriodCloseId = periodClose.Id,
                    Action = "MUTATION_BLOCKED",
                    PerformedByUserId = "SYSTEM_GUARD",
                    Timestamp = DateTimeOffset.UtcNow,
                    PreviousStatus = FinancialPeriodStatus.CLOSED,
                    NewStatus = FinancialPeriodStatus.CLOSED,
                    DetailsJson = JsonSerializer.Serialize(new
                    {
                        CompetencyDate = competencyDate.ToString("yyyy-MM-dd"),
                        OperationName = operationName,
                        SourceEntityId = sourceEntityId ?? "N/A"
                    })
                };

                _context.FinancialPeriodLogs.Add(auditLog);
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falha ao registrar auditoria de mutação bloqueada para o período {PeriodCloseId}", periodClose.Id);
            }

            throw new FinancialPeriodLockedException(
                tenantId, branchId, year, month, operationName,
                $"Competência {month:D2}/{year} encerrada na filial. Não são permitidos lançamentos retroativos.");
        }
    }
}
