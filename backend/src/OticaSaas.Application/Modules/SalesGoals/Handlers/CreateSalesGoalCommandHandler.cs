using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.SalesGoals.Handlers;

public class CreateSalesGoalCommandHandler : IRequestHandler<Commands.CreateSalesGoalCommand, Guid>
{
    private readonly AppDbContext _context;

    public CreateSalesGoalCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Handle(Commands.CreateSalesGoalCommand request, CancellationToken cancellationToken)
    {
        // Simple Idempotency Check without IIdempotencyService (just preventing double-creation for the same period/target)
        var existing = await _context.SalesGoals.FirstOrDefaultAsync(g => 
            g.TenantId == request.TenantId &&
            g.BranchId == request.BranchId &&
            g.SellerId == request.SellerId &&
            g.CompetencyPeriod == request.CompetencyPeriod, cancellationToken);
            
        if (existing != null)
            throw new ValidationException("Já existe uma meta para esta mesma competência e escopo.");

        var goal = new SalesGoal
        {
            Id = Guid.NewGuid(),
            TenantId = request.TenantId,
            BranchId = request.BranchId,
            SellerId = request.SellerId,
            CompetencyPeriod = request.CompetencyPeriod,
            TargetAmount = request.TargetAmount,
            RealizedAmount = 0,
            ValidFrom = request.ValidFrom,
            ValidUntil = request.ValidUntil,
            Status = "ACTIVE"
        };
        
        var log = new SalesGoalEventLog
        {
            Id = Guid.NewGuid(),
            SalesGoalId = goal.Id,
            TenantId = goal.TenantId,
            EventType = "CREATED",
            PreviousRealized = 0,
            NewRealized = 0,
            Reason = "Meta criada"
        };

        _context.SalesGoals.Add(goal);
        _context.SalesGoalEventLogs.Add(log);

        await _context.SaveChangesAsync(cancellationToken);

        return goal.Id;
    }
}
