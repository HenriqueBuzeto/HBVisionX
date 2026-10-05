using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Professions.DTOs;

namespace OticaSaas.Application.Modules.Professions.Commands;

public record CreateProfessionCommand(CreateProfessionDto Profession) : ICommand<Result<Guid>>;
