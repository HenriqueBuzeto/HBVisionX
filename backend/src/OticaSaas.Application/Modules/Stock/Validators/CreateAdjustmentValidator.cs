using FluentValidation;
using OticaSaas.Application.Modules.Stock.Commands;

namespace OticaSaas.Application.Modules.Stock.Validators;

public class CreateAdjustmentValidator : AbstractValidator<CreateAdjustmentCommand>
{
    public CreateAdjustmentValidator()
    {
        RuleFor(x => x.Adjustment.BranchId)
            .NotEmpty().WithMessage("BranchId é obrigatório");

        RuleFor(x => x.Adjustment.ProductId)
            .NotEmpty().WithMessage("ProductId é obrigatório");

        RuleFor(x => x.Adjustment.NewQuantity)
            .GreaterThanOrEqualTo(0).WithMessage("Nova quantidade deve ser maior ou igual a zero");

        RuleFor(x => x.Adjustment.Reason)
            .NotEmpty().WithMessage("Motivo é obrigatório")
            .MaximumLength(500).WithMessage("Motivo deve ter no máximo 500 caracteres");

        RuleFor(x => x.Adjustment.Notes)
            .MaximumLength(2000).WithMessage("Observações devem ter no máximo 2000 caracteres");
    }
}
