using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums.OS;
using OticaSaas.Domain.Services.OS;

namespace OticaSaas.Api.Tests.Domain.OS;

public class OpticalServiceOrderGateTests
{
    private readonly IOpticalServiceOrderTransitionPolicy _policy = new OpticalServiceOrderTransitionPolicy();

    // 3 — STATE MACHINE PRECISA DE TESTE CARTESIANO REAL
    [Fact]
    public void StateMachine_Cartesian_Test()
    {
        var allStatuses = Enum.GetValues<ServiceOrderStatus>();
        var allowedTransitions = new HashSet<(ServiceOrderStatus From, ServiceOrderStatus To)>
        {
            (ServiceOrderStatus.DRAFT, ServiceOrderStatus.AWAITING_FRAME),
            (ServiceOrderStatus.DRAFT, ServiceOrderStatus.READY_FOR_LAB),
            (ServiceOrderStatus.DRAFT, ServiceOrderStatus.CANCELED),
            
            (ServiceOrderStatus.AWAITING_FRAME, ServiceOrderStatus.READY_FOR_LAB),
            (ServiceOrderStatus.AWAITING_FRAME, ServiceOrderStatus.ON_HOLD),
            (ServiceOrderStatus.AWAITING_FRAME, ServiceOrderStatus.CANCELED),
            
            (ServiceOrderStatus.READY_FOR_LAB, ServiceOrderStatus.SENT_TO_LAB),
            (ServiceOrderStatus.READY_FOR_LAB, ServiceOrderStatus.ON_HOLD),
            (ServiceOrderStatus.READY_FOR_LAB, ServiceOrderStatus.CANCELED),
            
            (ServiceOrderStatus.SENT_TO_LAB, ServiceOrderStatus.RECEIVED_FROM_LAB),
            (ServiceOrderStatus.SENT_TO_LAB, ServiceOrderStatus.ON_HOLD),
            (ServiceOrderStatus.SENT_TO_LAB, ServiceOrderStatus.CANCELED),
            
            (ServiceOrderStatus.RECEIVED_FROM_LAB, ServiceOrderStatus.IN_INSPECTION),
            (ServiceOrderStatus.RECEIVED_FROM_LAB, ServiceOrderStatus.ON_HOLD),
            (ServiceOrderStatus.RECEIVED_FROM_LAB, ServiceOrderStatus.CANCELED),
            
            (ServiceOrderStatus.IN_INSPECTION, ServiceOrderStatus.READY_FOR_DELIVERY),
            (ServiceOrderStatus.IN_INSPECTION, ServiceOrderStatus.REMAKE),
            (ServiceOrderStatus.IN_INSPECTION, ServiceOrderStatus.ON_HOLD),
            (ServiceOrderStatus.IN_INSPECTION, ServiceOrderStatus.CANCELED),
            
            (ServiceOrderStatus.REMAKE, ServiceOrderStatus.READY_FOR_LAB),
            (ServiceOrderStatus.REMAKE, ServiceOrderStatus.SENT_TO_LAB),
            (ServiceOrderStatus.REMAKE, ServiceOrderStatus.ON_HOLD),
            (ServiceOrderStatus.REMAKE, ServiceOrderStatus.CANCELED),
            
            (ServiceOrderStatus.READY_FOR_DELIVERY, ServiceOrderStatus.DELIVERED),
            (ServiceOrderStatus.READY_FOR_DELIVERY, ServiceOrderStatus.ON_HOLD),
            (ServiceOrderStatus.READY_FOR_DELIVERY, ServiceOrderStatus.CANCELED)
        };

        foreach (var from in allStatuses)
        {
            foreach (var to in allStatuses)
            {
                var isAllowedCanonical = allowedTransitions.Contains((from, to)) || from == to || from == ServiceOrderStatus.ON_HOLD;
                var isAllowedPolicy = _policy.CanTransition(from, to);
                
                Assert.Equal(isAllowedCanonical, isAllowedPolicy);
            }
        }
    }

