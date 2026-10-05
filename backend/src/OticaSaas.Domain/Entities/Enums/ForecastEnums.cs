using System;

namespace OticaSaas.Domain.Entities.Enums;

public enum ScenarioType
{
    BASE = 1,
    OPTIMISTIC = 2,
    CONSERVATIVE = 3,
    CUSTOM = 4
}

public enum ForecastStatus
{
    DRAFT = 1,
    SUBMITTED = 2,
    APPROVED = 3,
    PUBLISHED = 4,
    SUPERSEDED = 5,
    ARCHIVED = 6
}

public enum ForecastHorizonMode
{
    FISCAL_YEAR = 1,
    ROLLING_12_MONTHS = 2,
    CUSTOM_RANGE = 3
}

public enum ForecastDriverType
{
    TICKET_SIZE = 1,
    SALES_VOLUME = 2,
    GROSS_MARGIN = 3,
    DELINQUENCY_RATE = 4,
    PMR_DAYS = 5,
    MDR_RATE = 6,
    EXPENSE_GROWTH = 7
}

public enum DriverValueMode
{
    ABSOLUTE = 1,
    DELTA_PERCENT = 2,
    TARGET_PERCENT = 3,
    DELTA_DAYS = 4,
    TARGET_DAYS = 5
}
