using FluentValidation;
using OticaSaas.Application.Modules.Sales.Commands;

namespace OticaSaas.Application.Modules.Sales.Validators;

public class AddSalePaymentValidator : AbstractValidator<AddSalePaymentCommand>
{
    public AddSalePaymentValidator()
    {
        RuleFor(x => x.SaleId)
            .NotEmpty().WithMessage("SaleId é obrigatório");

        RuleFor(x => x.Request.Method)
            .NotEmpty().WithMessage("Method é obrigatório");

        RuleFor(x => x.Request.Amount)
            .GreaterThan(0).WithMessage("Amount deve ser maior que zero");

        RuleFor(x => x.Request.Notes)
            .MaximumLength(500).WithMessage("Notes não pode ter mais de 500 caracteres");
    }
}