    // 4 — TESTAR A MUTATION REAL, NÃO APENAS A POLICY
    [Fact]
    public void Transition_Mutations_Are_Enforced()
    {
        var os = CreateDummyOrder();
        var initialVersion = os.Version;
        
        // DRAFT -> DELIVERED (invalid)
        Assert.Throws<InvalidOperationException>(() => os.TransitionTo(ServiceOrderStatus.DELIVERED, _policy));
        Assert.Equal(ServiceOrderStatus.DRAFT, os.Status);
        Assert.Equal(initialVersion, os.Version); // Version unchanged
        Assert.Null(os.HoldPreviousStatus);

        // DELIVERED -> anything (invalid)
        os = CreateDummyOrder();
        SetInternalProperty(os, "Status", ServiceOrderStatus.DELIVERED);
        initialVersion = os.Version;
        
        Assert.Throws<InvalidOperationException>(() => os.TransitionTo(ServiceOrderStatus.CANCELED, _policy));
        Assert.Equal(ServiceOrderStatus.DELIVERED, os.Status);
        Assert.Equal(initialVersion, os.Version);
        
        // CANCELED -> anything (invalid)
        os = CreateDummyOrder();
        SetInternalProperty(os, "Status", ServiceOrderStatus.CANCELED);
        initialVersion = os.Version;
        
        Assert.Throws<InvalidOperationException>(() => os.TransitionTo(ServiceOrderStatus.DRAFT, _policy));
        Assert.Equal(ServiceOrderStatus.CANCELED, os.Status);
        Assert.Equal(initialVersion, os.Version);
    }

    // 5 — ON_HOLD TESTS
    [Fact]
    public void On_Hold_Behavior_Is_Enforced()
    {
        var os = CreateDummyOrder();
        
        // Allowed state -> ON_HOLD
        os.TransitionTo(ServiceOrderStatus.READY_FOR_LAB, _policy);
        os.TransitionTo(ServiceOrderStatus.SENT_TO_LAB, _policy);
        
        var initialVersion = os.Version;
        
        os.TransitionTo(ServiceOrderStatus.ON_HOLD, _policy);
        Assert.Equal(ServiceOrderStatus.ON_HOLD, os.Status);
        Assert.Equal(ServiceOrderStatus.SENT_TO_LAB, os.HoldPreviousStatus);
        Assert.Equal(initialVersion + 1, os.Version);
        
        // ON_HOLD -> previous status (PASS)
        initialVersion = os.Version;
        os.TransitionTo(ServiceOrderStatus.SENT_TO_LAB, _policy);
        Assert.Equal(ServiceOrderStatus.SENT_TO_LAB, os.Status);
        Assert.Null(os.HoldPreviousStatus);
        Assert.Equal(initialVersion + 1, os.Version);
        
        // ON_HOLD -> CANCELED (PASS)
        os.TransitionTo(ServiceOrderStatus.ON_HOLD, _policy);
        os.TransitionTo(ServiceOrderStatus.CANCELED, _policy);
        Assert.Equal(ServiceOrderStatus.CANCELED, os.Status);
        
        // ON_HOLD -> random different status (FAIL)
        var os2 = CreateDummyOrder();
        os2.TransitionTo(ServiceOrderStatus.READY_FOR_LAB, _policy);
        os2.TransitionTo(ServiceOrderStatus.SENT_TO_LAB, _policy);
        os2.TransitionTo(ServiceOrderStatus.ON_HOLD, _policy);
        
        Assert.Throws<InvalidOperationException>(() => os2.TransitionTo(ServiceOrderStatus.DELIVERED, _policy));
    }

    // 10 — INSPECTION OPTICAL INVARIANTS
    [Fact]
    public void Inspection_Optical_Invariants()
    {
        // Quarter step (pass)
        new InspectedEyeValues(-0.25m, -0.50m, 90, 0.75m);
        
        // Cylinder positive (reject)
        Assert.Throws<ArgumentException>(() => new InspectedEyeValues(0, 0.50m, 90, 0));
        
        // Invalid axis (reject)
        Assert.Throws<ArgumentException>(() => new InspectedEyeValues(0, -0.50m, 181, 0));
        Assert.Throws<ArgumentException>(() => new InspectedEyeValues(0, -0.50m, -1, 0));
        
        // Cylinder != 0 without valid axis (reject)
        Assert.Throws<ArgumentException>(() => new InspectedEyeValues(0, -0.50m, null, 0));
        
        // Negative addition (reject)
        Assert.Throws<ArgumentException>(() => new InspectedEyeValues(0, 0, null, -1.00m));
        
        // Non quarter step (reject)
        Assert.Throws<ArgumentException>(() => new InspectedEyeValues(-0.33m, 0, null, 0));
    }

