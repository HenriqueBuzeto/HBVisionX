using FluentValidation;
using OticaSaas.Application.Commands.Conventions;
using OticaSaas.Application.DTOs;

namespace OticaSaas.Application.Validators.Conventions;

public class UpdateConventionValidator : AbstractValidator<UpdateConventionCommand>
{
    public UpdateConventionValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("ID é obrigatório");

        RuleFor(x => x.Dto)
            .NotNull()
            .WithMessage("DTO é obrigatório");

        RuleFor(x => x.Dto.Name)
            .NotEmpty()
            .WithMessage("Nome é obrigatório")
            .MaximumLength(100)
            .WithMessage("Nome deve ter no máximo 100 caracteres");

        RuleFor(x => x.Dto.Code)
            .MaximumLength(50)
            .WithMessage("Código deve ter no máximo 50 caracteres");

        RuleFor(x => x.Dto.Description)
            .MaximumLength(500)
            .WithMessage("Descrição deve ter no máximo 500 caracteres");

        RuleFor(x => x.Dto.DefaultDiscountPercentage)
            .InclusiveBetween(0, 100)
            .WithMessage("Desconto padrão deve estar entre 0 e 100");
    }
}
