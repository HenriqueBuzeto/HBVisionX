using FluentValidation;
using OticaSaas.Application.Modules.Sales.Commands;

namespace OticaSaas.Application.Modules.Sales.Validators;

public class AddSaleItemValidator : AbstractValidator<AddSaleItemCommand>
{
    public AddSaleItemValidator()
    {
        RuleFor(x => x.SaleId)
            .NotEmpty().WithMessage("SaleId é obrigatório");

        RuleFor(x => x.Request.ProductId)
            .NotEmpty().WithMessage("ProductId é obrigatório");

        RuleFor(x => x.Request.Quantity)
            .GreaterThan(0).WithMessage("Quantity deve ser maior que zero");

        RuleFor(x => x.Request.UnitPrice)
            .GreaterThanOrEqualTo(0).WithMessage("UnitPrice deve ser maior ou igual a zero");

        RuleFor(x => x.Request.DiscountPercentage)
            .GreaterThanOrEqualTo(0).WithMessage("DiscountPercentage deve ser maior ou igual a zero");

        RuleFor(x => x.Request.DiscountPercentage)
            .LessThanOrEqualTo(100).WithMessage("DiscountPercentage não pode exceder 100%");
    }
}
