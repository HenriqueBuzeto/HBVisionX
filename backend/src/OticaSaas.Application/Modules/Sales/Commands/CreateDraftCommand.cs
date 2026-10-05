using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Sales.DTOs;

namespace OticaSaas.Application.Modules.Sales.Commands;

public record CreateDraftCommand(CreateDraftDto Request) : ICommand<Result<Guid>>;
