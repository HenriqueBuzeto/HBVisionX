using FluentValidation;
using OticaSaas.Application.Modules.Settings.DTOs;

namespace OticaSaas.Application.Modules.Settings.Validators;

public class UpdateFiscalSettingsRequestValidator : AbstractValidator<UpdateFiscalSettingsRequest>
{
    public UpdateFiscalSettingsRequestValidator()
    {
        RuleFor(x => x.Cnpj)
            .NotEmpty().WithMessage("CNPJ é obrigatório")
            .MaximumLength(20).WithMessage("CNPJ deve ter no máximo 20 caracteres");

        RuleFor(x => x.RazaoSocial)
            .NotEmpty().WithMessage("Razão Social é obrigatória")
            .MaximumLength(200).WithMessage("Razão Social deve ter no máximo 200 caracteres");

        RuleFor(x => x.NomeFantasia)
            .MaximumLength(200).WithMessage("Nome Fantasia deve ter no máximo 200 caracteres")
            .When(x => x.NomeFantasia != null);

        RuleFor(x => x.Ie)
            .MaximumLength(20).WithMessage("IE deve ter no máximo 20 caracteres")
            .When(x => x.Ie != null);

        RuleFor(x => x.Im)
            .MaximumLength(20).WithMessage("IM deve ter no máximo 20 caracteres")
            .When(x => x.Im != null);

        RuleFor(x => x.Crt)
            .MaximumLength(20).WithMessage("CRT deve ter no máximo 20 caracteres")
            .When(x => x.Crt != null);

        RuleFor(x => x.RegimeTributario)
            .MaximumLength(100).WithMessage("Regime Tributário deve ter no máximo 100 caracteres")
            .When(x => x.RegimeTributario != null);

        RuleFor(x => x.Uf)
            .NotEmpty().WithMessage("UF é obrigatória")
            .MaximumLength(2).WithMessage("UF deve ter no máximo 2 caracteres");

        RuleFor(x => x.CidadeCodigoIbge)
            .NotEmpty().WithMessage("Código IBGE da cidade é obrigatório")
            .MaximumLength(10).WithMessage("Código IBGE deve ter no máximo 10 caracteres");

        RuleFor(x => x.CscToken)
            .MaximumLength(100).WithMessage("CSC Token deve ter no máximo 100 caracteres")
            .When(x => x.CscToken != null);

        RuleFor(x => x.CscId)
            .MaximumLength(10).WithMessage("CSC ID deve ter no máximo 10 caracteres")
            .When(x => x.CscId != null);

        RuleFor(x => x.AmbienteSefaz)
            .NotEmpty().WithMessage("Ambiente SEFAZ é obrigatório")
            .Must(x => x == "homologation" || x == "production")
            .WithMessage("Ambiente deve ser 'homologation' ou 'production'");
    }
}
