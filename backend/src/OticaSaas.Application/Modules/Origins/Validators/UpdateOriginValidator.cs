using FluentValidation;
using OticaSaas.Application.Modules.Origins.Commands;

namespace OticaSaas.Application.Modules.Origins.Validators;

public class UpdateOriginValidator : AbstractValidator<UpdateOriginCommand>
{
    public UpdateOriginValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Id é obrigatório");

        RuleFor(x => x.Origin.Name)
            .NotEmpty().WithMessage("Nome é obrigatório")
            .MaximumLength(100).WithMessage("Nome deve ter no máximo 100 caracteres");

        RuleFor(x => x.Origin.Description)
            .MaximumLength(500).WithMessage("Descrição deve ter no máximo 500 caracteres");
    }
}
