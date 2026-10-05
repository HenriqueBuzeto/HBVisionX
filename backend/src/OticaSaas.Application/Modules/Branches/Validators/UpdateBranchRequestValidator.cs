using FluentValidation;
using OticaSaas.Application.Modules.Branches.DTOs;

namespace OticaSaas.Application.Modules.Branches.Validators;

public class UpdateBranchRequestValidator : AbstractValidator<UpdateBranchRequest>
{
    public UpdateBranchRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Nome da filial é obrigatório")
            .MaximumLength(200).WithMessage("Nome da filial deve ter no máximo 200 caracteres");

        RuleFor(x => x.Code)
            .MaximumLength(50).WithMessage("Código deve ter no máximo 50 caracteres")
            .When(x => x.Code != null);

        RuleFor(x => x.Cnpj)
            .MaximumLength(20).WithMessage("CNPJ deve ter no máximo 20 caracteres")
            .When(x => x.Cnpj != null);

        RuleFor(x => x.Address)
            .MaximumLength(500).WithMessage("Endereço deve ter no máximo 500 caracteres")
            .When(x => x.Address != null);
    }
}
