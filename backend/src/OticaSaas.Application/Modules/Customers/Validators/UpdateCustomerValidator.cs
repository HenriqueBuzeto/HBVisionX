using FluentValidation;
using OticaSaas.Application.Modules.Customers.Commands;

namespace OticaSaas.Application.Modules.Customers.Validators;

public class UpdateCustomerValidator : AbstractValidator<UpdateCustomerCommand>
{
    public UpdateCustomerValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Id é obrigatório");

        RuleFor(x => x.Customer.Name)
            .NotEmpty().WithMessage("Nome é obrigatório")
            .MaximumLength(200).WithMessage("Nome deve ter no máximo 200 caracteres");

        RuleFor(x => x.Customer.Rg)
            .MaximumLength(20).WithMessage("RG deve ter no máximo 20 caracteres");

        RuleFor(x => x.Customer.Email)
            .EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Customer.Email))
            .WithMessage("Email inválido")
            .MaximumLength(200).WithMessage("Email deve ter no máximo 200 caracteres");

        RuleFor(x => x.Customer.Phone)
            .MaximumLength(20).WithMessage("Telefone deve ter no máximo 20 caracteres");

        RuleFor(x => x.Customer.Whatsapp)
            .MaximumLength(20).WithMessage("Whatsapp deve ter no máximo 20 caracteres");

        RuleFor(x => x.Customer.Address)
            .MaximumLength(500).WithMessage("Endereço deve ter no máximo 500 caracteres");

        RuleFor(x => x.Customer.Notes)
            .MaximumLength(2000).WithMessage("Observações devem ter no máximo 2000 caracteres");

        RuleFor(x => x.Customer.CustomerType)
            .MaximumLength(50).WithMessage("Tipo de cliente deve ter no máximo 50 caracteres");
    }
}
