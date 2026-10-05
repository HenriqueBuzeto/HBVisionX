using FluentValidation;
using OticaSaas.Application.Modules.Professions.Commands;

namespace OticaSaas.Application.Modules.Professions.Validators;

public class UpdateProfessionValidator : AbstractValidator<UpdateProfessionCommand>
{
    public UpdateProfessionValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Id é obrigatório");

        RuleFor(x => x.Profession.Name)
            .NotEmpty().WithMessage("Nome é obrigatório")
            .MaximumLength(100).WithMessage("Nome deve ter no máximo 100 caracteres");

        RuleFor(x => x.Profession.Description)
            .MaximumLength(500).WithMessage("Descrição deve ter no máximo 500 caracteres");
    }
}
