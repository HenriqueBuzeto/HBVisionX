using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Queries.Consignment;

public class GetConsignmentAgreementDetailQuery : IRequest<ConsignmentAgreementDetailDto?>
{
    public Guid TenantId { get; set; }
    public Guid AgreementId { get; set; }
}

public class ConsignmentAgreementDetailDto
{
    public Guid Id { get; set; }
    public string AgreementNumber { get; set; } = string.Empty;
    public string Modality { get; set; } = string.Empty;
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public Guid WarehouseId { get; set; }
    public string WarehouseName { get; set; } = string.Empty;

    public Guid? SupplierId { get; set; }
    public string? SupplierName { get; set; }
    public string? SupplierDocument { get; set; }

    public Guid? PartnerBranchId { get; set; }
    public string? PartnerBranchName { get; set; }
    public string? PartnerBranchCnpj { get; set; }

    public DateTimeOffset StartDate { get; set; }
    public DateTimeOffset? EndDate { get; set; }

    public string Status { get; set; } = string.Empty;
    public string FiscalStatus { get; set; } = string.Empty;
    public Guid? FiscalDocumentId { get; set; }
    public string? FiscalDocumentKey { get; set; }

    public decimal CommissionPercentage { get; set; }
    public string? SettlementTerms { get; set; }
    public string? Notes { get; set; }
    public long Version { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public List<ConsignmentAgreementItemDto> Items { get; set; } = new();
    public List<ConsignmentEventDto> Events { get; set; } = new();
}

public class ConsignmentAgreementItemDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductSku { get; set; } = string.Empty;
    public Guid? ProductVariantId { get; set; }
    public decimal AgreedQuantity { get; set; }
    public decimal ReceivedOrShippedQuantity { get; set; }
    public decimal SoldQuantity { get; set; }
    public decimal ReturnedQuantity { get; set; }
    public decimal AvailableQuantity => Math.Max(0, ReceivedOrShippedQuantity - SoldQuantity - ReturnedQuantity);
    public decimal UnitAgreedPrice { get; set; }
    public decimal? UnitCost { get; set; }
}

public class ConsignmentEventDto
{
    public Guid Id { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string? MetadataJson { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class GetConsignmentAgreementDetailQueryHandler : IRequestHandler<GetConsignmentAgreementDetailQuery, ConsignmentAgreementDetailDto?>
{
    private readonly AppDbContext _dbContext;

    public GetConsignmentAgreementDetailQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ConsignmentAgreementDetailDto?> Handle(GetConsignmentAgreementDetailQuery request, CancellationToken cancellationToken)
    {
        var agreement = await _dbContext.ConsignmentAgreements
            .AsNoTracking()
            .Include(c => c.Branch)
            .Include(c => c.Warehouse)
            .Include(c => c.Supplier)
            .Include(c => c.PartnerBranch)
            .Include(c => c.Items)
                .ThenInclude(i => i.Product)
            .Include(c => c.Events)
            .FirstOrDefaultAsync(c => c.Id == request.AgreementId && c.TenantId == request.TenantId, cancellationToken);

        if (agreement == null) return null;

        return new ConsignmentAgreementDetailDto
        {
            Id = agreement.Id,
            AgreementNumber = agreement.AgreementNumber,
            Modality = agreement.Modality,
            BranchId = agreement.BranchId,
            BranchName = agreement.Branch?.Name ?? "N/A",
            WarehouseId = agreement.WarehouseId,
            WarehouseName = agreement.Warehouse?.Name ?? "N/A",
            SupplierId = agreement.SupplierId,
            SupplierName = agreement.Supplier?.Name,
            SupplierDocument = agreement.Supplier?.Document,
            PartnerBranchId = agreement.PartnerBranchId,
            PartnerBranchName = agreement.PartnerBranch?.Name,
            PartnerBranchCnpj = agreement.PartnerBranch?.Cnpj,
            StartDate = agreement.StartDate,
            EndDate = agreement.EndDate,
            Status = agreement.Status,
            FiscalStatus = agreement.FiscalStatus,
            FiscalDocumentId = agreement.FiscalDocumentId,
            FiscalDocumentKey = agreement.FiscalDocumentKey,
            CommissionPercentage = agreement.CommissionPercentage,
            SettlementTerms = agreement.SettlementTerms,
            Notes = agreement.Notes,
            Version = agreement.Version,
            CreatedAt = agreement.CreatedAt,
            UpdatedAt = agreement.UpdatedAt,
            Items = agreement.Items.Select(i => new ConsignmentAgreementItemDto
            {
                Id = i.Id,
                ProductId = i.ProductId,
                ProductName = i.Product?.Name ?? "Produto",
                ProductSku = i.Product?.Sku ?? "",
                ProductVariantId = i.ProductVariantId,
                AgreedQuantity = i.AgreedQuantity,
                ReceivedOrShippedQuantity = i.ReceivedOrShippedQuantity,
                SoldQuantity = i.SoldQuantity,
                ReturnedQuantity = i.ReturnedQuantity,
                UnitAgreedPrice = i.UnitAgreedPrice,
                UnitCost = i.UnitCost
            }).ToList(),
            Events = agreement.Events.OrderBy(e => e.CreatedAt).Select(e => new ConsignmentEventDto
            {
                Id = e.Id,
                EventType = e.EventType,
                Description = e.Description,
                UserId = e.UserId,
                MetadataJson = e.MetadataJson,
                CreatedAt = e.CreatedAt
            }).ToList()
        };
    }
}
