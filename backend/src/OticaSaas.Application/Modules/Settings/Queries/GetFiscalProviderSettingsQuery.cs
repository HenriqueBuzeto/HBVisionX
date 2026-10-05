using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Settings.DTOs;

namespace OticaSaas.Application.Modules.Settings.Queries;

public record GetFiscalProviderSettingsQuery : IQuery<Result<FiscalProviderSettingsDto>>;
