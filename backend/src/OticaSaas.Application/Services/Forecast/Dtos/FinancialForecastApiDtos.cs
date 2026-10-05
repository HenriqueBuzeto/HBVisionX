using System;
using System.Collections.Generic;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Application.Services.Forecast.Dtos;

public record CreateForecastScenarioRequestDto(
    Guid TenantId,
    Guid? BranchId,
    int FiscalYear,
    string Code,
    string Title,
    string? Description,
    ScenarioType ScenarioType,
    ForecastHorizonMode HorizonMode,
    DateOnly HorizonStart,
    DateOnly HorizonEnd
);

public record CreateForecastRevisionRequestDto(
    string Title,
    string? ChangeReason,
    List<ForecastDriverInputDto> Drivers,
    byte[] Version
);

public record PublishForecastRevisionRequestDto(
    byte[] Version
);

public record ForecastScenarioResponseDto(
    Guid Id,
    Guid TenantId,
    Guid? BranchId,
    int FiscalYear,
    string Code,
    string Title,
    string? Description,
    ScenarioType ScenarioType,
    ForecastHorizonMode HorizonMode,
    DateOnly HorizonStart,
    DateOnly HorizonEnd,
    byte[] Version,
    DateTime CreatedAt,
    ForecastRevisionResponseDto? ActiveRevision
);

public record ForecastRevisionResponseDto(
    Guid Id,
    Guid ScenarioId,
    int RevisionNumber,
    string Title,
    string? ChangeReason,
    ForecastStatus Status,
    bool IsActive,
    Guid? BaselineBudgetRevisionId,
    DateTimeOffset BaselineCutoffAt,
    string BaselineDataHash,
    DateTimeOffset GeneratedAt,
    DateTime CreatedAt,
    DateTimeOffset? ApprovedAt,
    List<ForecastDriverInputDto> Drivers
);
