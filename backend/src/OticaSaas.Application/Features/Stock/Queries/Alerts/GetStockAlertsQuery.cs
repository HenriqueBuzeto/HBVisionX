using System;
using System.Collections.Generic;
using MediatR;

namespace OticaSaas.Application.Features.Stock.Queries.Alerts;

public class GetStockAlertsQuery : IRequest<List<StockAlertDto>>
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
}

public class StockAlertDto
{
    public string AlertType { get; set; } = string.Empty;
    public string Severity { get; set; } = "INFO";
    public string Message { get; set; } = string.Empty;
    public Guid? ReferenceId { get; set; }
    public string? ReferenceType { get; set; }
}
