using FluentValidation;
using OticaSaas.Application.Modules.Settings.DTOs;

namespace OticaSaas.Application.Modules.Settings.Validators;

public class UpdateFiscalProviderSettingsRequestValidator : AbstractValidator<UpdateFiscalProviderSettingsRequest>
{
    public UpdateFiscalProviderSettingsRequestValidator()
    {
        RuleFor(x => x.ProviderType)
            .NotEmpty().WithMessage("Tipo de provedor é obrigatório")
            .MaximumLength(100).WithMessage("Tipo de provedor deve ter no máximo 100 caracteres");

        RuleFor(x => x.ApiKey)
            .MaximumLength(500).WithMessage("API key deve ter no máximo 500 caracteres")
            .When(x => x.ApiKey != null);

        RuleFor(x => x.BaseUrl)
            .NotEmpty().WithMessage("Base URL é obrigatório")
            .MaximumLength(500).WithMessage("Base URL deve ter no máximo 500 caracteres")
            .When(x => x.BaseUrl != null);

        RuleFor(x => x.Environment)
            .NotEmpty().WithMessage("Ambiente é obrigatório")
            .Must(x => x == "homologation" || x == "production")
            .WithMessage("Ambiente deve ser 'homologation' ou 'production'");
    }
}
