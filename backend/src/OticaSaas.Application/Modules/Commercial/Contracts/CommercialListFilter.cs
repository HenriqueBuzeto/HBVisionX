using System;

namespace OticaSaas.Application.Modules.Commercial.Contracts;

public class CommercialListFilter
{
    public string? SearchQuery { get; set; }
    
    public DateTimeOffset? StartDate { get; set; }
    public DateTimeOffset? EndDate { get; set; }
    
    public string? Status { get; set; }
    public string?[]? Statuses { get; set; }
    
    public Guid? CustomerId { get; set; }
    public Guid? SellerId { get; set; }
    
    public Guid? BranchId { get; set; }
    
    // IPaginatedQuery implementation (common standard in the codebase)
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? SortBy { get; set; } = "createdAt";
    public string? SortDirection { get; set; } = "desc";
}
