using OticaSaas.Application.Common;
using OticaSaas.Application.DTOs;

namespace OticaSaas.Application.Commands.Conventions;

public record UpdateConventionCommand(Guid Id, UpdateConventionDto Dto) : ICommand;
