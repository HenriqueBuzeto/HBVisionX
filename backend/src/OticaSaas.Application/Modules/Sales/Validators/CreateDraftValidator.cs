using FluentValidation;
using OticaSaas.Application.Modules.Sales.Commands;

namespace OticaSaas.Application.Modules.Sales.Validators;

public class CreateDraftValidator : AbstractValidator<CreateDraftCommand>
{
    public CreateDraftValidator()
    {
        RuleFor(x => x.Request.BranchId)
            .NotEmpty().WithMessage("BranchId é obrigatório");

        RuleFor(x => x.Request.Notes)
            .MaximumLength(1000).WithMessage("Notes não pode ter mais de 1000 caracteres");
    }
}
