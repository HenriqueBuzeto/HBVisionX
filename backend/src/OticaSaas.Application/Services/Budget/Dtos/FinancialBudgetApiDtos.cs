using System;
using System.Collections.Generic;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Application.Services.Budget.Dtos;

public record CreateBudgetRequestDto(
    Guid TenantId,
    Guid? BranchId,
    int FiscalYear,
    string Title,
    string? Description,
    BudgetNature Nature,
    List<CreateBudgetLineDto> Lines
);

public record CreateBudgetLineDto(
    int Month,
    Guid AccountId,
    Guid? CostCenterId,
    decimal BudgetedAmount
);

public record CreateRevisionRequestDto(
    string Title,
    string? ChangeReason,
    List<CreateBudgetLineDto> Lines,
    byte[] Version
);

public record SubmitRevisionRequestDto(
    string Justification,
    byte[] Version
);

public record BudgetResponseDto(
    Guid Id,
    Guid TenantId,
    Guid? BranchId,
    int FiscalYear,
    string Title,
    string? Description,
    BudgetNature Nature,
    BudgetStatus Status,
    byte[] Version,
    DateTime CreatedAt,
    BudgetRevisionResponseDto? ActiveRevision
);

public record BudgetRevisionResponseDto(
    Guid Id,
    Guid BudgetId,
    int RevisionNumber,
    string Title,
    string? ChangeReason,
    BudgetStatus Status,
    bool IsActive,
    Guid? ApprovalRequestId,
    DateTime CreatedAt,
    DateTimeOffset? ApprovedAt,
    List<BudgetLineResponseDto> Lines
);

public record BudgetLineResponseDto(
    Guid Id,
    int Month,
    Guid AccountId,
    Guid? CostCenterId,
    decimal BudgetedAmount
);
