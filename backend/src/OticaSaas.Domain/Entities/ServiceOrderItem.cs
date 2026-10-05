using System;
using OticaSaas.Domain.Entities.Enums.OS;

namespace OticaSaas.Domain.Entities;

public class ServiceOrderItem : TenantEntity
{
    public Guid OpticalServiceOrderId { get; private set; }
    public OpticalServiceOrder? OpticalServiceOrder { get; private set; }

    public ServiceOrderItemType ItemType { get; private set; }

    public Guid? ProductId { get; private set; }
    public Guid? VariantId { get; private set; }

    public string DescriptionSnapshot { get; private set; }
    public string? SkuSnapshot { get; private set; }
    public string? BrandSnapshot { get; private set; }

    public LensEye? EyeSide { get; private set; }

    public decimal Quantity { get; private set; }
    public decimal GrossUnitPrice { get; private set; }
    public decimal ItemDiscountAmount { get; private set; }
    public decimal AllocatedOrderDiscountAmount { get; private set; }
    public decimal NetUnitPrice { get; private set; }
    public decimal NetLineTotal { get; private set; }

    public Guid? AgreementId { get; private set; }
    public decimal AgreementDiscountAmount { get; private set; }
    public Guid? PricingDecisionSnapshotId { get; private set; }

    public bool RequiresStockReservation { get; private set; }
    public Guid? StockReservationId { get; private set; }

    public long Version { get; private set; }

    protected ServiceOrderItem() 
    {
        DescriptionSnapshot = string.Empty;
    }

    public ServiceOrderItem(
        Guid tenantId,
        Guid opticalServiceOrderId,
        ServiceOrderItemType itemType,
        string descriptionSnapshot,
        decimal quantity,
        decimal grossUnitPrice,
        decimal itemDiscountAmount = 0,
        decimal allocatedOrderDiscountAmount = 0,
        Guid? productId = null,
        Guid? variantId = null,
        string? skuSnapshot = null,
        string? brandSnapshot = null,
        LensEye? eyeSide = null,
        Guid? agreementId = null,
        decimal agreementDiscountAmount = 0,
        Guid? pricingDecisionSnapshotId = null,
        bool requiresStockReservation = false,
        Guid? stockReservationId = null)
    {
        TenantId = tenantId;
        OpticalServiceOrderId = opticalServiceOrderId;
        ItemType = itemType;
        DescriptionSnapshot = descriptionSnapshot ?? throw new ArgumentNullException(nameof(descriptionSnapshot));
        Quantity = quantity > 0 ? quantity : throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
        GrossUnitPrice = grossUnitPrice;
        ItemDiscountAmount = itemDiscountAmount;
        AllocatedOrderDiscountAmount = allocatedOrderDiscountAmount;
        
        ProductId = productId;
        VariantId = variantId;
        SkuSnapshot = skuSnapshot;
        BrandSnapshot = brandSnapshot;
        EyeSide = eyeSide;
        AgreementId = agreementId;
        AgreementDiscountAmount = agreementDiscountAmount;
        PricingDecisionSnapshotId = pricingDecisionSnapshotId;
        RequiresStockReservation = requiresStockReservation;
        StockReservationId = stockReservationId;

        CalculateTotals();
        Version = 1;
    }

    public void UpdateDiscount(decimal itemDiscountAmount, decimal allocatedOrderDiscountAmount)
    {
        ItemDiscountAmount = itemDiscountAmount;
        AllocatedOrderDiscountAmount = allocatedOrderDiscountAmount;
        CalculateTotals();
        Version++;
    }

    public void SetStockReservation(Guid stockReservationId)
    {
        StockReservationId = stockReservationId;
        RequiresStockReservation = true;
        Version++;
    }

    public void ClearStockReservation()
    {
        StockReservationId = null;
        Version++;
    }

    private void CalculateTotals()
    {
        decimal totalDiscountPerUnit = Quantity > 0 ? (ItemDiscountAmount + AllocatedOrderDiscountAmount) / Quantity : 0;
        NetUnitPrice = GrossUnitPrice - totalDiscountPerUnit;
        NetLineTotal = (GrossUnitPrice * Quantity) - (ItemDiscountAmount + AllocatedOrderDiscountAmount);
    }
}
