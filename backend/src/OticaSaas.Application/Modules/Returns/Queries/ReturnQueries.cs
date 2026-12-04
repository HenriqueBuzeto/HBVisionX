using MediatR;
using OticaSaas.Application.Modules.Returns.DTOs;
using System;
using System.Collections.Generic;

namespace OticaSaas.Application.Modules.Returns.Queries;

public class GetReturnsListQuery : IRequest<GetReturnsListResult>
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public string? Search { get; set; }
    public string? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class GetReturnsListResult
{
    public List<ReturnListDto> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

public class GetReturnByIdQuery : IRequest<ReturnDetailDto?>
{
    public Guid TenantId { get; set; }
    public Guid Id { get; set; }
}

public class LookupSaleForReturnQuery : IRequest<SaleReturnLookupDto?>
{
    public Guid TenantId { get; set; }
    public string Query { get; set; } = string.Empty;
}

