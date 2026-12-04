using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Domain.Constants;

namespace OticaSaas.Application.Features.Stock.Queries.Alerts;

public class GetStockAlertsKpisQuery : IRequest<StockAlertsKpisDto>
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
}

public class GetStockAlertsKpisQueryHandler : IRequestHandler<GetStockAlertsKpisQuery, StockAlertsKpisDto>
{
    private readonly ISender _sender;

    public GetStockAlertsKpisQueryHandler(ISender sender)
    {
        _sender = sender;
    }

    public async Task<StockAlertsKpisDto> Handle(GetStockAlertsKpisQuery request, CancellationToken cancellationToken)
    {
        var alerts = await _sender.Send(new GetStockAlertsEnterpriseQuery
        {
            TenantId = request.TenantId,
            BranchId = request.BranchId
        }, cancellationToken);

        var critical = alerts.Count(a => a.Severity == StockAlertConstants.SeverityCritical);
        var high = alerts.Count(a => a.Severity == StockAlertConstants.SeverityHigh);
        var medium = alerts.Count(a => a.Severity == StockAlertConstants.SeverityMedium);
        var low = alerts.Count(a => a.Severity == StockAlertConstants.SeverityLow);

        var open = alerts.Count(a => a.Status == StockAlertConstants.StatusOpen);
        var awaitingAction = alerts.Count(a => a.Status == StockAlertConstants.StatusOpen || a.Status == StockAlertConstants.StatusAcknowledged);
        var overdue = alerts.Count(a => a.Type.Contains("OVERDUE") || a.Type.Contains("DELAY") || a.Type.Contains("TOO_LONG"));
        var resolved = alerts.Count(a => a.Status == StockAlertConstants.StatusResolved);
        var integrity = alerts.Count(a => a.Category == StockAlertConstants.CategoryIntegrity || a.Type == StockAlertConstants.TypeStockNegative || a.Type == StockAlertConstants.TypeTransferDiscrepancy);

        return new StockAlertsKpisDto(
            critical,
            high,
            medium,
            low,
            open,
            awaitingAction,
            overdue,
            resolved,
            integrity,
            alerts.Count
        );
    }
}
