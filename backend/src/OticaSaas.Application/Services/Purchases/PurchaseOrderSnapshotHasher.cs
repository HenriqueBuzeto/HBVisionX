using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Application.Services.Purchases;

public sealed class PurchaseOrderSnapshotHasher : IPurchaseOrderSnapshotHasher
{
    public string GenerateSnapshotHash(PurchaseOrder order)
    {
        var sb = new StringBuilder();
        
        // Canonical header elements
        sb.Append($"Tenant:{order.TenantId}|");
        sb.Append($"Branch:{order.BranchId}|");
        sb.Append($"Supplier:{order.SupplierId}|");
        sb.Append($"Type:{order.OrderType}|");
        sb.Append($"Priority:{order.Priority}|");
        sb.Append($"EstDelivery:{order.EstimatedDeliveryDate?.ToString("yyyy-MM-dd")}|");
        sb.Append($"CostCenter:{order.CostCenterId}|");
        sb.Append($"PayCondition:{order.PaymentCondition}|");
        sb.Append($"ExtRef:{order.ExternalReference}|");
        sb.Append($"Subtotal:{order.SubtotalAmount.ToString("F2")}|");
        sb.Append($"ItemsDiscount:{order.ItemsDiscountAmount.ToString("F2")}|");
        sb.Append($"GenDiscount:{order.GeneralDiscountAmount.ToString("F2")}|");
        sb.Append($"Freight:{order.FreightAmount.ToString("F2")}|");
        sb.Append($"Insurance:{order.InsuranceAmount.ToString("F2")}|");
        sb.Append($"OtherExpenses:{order.OtherExpensesAmount.ToString("F2")}|");
        sb.Append($"EstTaxes:{order.EstimatedTaxesAmount.ToString("F2")}|");
        sb.Append($"Total:{order.TotalAmount.ToString("F2")}|");
        sb.Append($"SupplierNotes:{order.SupplierNotes}|");

        // Canonical item elements sorted by item Id (assign IDs beforehand if not persisted)
        var sortedItems = order.Items
            .OrderBy(i => i.Id)
            .ToList();

        foreach (var item in sortedItems)
        {
            // Assign Guid if it is empty to ensure uniqueness
            if (item.Id == Guid.Empty)
            {
                item.Id = Guid.NewGuid();
            }

            sb.Append("Item:[");
            sb.Append($"Id:{item.Id}|");
            sb.Append($"Product:{item.ProductId}|");
            sb.Append($"Variant:{item.ProductVariantId}|");
            sb.Append($"Code:{item.SupplierProductCode}|");
            sb.Append($"Uom:{item.UnitOfMeasure}|");
            sb.Append($"Desc:{item.Description?.Trim()}|");
            sb.Append($"Qty:{item.QuantityOrdered.ToString("F4")}|");
            sb.Append($"Cost:{item.UnitCost.ToString("F6")}|");
            sb.Append($"Disc:{item.DiscountAmount.ToString("F2")}|");
            sb.Append($"Add:{item.AdditionalAmount.ToString("F2")}|");
            sb.Append($"Notes:{item.ItemNotes}|");
            sb.Append("]");
        }

        var inputBytes = Encoding.UTF8.GetBytes(sb.ToString());
        var hashBytes = SHA256.HashData(inputBytes);
        
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }
}