    // 14 — FRAME TEST
    [Fact]
    public void Frame_Measurements_Reject_Negative_Or_Zero()
    {
        Assert.Throws<ArgumentException>(() => new ServiceOrderFrame(FrameSource.EXTERNAL, null, null, null, null, null, null, null, null, null, 0m, 1m, 1m, 1m, 1m));
        Assert.Throws<ArgumentException>(() => new ServiceOrderFrame(FrameSource.EXTERNAL, null, null, null, null, null, null, null, null, null, 1m, -1m, 1m, 1m, 1m));
        Assert.Throws<ArgumentException>(() => new ServiceOrderFrame(FrameSource.EXTERNAL, null, null, null, null, null, null, null, null, null, 1m, 1m, 0m, 1m, 1m));
        Assert.Throws<ArgumentException>(() => new ServiceOrderFrame(FrameSource.EXTERNAL, null, null, null, null, null, null, null, null, null, 1m, 1m, 1m, -5m, 1m));
        Assert.Throws<ArgumentException>(() => new ServiceOrderFrame(FrameSource.EXTERNAL, null, null, null, null, null, null, null, null, null, 1m, 1m, 1m, 1m, 0m));
        
        // Snapshots allowed
        var frame = new ServiceOrderFrame(FrameSource.CATALOG, Guid.NewGuid(), null, "Ray-Ban", "RB3025", "Ref1", "SKU1", "Gold", "Metal", "Aviator", 58, 48, 14, 59, 135);
        Assert.Equal("Ray-Ban", frame.Brand);
        Assert.Equal(135m, frame.TempleLength);
    }

    // 15 — LAB TRACKING
    [Fact]
    public void Lab_Tracking_Timeline_Rejects_Invalid_Dates()
    {
        var sentAt = DateTimeOffset.UtcNow;
        var track = new ServiceOrderLabTracking(Guid.NewGuid(), "EXT-123", sentAt, null, null);
        
        // ExpectedAt < SentAt -> reject
        Assert.Throws<ArgumentException>(() => track.Update(null, null, sentAt, sentAt.AddDays(-1), null));
        
        // ReturnedAt < SentAt -> reject
        Assert.Throws<ArgumentException>(() => track.Update(null, null, sentAt, null, sentAt.AddDays(-1)));
        
        // Valid timeline -> pass
        track.Update(null, null, sentAt, sentAt.AddDays(2), sentAt.AddDays(3));
        Assert.Equal(sentAt.AddDays(3), track.ReturnedAt);
    }

    private OpticalServiceOrder CreateDummyOrder()
    {
        var rxSnapshot = new OpticalPrescriptionSnapshot(
            null, null, null, null, null, null,
            new OpticalEyePrescription(0, 0, null, 0),
            new OpticalEyePrescription(0, 0, null, 0)
        );
        var rx = rxSnapshot;
        var measurements = new ServiceOrderMeasurements(null, null, null, null, null, null);
        var frame = new ServiceOrderFrame(FrameSource.EXTERNAL, null, null, null, null, null, null, null, null, null, null, null, null, null, null);
        var tracking = new ServiceOrderLabTracking(null, null, null, null, null);

        return new OpticalServiceOrder(
            Guid.NewGuid(), Guid.NewGuid(), "OS-001", Guid.NewGuid(), Guid.NewGuid(), null,
            rx, measurements, frame, tracking
        );
    }
    
    private void SetInternalProperty(object obj, string propertyName, object value)
    {
        obj.GetType().GetProperty(propertyName)?.SetValue(obj, value);
    }
}
