using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.Returns.Handlers;

public class CancelReturnCommandHandler : IRequestHandler<Commands.CancelReturnCommand, Unit>
{
    private readonly AppDbContext _context;

    public CancelReturnCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(Commands.CancelReturnCommand request, CancellationToken cancellationToken)
    {
        var ret = await _context.Returns
            .FirstOrDefaultAsync(r => r.Id == request.ReturnId && r.TenantId == request.TenantId, cancellationToken);

        if (ret == null)
            throw new NotFoundException(nameof(Return), request.ReturnId);

        if (ret.Version != request.Version)
            throw new ConcurrencyException("A devolução foi alterada por outro usuário.");

        if (ret.Status != ReturnStatus.Draft && ret.Status != ReturnStatus.PendingApproval)
            throw new ValidationException($"Não é possível cancelar uma devolução com status {ret.Status}.");

        ret.Status = ReturnStatus.Canceled;
        ret.Version++;

        ret.AddEvent(new ReturnEventLog
        {
            ReturnId = ret.Id,
            BranchId = request.BranchId,
            TenantId = request.TenantId,
            UserId = request.UserId,
            EventType = "CANCELED",
            ToStatus = ReturnStatus.Canceled,
            Reason = request.Reason
        });

        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
