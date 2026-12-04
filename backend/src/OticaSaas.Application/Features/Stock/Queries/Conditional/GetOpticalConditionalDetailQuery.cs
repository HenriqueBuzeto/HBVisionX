using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Queries.Conditional;

public class GetOpticalConditionalDetailQuery : IRequest<OpticalConditionalDetailDto?>
{
    public Guid TenantId { get; set; }
    public Guid ConditionalId { get; set; }
}

public class OpticalConditionalDetailDto
{
    public Guid Id { get; set; }
    public string ConditionalNumber { get; set; } = string.Empty;
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public Guid WarehouseId { get; set; }
    public string WarehouseName { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerDocument { get; set; }
    public string? CustomerPhone { get; set; }
    public Guid ResponsibleUserId { get; set; }

    public DateTimeOffset? DispatchedAt { get; set; }
    public DateTimeOffset DueDate { get; set; }
    public DateTimeOffset? FiscalDueDate { get; set; }

    public string Status { get; set; } = string.Empty;
    public string FiscalFramework { get; set; } = string.Empty;
    public string FiscalStatus { get; set; } = string.Empty;
    public Guid? FiscalDocumentId { get; set; }
    public string? FiscalDocumentKey { get; set; }

    public string? TermAcceptedHash { get; set; }
    public DateTimeOffset? TermAcceptedAt { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public List<OpticalConditionalItemDto> Items { get; set; } = new();
    public List<OpticalConditionalEventDto> Events { get; set; } = new();
}

public class OpticalConditionalItemDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductSku { get; set; } = string.Empty;
    public Guid? ProductVariantId { get; set; }
    public decimal DeliveredQuantity { get; set; }
    public decimal ReturnedQuantity { get; set; }
    public decimal ConvertedQuantity { get; set; }
    public decimal DamagedQuantity { get; set; }
    public decimal PendingQuantity { get; set; }
    public decimal ReferencePrice { get; set; }
    public decimal? UnitCost { get; set; }
    public string? ReturnInspectionNotes { get; set; }
}

public class OpticalConditionalEventDto
{
    public Guid Id { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class GetOpticalConditionalDetailQueryHandler : IRequestHandler<GetOpticalConditionalDetailQuery, OpticalConditionalDetailDto?>
{
    private readonly AppDbContext _dbContext;

    public GetOpticalConditionalDetailQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<OpticalConditionalDetailDto?> Handle(GetOpticalConditionalDetailQuery request, CancellationToken cancellationToken)
    {
        var c = await _dbContext.OpticalConditionals
            .AsNoTracking()
            .Include(x => x.Branch)
            .Include(x => x.Warehouse)
            .Include(x => x.Customer)
            .Include(x => x.Items)
                .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(x => x.Id == request.ConditionalId && x.TenantId == request.TenantId, cancellationToken);

        if (c == null) return null;

        var events = await _dbContext.OpticalConditionalEvents
            .AsNoTracking()
            .Where(e => e.OpticalConditionalId == c.Id && e.TenantId == request.TenantId)
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync(cancellationToken);

        return new OpticalConditionalDetailDto
        {
            Id = c.Id,
            ConditionalNumber = c.ConditionalNumber,
            BranchId = c.BranchId,
            BranchName = c.Branch?.Name ?? "N/A",
            WarehouseId = c.WarehouseId,
            WarehouseName = c.Warehouse?.Name ?? "N/A",
            CustomerId = c.CustomerId,
            CustomerName = c.Customer?.Name ?? "N/A",
            CustomerDocument = c.Customer?.Cpf,
            CustomerPhone = c.Customer?.Phone,
            ResponsibleUserId = c.ResponsibleUserId,
            DispatchedAt = c.DispatchedAt,
            DueDate = c.DueDate,
            FiscalDueDate = c.FiscalDueDate,
            Status = c.Status,
            FiscalFramework = c.FiscalFramework,
            FiscalStatus = c.FiscalStatus,
            FiscalDocumentId = c.FiscalDocumentId,
            FiscalDocumentKey = c.FiscalDocumentKey,
            TermAcceptedHash = c.TermAcceptedHash,
            TermAcceptedAt = c.TermAcceptedAt,
            Notes = c.Notes,
            CreatedAt = c.CreatedAt,
            UpdatedAt = c.UpdatedAt,
            Items = c.Items.Select(i => new OpticalConditionalItemDto
            {
                Id = i.Id,
                ProductId = i.ProductId,
                ProductName = i.Product?.Name ?? "Armação",
                ProductSku = i.Product?.Sku ?? string.Empty,
                ProductVariantId = i.ProductVariantId,
                DeliveredQuantity = i.DeliveredQuantity,
                ReturnedQuantity = i.ReturnedQuantity,
                ConvertedQuantity = i.ConvertedQuantity,
                DamagedQuantity = i.DamagedQuantity,
                PendingQuantity = i.DeliveredQuantity - i.ReturnedQuantity - i.ConvertedQuantity - i.DamagedQuantity,
                ReferencePrice = i.ReferencePrice,
                UnitCost = i.UnitCost,
                ReturnInspectionNotes = i.ReturnInspectionNotes
            }).ToList(),
            Events = events.Select(e => new OpticalConditionalEventDto
            {
                Id = e.Id,
                EventType = e.EventType,
                Description = e.Description,
                UserId = e.UserId,
                CreatedAt = e.CreatedAt
            }).ToList()
        };
    }
}
