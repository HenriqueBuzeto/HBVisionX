using FluentValidation;
using OticaSaas.Application.Modules.CustomerTags.Commands;

namespace OticaSaas.Application.Modules.CustomerTags.Validators;

public class UpdateCustomerTagValidator : AbstractValidator<UpdateCustomerTagCommand>
{
    public UpdateCustomerTagValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Id é obrigatório");

        RuleFor(x => x.Tag.Name)
            .NotEmpty().WithMessage("Nome é obrigatório")
            .MaximumLength(100).WithMessage("Nome deve ter no máximo 100 caracteres");

        RuleFor(x => x.Tag.Color)
            .NotEmpty().WithMessage("Cor é obrigatória")
            .Matches(@"^#[0-9A-Fa-f]{6}$").WithMessage("Cor deve estar em formato hex (ex: #FF0000)");

        RuleFor(x => x.Tag.Description)
            .MaximumLength(500).WithMessage("Descrição deve ter no máximo 500 caracteres");
    }
}
