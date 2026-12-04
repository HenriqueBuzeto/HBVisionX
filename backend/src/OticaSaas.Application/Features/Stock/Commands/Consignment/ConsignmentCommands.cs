using System;
using System.Collections.Generic;
using MediatR;
using OticaSaas.Application.DTOs.Inventory;

namespace OticaSaas.Application.Features.Stock.Commands.Consignment;

public class CreateConsignmentAgreementCommand : IRequest<Guid>
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public Guid WarehouseId { get; set; }
    public string Modality { get; set; } = "INBOUND_CONSIGNMENT"; // INBOUND_CONSIGNMENT ou OUTBOUND_CONSIGNMENT

    public Guid? SupplierId { get; set; }
    public Guid? PartnerBranchId { get; set; }

    public DateTimeOffset StartDate { get; set; }
    public DateTimeOffset? EndDate { get; set; }
    public decimal CommissionPercentage { get; set; }
    public string? SettlementTerms { get; set; }
    public string? Notes { get; set; }
    public Guid UserId { get; set; }

    public List<CreateConsignmentItemDto> Items { get; set; } = new();
}

public class CreateConsignmentItemDto
{
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitAgreedPrice { get; set; }
}

public class ReceiveOrShipConsignmentCommand : IRequest<StockMovementResultDto>
{
    public Guid TenantId { get; set; }
    public Guid AgreementId { get; set; }
    public Guid UserId { get; set; }
    public string? FiscalDocumentKey { get; set; }
    public string? CorrelationId { get; set; }
}

public class RecordConsignmentSaleCommand : IRequest<StockMovementResultDto>
{
    public Guid TenantId { get; set; }
    public Guid AgreementId { get; set; }
    public Guid UserId { get; set; }
    public List<ConsignmentSaleItemDto> Items { get; set; } = new();
    public string? CorrelationId { get; set; }
}

public class ConsignmentSaleItemDto
{
    public Guid ItemId { get; set; }
    public decimal QuantitySold { get; set; }
}

public class ReturnConsignmentCommand : IRequest<StockMovementResultDto>
{
    public Guid TenantId { get; set; }
    public Guid AgreementId { get; set; }
    public Guid UserId { get; set; }
    public List<ConsignmentReturnItemDto> Items { get; set; } = new();
    public string? CorrelationId { get; set; }
}

public class ConsignmentReturnItemDto
{
    public Guid ItemId { get; set; }
    public decimal QuantityReturned { get; set; }
}

public class SettleConsignmentCommand : IRequest<StockMovementResultDto>
{
    public Guid TenantId { get; set; }
    public Guid AgreementId { get; set; }
    public Guid UserId { get; set; }
    public string? FiscalDocumentKey { get; set; }
    public string? Notes { get; set; }
    public string? CorrelationId { get; set; }
}

public class CancelConsignmentCommand : IRequest<StockMovementResultDto>
{
    public Guid TenantId { get; set; }
    public Guid AgreementId { get; set; }
    public Guid UserId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? CorrelationId { get; set; }
}

