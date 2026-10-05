namespace OticaSaas.Domain.Entities.Enums;

public enum BankStatementItemStatus
{
    PENDING = 1,
    AUTO_MATCHED = 2,
    SUGGESTED = 3,
    MATCHED = 4,
    PARTIALLY_MATCHED = 5,
    DIVERGENT = 6,
    IGNORED = 7,
    REVERSED = 8
}

public enum AcquirerStatementItemStatus
{
    PENDING = 1,
    AUTO_MATCHED = 2,
    SUGGESTED = 3,
    MATCHED = 4,
    PARTIALLY_MATCHED = 5,
    DIVERGENT = 6,
    IGNORED = 7,
    REVERSED = 8
}

public enum CardSettlementStatus
{
    EXPECTED = 1,
    PARTIALLY_SETTLED = 2,
    SETTLED = 3,
    CANCELLED = 4,
    DIVERGENT = 5
}
