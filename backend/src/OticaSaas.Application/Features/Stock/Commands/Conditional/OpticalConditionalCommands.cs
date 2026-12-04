using System;
using System.Collections.Generic;
using MediatR;
using OticaSaas.Application.DTOs.Inventory;

namespace OticaSaas.Application.Features.Stock.Commands.Conditional;

public class CreateOpticalConditionalCommand : IRequest<Guid>
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid UserId { get; set; }

    public int ReturnDaysLimit { get; set; } = 7;
    public string? FiscalFramework { get; set; }
    public string? Notes { get; set; }

    public List<CreateConditionalItemDto> Items { get; set; } = new();
}

public class CreateConditionalItemDto
{
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public decimal Quantity { get; set; }
    public decimal ReferencePrice { get; set; }
}

public class DispatchOpticalConditionalCommand : IRequest<StockMovementResultDto>
{
    public Guid TenantId { get; set; }
    public Guid ConditionalId { get; set; }
    public Guid UserId { get; set; }
    public string? TermAcceptedHash { get; set; }
    public string? CorrelationId { get; set; }
}

public class ReturnOpticalConditionalCommand : IRequest<StockMovementResultDto>
{
    public Guid TenantId { get; set; }
    public Guid ConditionalId { get; set; }
    public Guid UserId { get; set; }
    public List<ReturnConditionalItemDto> Items { get; set; } = new();
    public string? CorrelationId { get; set; }
}

public class ReturnConditionalItemDto
{
    public Guid ItemId { get; set; }
    public decimal ReturnedQuantity { get; set; }
    public decimal DamagedQuantity { get; set; }
    public string? InspectionNotes { get; set; }
}

public class ConvertOpticalConditionalToSaleCommand : IRequest<StockMovementResultDto>
{
    public Guid TenantId { get; set; }
    public Guid ConditionalId { get; set; }
    public Guid UserId { get; set; }
    public List<ConvertConditionalItemDto> Items { get; set; } = new();
    public string? CorrelationId { get; set; }
}

public class ConvertConditionalItemDto
{
    public Guid ItemId { get; set; }
    public decimal QuantityToConvert { get; set; }
    public decimal FinalSalePrice { get; set; }
}

public class CancelOpticalConditionalCommand : IRequest<bool>
{
    public Guid TenantId { get; set; }
    public Guid ConditionalId { get; set; }
    public Guid UserId { get; set; }
    public string? Reason { get; set; }
}
