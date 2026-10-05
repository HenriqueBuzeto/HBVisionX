using System;
using System.Collections.Generic;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Application.Services.Collection.Dtos;

public record CollectionCaseEvaluationRequestDto(
    Guid TenantId,
    Guid? BranchId,
    DateOnly ReferenceDate
);

public record CollectionCaseSummaryDto(
    Guid CollectionCaseId,
    Guid CustomerId,
    decimal TotalOutstanding,
    decimal TotalOverdue,
    int OldestOverdueDays,
    CollectionCaseStatus Status,
    bool HasActivePromise,
    List<CollectionActionSummaryDto> DispatchedActions
);

public record CollectionActionSummaryDto(
    Guid ActionId,
    CollectionActionType ActionType,
    CollectionActionStatus Status,
    string IdempotencyKey,
    DateTimeOffset DecidedAt
);

public record PaymentPromiseCreateDto(
    Guid TenantId,
    Guid CustomerId,
    Guid CollectionCaseId,
    decimal PromisedAmount,
    DateOnly PromisedDate,
    List<Guid> TargetReceivableIds,
    string CreatedByUserId,
    int PromiseGraceDays = 1
);

public record PaymentPromiseEvaluationResultDto(
    Guid PromiseId,
    PaymentPromiseStatus Status,
    decimal PromisedAmount,
    decimal TotalPaidSincePromise,
    bool RequiredCreditReevaluation
);

public record RenegotiationCreateDto(
    Guid TenantId,
    Guid CustomerId,
    Guid CollectionCaseId,
    List<Guid> OriginalReceivableIds,
    decimal NegotiatedDiscount,
    decimal DownPaymentAmount,
    int NumberOfInstallments,
    DateOnly FirstDueDate
);

public record RenegotiationExecutionResultDto(
    Guid AgreementId,
    DebtRenegotiationStatus Status,
    decimal NegotiatedTotal,
    int GeneratedInstallmentsCount,
    Guid? ApprovalRequestId
);
