using System;
using System.Collections.Generic;
using MediatR;
using OticaSaas.Application.DTOs;
using OticaSaas.Application.Common;

namespace OticaSaas.Application.Features.Stock.Queries.Audit;

public class GetOperationalAuditQuery : IRequest<PagedResult<OperationalAuditItemDto>>
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? ProductId { get; set; }
    public Guid? UserId { get; set; }
    
    // Type of operation: INVENTORY, ADJUSTMENT, SALE, TRANSFER, RESERVATION, PURCHASE
    public string? OperationType { get; set; }
    public string? DocumentNumber { get; set; }
    
    public DateTimeOffset? StartDate { get; set; }
    public DateTimeOffset? EndDate { get; set; }
    
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class OperationalAuditItemDto
{
    public Guid MovementId { get; set; }
    public DateTimeOffset Date { get; set; }
    public string OperationType { get; set; } = string.Empty;
    
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? VariantName { get; set; }
    
    public string BranchName { get; set; } = string.Empty;
    public string WarehouseName { get; set; } = string.Empty;
    
    public decimal PhysicalBefore { get; set; }
    public decimal PhysicalDelta { get; set; }
    public decimal PhysicalAfter { get; set; }
    
    public string? ReferenceType { get; set; }
    public Guid? ReferenceId { get; set; }
    public string? DocumentNumber { get; set; }
    
    public Guid? UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
}
