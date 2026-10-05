using FluentValidation;
using OticaSaas.Application.Modules.Sales.Commands;

namespace OticaSaas.Application.Modules.Sales.Validators;

public class CompleteSaleValidator : AbstractValidator<CompleteSaleCommand>
{
    public CompleteSaleValidator()
    {
        RuleFor(x => x.SaleId)
            .NotEmpty().WithMessage("SaleId é obrigatório");

        RuleFor(x => x.Request.IdempotencyKey)
            .NotEmpty().WithMessage("IdempotencyKey é obrigatório");

        RuleFor(x => x.Request.SaleNumber)
            .MaximumLength(50).WithMessage("SaleNumber não pode ter mais de 50 caracteres");
    }
}
