using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Xunit;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums.OS;
using OticaSaas.Domain.Services.OS;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Infrastructure.Services.OS;

namespace OticaSaas.Api.Tests.Domain.OS;

public class OpticalServiceOrderDomainTests
{
    private readonly IOpticalServiceOrderTransitionPolicy _policy = new OpticalServiceOrderTransitionPolicy();

    [Fact]
    public void Prescription_Invariants_Are_Enforced()
    {
        var rx = new OpticalEyePrescription(
            sphere: -2.50m, 
            cylinder: -1.25m, 
            axis: 90, 
            addition: 1.00m);
        
        Assert.Equal(-2.50m, rx.Sphere);
        Assert.Equal(-1.25m, rx.Cylinder);
        Assert.Equal(90, rx.Axis);
        Assert.Equal(1.00m, rx.Addition);

        // Invalid step
        Assert.Throws<ArgumentException>(() => new OpticalEyePrescription(-2.30m, 0, null, 0));
        
        // Axis required when cylinder != 0
        Assert.Throws<ArgumentException>(() => new OpticalEyePrescription(0, -1.00m, null, 0));
        Assert.Throws<ArgumentException>(() => new OpticalEyePrescription(0, -1.00m, 0, 0));

        // Negative addition not allowed
        Assert.Throws<ArgumentException>(() => new OpticalEyePrescription(0, 0, null, -1.00m));
        
        // Valid prisms
        var rxPrism = new OpticalEyePrescription(0, 0, null, 0, 2.0m, PrismHorizontalBase.IN);
        Assert.Equal(2.0m, rxPrism.PrismHorizontal);
        
        // Invalid prism: missing base
        Assert.Throws<ArgumentException>(() => new OpticalEyePrescription(0, 0, null, 0, 2.0m, null));
    }

    [Fact]
    public void Measurements_Invariants_Are_Enforced()
    {
        var measurements = new ServiceOrderMeasurements(32.0m, 32.5m, 64.5m, 20.0m, 20.0m, 30.0m);
        Assert.Equal(32.0m, measurements.DnpRight);

        Assert.Throws<ArgumentException>(() => new ServiceOrderMeasurements(-1.0m, null, null, null, null, null));
    }

    [Fact]
    public void TransitionPolicies_Are_Enforced()
    {
        Assert.True(_policy.CanTransition(ServiceOrderStatus.DRAFT, ServiceOrderStatus.AWAITING_FRAME));
        Assert.True(_policy.CanTransition(ServiceOrderStatus.IN_INSPECTION, ServiceOrderStatus.REMAKE));
        Assert.False(_policy.CanTransition(ServiceOrderStatus.DRAFT, ServiceOrderStatus.DELIVERED));
        Assert.False(_policy.CanTransition(ServiceOrderStatus.DELIVERED, ServiceOrderStatus.CANCELED));
    }

    [Fact]
    public void Prescription_Freeze_Rule_Is_Enforced()
    {
        var rxSnapshot = new OpticalPrescriptionSnapshot(
            null, null, null, null, null, null,
            new OpticalEyePrescription(0, 0, null, 0),
            new OpticalEyePrescription(0, 0, null, 0)
        );
        var os = new OpticalServiceOrder(
            Guid.NewGuid(), Guid.NewGuid(), "OS-001", Guid.NewGuid(), Guid.NewGuid(), null,
            rxSnapshot,
            new ServiceOrderMeasurements(null, null, null, null, null, null),
            new ServiceOrderFrame(FrameSource.EXTERNAL, null, null, null, null, null, null, null, null, null, null, null, null, null, null),
            new ServiceOrderLabTracking(null, null, null, null, null)
        );

        // Allowed in DRAFT
        os.UpdatePrescription(rxSnapshot);

        // Transition to READY_FOR_LAB
        os.TransitionTo(ServiceOrderStatus.READY_FOR_LAB, _policy);

        // Frozen in READY_FOR_LAB
        Assert.Throws<InvalidOperationException>(() => os.UpdatePrescription(rxSnapshot));
    }

    [Fact]
    public void BinocularPd_Is_Derived_Correctly()
    {
        var measurements = new ServiceOrderMeasurements(32.0m, 33.0m, 65.0m, 20.0m, 20.0m, 30.0m);
        Assert.Equal(65.0m, measurements.CalculatedBinocularPd);
        Assert.Equal(65.0m, measurements.PrescriptionBinocularPd);

        var measurementsNoBinocular = new ServiceOrderMeasurements(31.5m, 32.5m, null, null, null, null);
        Assert.Equal(64.0m, measurementsNoBinocular.CalculatedBinocularPd);
    }

    [Fact]
    public void Counter_OS_Creation_Guarantees_Financial_Isolation()
    {
        var rxSnapshot = new OpticalPrescriptionSnapshot(null, null, null, null, null, null, new OpticalEyePrescription(0, 0, null, 0), new OpticalEyePrescription(0, 0, null, 0));
        var os = new OpticalServiceOrder(
            Guid.NewGuid(), Guid.NewGuid(), "OS-COUNTER-001", Guid.NewGuid(), Guid.NewGuid(), null,
            rxSnapshot,
            new ServiceOrderMeasurements(null, null, null, null, null, null),
            new ServiceOrderFrame(FrameSource.EXTERNAL, null, null, null, null, null, null, null, null, null, null, null, null, null, null),
            new ServiceOrderLabTracking(null, null, null, null, null)
        );

        // A OS recém criada do Balcão DEVE nascer sem SaleId
        Assert.Null(os.SaleId);
        Assert.Equal(ServiceOrderStatus.DRAFT, os.Status);
        Assert.False(os.CommercialFrozenAt.HasValue);
    }

    [Fact]
    public void Frozen_Commercial_Snapshot_Prevents_Uncontrolled_Edits()
    {
        var rxSnapshot = new OpticalPrescriptionSnapshot(null, null, null, null, null, null, new OpticalEyePrescription(0, 0, null, 0), new OpticalEyePrescription(0, 0, null, 0));
        var os = new OpticalServiceOrder(
            Guid.NewGuid(), Guid.NewGuid(), "OS-FREEZE-001", Guid.NewGuid(), Guid.NewGuid(), null,
            rxSnapshot,
            new ServiceOrderMeasurements(null, null, null, null, null, null),
            new ServiceOrderFrame(FrameSource.EXTERNAL, null, null, null, null, null, null, null, null, null, null, null, null, null, null),
            new ServiceOrderLabTracking(null, null, null, null, null)
        );

        os.UpdateCommercialSnapshot(1000m, 100m, 900m);
        os.FreezeCommercial(DateTimeOffset.UtcNow);

        Assert.Throws<InvalidOperationException>(() => os.UpdateCommercialSnapshot(1200m, 100m, 1100m));
    }
}
