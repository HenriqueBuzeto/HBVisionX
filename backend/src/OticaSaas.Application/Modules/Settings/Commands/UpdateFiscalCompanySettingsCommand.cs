using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Settings.DTOs;

namespace OticaSaas.Application.Modules.Settings.Commands;

public record UpdateFiscalCompanySettingsCommand(UpdateFiscalSettingsRequest Request) : ICommand<Result<FiscalCompanySettingsDto>>;
