using System;
using System.Collections.Generic;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Application.Services.Forecast;

public class InvalidDriverCombinationException : Exception
{
    public ForecastDriverType DriverType { get; }
    public DriverValueMode ValueMode { get; }

    public InvalidDriverCombinationException(ForecastDriverType driverType, DriverValueMode valueMode)
        : base($"Combinação inválida de Driver '{driverType}' com ValueMode '{valueMode}'.")
    {
        DriverType = driverType;
        ValueMode = valueMode;
    }
}

public static class ForecastDriverValidator
{
    private static readonly Dictionary<ForecastDriverType, HashSet<DriverValueMode>> AllowedCombinations = new()
    {
        { ForecastDriverType.TICKET_SIZE, new HashSet<DriverValueMode> { DriverValueMode.DELTA_PERCENT, DriverValueMode.TARGET_PERCENT, DriverValueMode.ABSOLUTE } },
        { ForecastDriverType.SALES_VOLUME, new HashSet<DriverValueMode> { DriverValueMode.DELTA_PERCENT, DriverValueMode.TARGET_PERCENT } },
        { ForecastDriverType.GROSS_MARGIN, new HashSet<DriverValueMode> { DriverValueMode.DELTA_PERCENT, DriverValueMode.TARGET_PERCENT } },
        { ForecastDriverType.DELINQUENCY_RATE, new HashSet<DriverValueMode> { DriverValueMode.DELTA_PERCENT, DriverValueMode.TARGET_PERCENT } },
        { ForecastDriverType.PMR_DAYS, new HashSet<DriverValueMode> { DriverValueMode.DELTA_DAYS, DriverValueMode.TARGET_DAYS } },
        { ForecastDriverType.MDR_RATE, new HashSet<DriverValueMode> { DriverValueMode.DELTA_PERCENT, DriverValueMode.TARGET_PERCENT } },
        { ForecastDriverType.EXPENSE_GROWTH, new HashSet<DriverValueMode> { DriverValueMode.DELTA_PERCENT, DriverValueMode.TARGET_PERCENT } }
    };

    public static void Validate(ForecastDriverType driverType, DriverValueMode valueMode)
    {
        if (!AllowedCombinations.TryGetValue(driverType, out var allowedModes) || !allowedModes.Contains(valueMode))
        {
            throw new InvalidDriverCombinationException(driverType, valueMode);
        }
    }
}
