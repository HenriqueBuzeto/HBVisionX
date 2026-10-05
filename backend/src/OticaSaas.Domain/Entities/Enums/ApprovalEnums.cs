using System;

namespace OticaSaas.Domain.Entities.Enums;

public enum ApprovalOperationType
{
    REFUND_RECEIVABLE = 1,
    CANCEL_SALE = 2,
    MANUAL_DISCOUNT_OVER_LIMIT = 3,
    REOPEN_FINANCIAL_PERIOD = 4,
    MANUAL_CASH_ADJUSTMENT = 5,
    WRITE_OFF_BAD_DEBT = 6,
    HIGH_VALUE_PAYABLE = 7,
    BUDGET_REVISION_ACTIVATION = 8
}

public enum FinancialApprovalRequestStatus
{
    PENDING = 1,
    IN_REVIEW = 2,
    APPROVED = 3,
    EXECUTING = 4,
    EXECUTED = 5,
    REJECTED = 6,
    EXPIRED = 7,
    CANCELLED = 8,
    EXECUTION_FAILED = 9
}

public enum ApprovalStepStatus
{
    PENDING = 1,
    APPROVED = 2,
    REJECTED = 3,
    BYPASSED = 4
}
