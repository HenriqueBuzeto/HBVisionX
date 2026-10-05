using FluentValidation;
using OticaSaas.Application.Commands.Conventions;

namespace OticaSaas.Application.Validators.Conventions;

public class CreateConventionValidator : AbstractValidator<CreateConventionCommand>
{
    public CreateConventionValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .WithMessage("Nome é obrigatório")
            .MaximumLength(100)
            .WithMessage("Nome deve ter no máximo 100 caracteres");

        RuleFor(x => x.Code)
            .MaximumLength(50)
            .WithMessage("Código deve ter no máximo 50 caracteres");

        RuleFor(x => x.Description)
            .MaximumLength(500)
            .WithMessage("Descrição deve ter no máximo 500 caracteres");

        RuleFor(x => x.DefaultDiscountPercentage)
            .InclusiveBetween(0, 100)
            .WithMessage("Desconto padrão deve estar entre 0 e 100");
    }
}
