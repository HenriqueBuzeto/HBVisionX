using System;

namespace OticaSaas.Domain.Entities;

public class ServiceOrderMeasurements
{
    public decimal? DnpRight { get; private set; }
    public decimal? DnpLeft { get; private set; }
    public decimal? PrescriptionBinocularPd { get; private set; }
    public decimal? CalculatedBinocularPd => (DnpRight.HasValue && DnpLeft.HasValue) ? DnpRight.Value + DnpLeft.Value : PrescriptionBinocularPd;
    public decimal? RightHeight { get; private set; }
    public decimal? LeftHeight { get; private set; }
    public decimal? NearPd { get; private set; }

    protected ServiceOrderMeasurements() { } // EF Core

    public ServiceOrderMeasurements(
        decimal? dnpRight, 
        decimal? dnpLeft, 
        decimal? prescriptionBinocularPd, 
        decimal? rightHeight, 
        decimal? leftHeight,
        decimal? nearPd)
    {
        SetValues(dnpRight, dnpLeft, prescriptionBinocularPd, rightHeight, leftHeight, nearPd);
    }

    public void Update(
        decimal? dnpRight, 
        decimal? dnpLeft, 
        decimal? prescriptionBinocularPd, 
        decimal? rightHeight, 
        decimal? leftHeight,
        decimal? nearPd)
    {
        SetValues(dnpRight, dnpLeft, prescriptionBinocularPd, rightHeight, leftHeight, nearPd);
    }

    private void SetValues(
        decimal? dnpRight, 
        decimal? dnpLeft, 
        decimal? prescriptionBinocularPd, 
        decimal? rightHeight, 
        decimal? leftHeight,
        decimal? nearPd)
    {
        if (dnpRight.HasValue && dnpRight.Value <= 0) throw new ArgumentException("DnpRight must be greater than zero");
        if (dnpLeft.HasValue && dnpLeft.Value <= 0) throw new ArgumentException("DnpLeft must be greater than zero");
        if (prescriptionBinocularPd.HasValue && prescriptionBinocularPd.Value <= 0) throw new ArgumentException("PrescriptionBinocularPd must be greater than zero");
        if (rightHeight.HasValue && rightHeight.Value <= 0) throw new ArgumentException("RightHeight must be greater than zero");
        if (leftHeight.HasValue && leftHeight.Value <= 0) throw new ArgumentException("LeftHeight must be greater than zero");
        if (nearPd.HasValue && nearPd.Value <= 0) throw new ArgumentException("NearPd must be greater than zero");

        DnpRight = dnpRight;
        DnpLeft = dnpLeft;
        PrescriptionBinocularPd = prescriptionBinocularPd;
        RightHeight = rightHeight;
        LeftHeight = leftHeight;
        NearPd = nearPd;
    }
}
