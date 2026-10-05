using System;

namespace OticaSaas.Domain.Entities.Enums;

public enum FinancialPeriodStatus
{
    OPEN = 1,
    READY_TO_CLOSE = 2,
    CLOSING = 3,
    CLOSED = 4,
    REOPENED = 5
}

public enum FinancialValidationCategory
{
    BLOCKING = 1,
    WARNING = 2
}

public enum FinancialValidationState
{
    PENDING = 1,
    PASSED = 2,
    ACKNOWLEDGED_WARNING = 3,
    FAILED = 4
}
