using MediatR;
using System;

namespace OticaSaas.Application.Modules.Returns.Commands;

public class CancelReturnCommand : IRequest<Unit>
{
    public Guid ReturnId { get; set; }
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public Guid UserId { get; set; }
    public long Version { get; set; }
    public string Reason { get; set; } = string.Empty;
}
