using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Professions.DTOs;

namespace OticaSaas.Application.Modules.Professions.Commands;

public record UpdateProfessionCommand(Guid Id, UpdateProfessionDto Profession) : ICommand<Result>;
