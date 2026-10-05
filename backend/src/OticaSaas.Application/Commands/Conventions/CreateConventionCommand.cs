using OticaSaas.Application.Common;
using OticaSaas.Application.DTOs;

namespace OticaSaas.Application.Commands.Conventions;

public record CreateConventionCommand(string Name, string? Code, string? Description, decimal DefaultDiscountPercentage, bool IsActive) : ICommand<Result<Guid>>;
