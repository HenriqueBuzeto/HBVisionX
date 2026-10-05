using System;
using System.Collections.Generic;
using System.Linq;
using OticaSaas.Application.DataMigrations.Sales.Canonical;

namespace OticaSaas.Application.DataMigrations.Sales.Mapping;

public sealed class SalesCanonicalMapper : ISalesCanonicalMapper
{
    public CanonicalSaleAggregate MapToCanonical(RawSaleDataset raw, string tenantId, string branchId)
    {
        var status = raw.Header.Status switch
        {
            "F" => "Completed",
            "C" => "Cancelled",
            "D" => "Returned",
            "P" => "PartiallyReturned",
            "A" => "Open",
            "O" => "Draft",
            _ => "Unknown"
        };

        DateTimeOffset? soldAt = null;
        if (DateTimeOffset.TryParse(raw.Header.Data, out var parsedData))
        {
            soldAt = parsedData;
        }

        DateTimeOffset? cancelledAt = null;
        if (!string.IsNullOrEmpty(raw.Header.CanceladoEm) && DateTimeOffset.TryParse(raw.Header.CanceladoEm, out var parsedCancel))
        {
            cancelledAt = parsedCancel;
        }

        var sale = new CanonicalSale(
            SourceSystem: "Legacy",
            SourceTable: "venda",
            SourcePrimaryKey: raw.Header.Id,
            LegacySaleNumber: raw.Header.Numero,
            TenantCandidate: tenantId,
            BranchCandidate: raw.Header.FilialId ?? string.Empty,
            Status: status,
            SubtotalAmount: raw.Header.Subtotal,
            DiscountAmount: raw.Header.Desconto,
            SurchargeAmount: raw.Header.Acrescimo,
            TotalAmount: raw.Header.Total,
            Notes: null,
            SoldAt: soldAt,
            CancelledAt: cancelledAt,
            CancelReason: status == "Cancelled" ? "Legacy cancellation record" : null,
            CustomerReference: raw.Header.ClienteId,
            SellerReference: raw.Header.VendedorId,
            CashSessionReference: raw.Header.CaixaId
        );

        var items = raw.Items.Select(item => new CanonicalSaleItem(
            SourcePrimaryKey: item.Id,
            Description: $"Product ID: {item.ProdutoId}",
            Quantity: item.Qtd,
            UnitPrice: item.PrecoUnitario,
            DiscountAmount: item.Desconto,
            SurchargeAmount: 0m, // Surcharge by item not supported in legacy raw structure
            LineTotal: item.Total,
            SourceProductKey: item.ProdutoId,
            SourceVariantKey: item.GradeId,
            LegacySku: null,
            LegacyEan: null
        )).ToList();

        var payments = raw.Payments.Select(p => {
            DateTimeOffset paidAtTime = soldAt ?? DateTimeOffset.UtcNow;
            return new CanonicalPayment(
                SourcePrimaryKey: p.Id,
                Amount: p.Valor,
                PaymentMethod: p.FormaPagto,
                PaidAt: paidAtTime,
                CashSessionReference: p.CaixaId
            );
        }).ToList();

        var receivables = raw.Receivables.Select(r => {
            DateTimeOffset due = DateTimeOffset.UtcNow.AddMonths(r.NumeroParcela);
            if (DateTimeOffset.TryParse(r.Vencimento, out var parsedDue))
            {
                due = parsedDue;
            }

            return new CanonicalReceivable(
                SourcePrimaryKey: r.Id,
                InstallmentNumber: r.NumeroParcela,
                DueDate: due,
                PaidAt: r.ValorPago > 0 ? (DateTimeOffset?)due : null,
                PrincipalAmount: r.Valor,
                PaidAmount: r.ValorPago,
                Status: r.Status
            );
        }).ToList();

        return new CanonicalSaleAggregate(
            Sale: sale,
            Items: items,
            Payments: payments,
            Receivables: receivables,
            FiscalDocuments: new List<CanonicalFiscalDocument>(),
            Commissions: new List<CanonicalCommission>(),
            WorkOrders: new List<CanonicalWorkOrderReference>(),
            Prescriptions: new List<CanonicalPrescriptionReference>()
        );
    }
}
