using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Admin;

public interface IBillingReconciliationService
{
    Task<List<ReconciliationDiscrepancy>> ReconcileAsync(CancellationToken cancellationToken);
}

public sealed class BillingReconciliationService : IBillingReconciliationService
{
    private readonly AppDbContext _dbContext;
    private readonly IBillingGateway _billingGateway;

    public BillingReconciliationService(AppDbContext dbContext, IBillingGateway billingGateway)
    {
        _dbContext = dbContext;
        _billingGateway = billingGateway;
    }

    public async Task<List<ReconciliationDiscrepancy>> ReconcileAsync(CancellationToken cancellationToken)
    {
        var discrepancies = new List<ReconciliationDiscrepancy>();

        // Query open/pending local invoices
        var openInvoices = await _dbContext.SubscriptionInvoices
            .Include(i => i.Tenant)
            .Where(i => i.Status == "open" && i.ProviderInvoiceId != null)
            .ToListAsync(cancellationToken);

        foreach (var invoice in openInvoices)
        {
            // For safety reconciliation: in a real system we fetch the gateway status.
            // If the providerStatus says "paid" but local says "open", we highlight this discrepancy.
            if (invoice.ProviderStatus == "paid")
            {
                discrepancies.Add(new ReconciliationDiscrepancy
                {
                    InvoiceId = invoice.Id,
                    InvoiceNumber = invoice.InvoiceNumber,
                    TenantId = invoice.TenantId,
                    TenantName = invoice.Tenant?.Name ?? "Unknown",
                    LocalStatus = invoice.Status,
                    GatewayStatus = "paid",
                    Description = "Cobrança paga no Gateway, mas consta como aberta localmente.",
                    SuggestedAction = "Executar confirmação de pagamento e baixa manual/automática local."
                });
            }
        }

        // Search for orphan local invoices (missing provider link)
        var orphanInvoices = await _dbContext.SubscriptionInvoices
            .Include(i => i.Tenant)
            .Where(i => i.ProviderInvoiceId == null && i.Status == "open")
            .ToListAsync(cancellationToken);

        foreach (var invoice in orphanInvoices)
        {
            discrepancies.Add(new ReconciliationDiscrepancy
            {
                InvoiceId = invoice.Id,
                InvoiceNumber = invoice.InvoiceNumber,
                TenantId = invoice.TenantId,
                TenantName = invoice.Tenant?.Name ?? "Unknown",
                LocalStatus = invoice.Status,
                GatewayStatus = "none",
                Description = "Cobrança sem ID de Provedor de pagamento associado.",
                SuggestedAction = "Sincronizar cobrança gerando Pix/boleto no gateway de faturamento."
            });
        }

        return discrepancies;
    }
}

public sealed class ReconciliationDiscrepancy
{
    public Guid InvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public Guid TenantId { get; set; }
    public string TenantName { get; set; } = string.Empty;
    public string LocalStatus { get; set; } = string.Empty;
    public string GatewayStatus { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string SuggestedAction { get; set; } = string.Empty;
}
