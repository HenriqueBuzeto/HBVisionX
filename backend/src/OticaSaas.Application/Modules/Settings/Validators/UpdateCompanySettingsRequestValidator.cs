using FluentValidation;
using OticaSaas.Application.Modules.Settings.DTOs;

namespace OticaSaas.Application.Modules.Settings.Validators;

public class UpdateCompanySettingsRequestValidator : AbstractValidator<UpdateCompanySettingsRequest>
{
    public UpdateCompanySettingsRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Nome da empresa é obrigatório")
            .When(x => x.Name != null)
            .MaximumLength(200).WithMessage("Nome da empresa deve ter no máximo 200 caracteres")
            .When(x => x.Name != null);

        RuleFor(x => x.CnpjRoot)
            .MaximumLength(20).WithMessage("CNPJ raiz deve ter no máximo 20 caracteres")
            .When(x => x.CnpjRoot != null);

        RuleFor(x => x.BillingEmail)
            .EmailAddress().WithMessage("Email de cobrança inválido")
            .When(x => x.BillingEmail != null)
            .MaximumLength(255).WithMessage("Email de cobrança deve ter no máximo 255 caracteres")
            .When(x => x.BillingEmail != null);

        RuleFor(x => x.DomainSlug)
            .MaximumLength(100).WithMessage("Domain slug deve ter no máximo 100 caracteres")
            .Matches("^[a-z0-9-]+$").WithMessage("Domain slug deve conter apenas letras minúsculas, números e hífens")
            .When(x => x.DomainSlug != null);
    }
}
