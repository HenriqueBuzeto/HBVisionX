using FluentValidation;
using OticaSaas.Application.Modules.CustomerGroups.Commands;

namespace OticaSaas.Application.Modules.CustomerGroups.Validators;

public class UpdateCustomerGroupValidator : AbstractValidator<UpdateCustomerGroupCommand>
{
    public UpdateCustomerGroupValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Id é obrigatório");

        RuleFor(x => x.CustomerGroup.Name)
            .NotEmpty().WithMessage("Nome é obrigatório")
            .MaximumLength(100).WithMessage("Nome deve ter no máximo 100 caracteres");

        RuleFor(x => x.CustomerGroup.Description)
            .MaximumLength(500).WithMessage("Descrição deve ter no máximo 500 caracteres");

        RuleFor(x => x.CustomerGroup.DefaultDiscountPercentage)
            .InclusiveBetween(0, 100).When(x => x.CustomerGroup.DefaultDiscountPercentage.HasValue)
            .WithMessage("Desconto deve estar entre 0 e 100");
    }
}
