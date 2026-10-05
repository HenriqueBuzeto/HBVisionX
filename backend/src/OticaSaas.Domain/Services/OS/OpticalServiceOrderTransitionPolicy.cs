using System.Collections.Generic;
using OticaSaas.Domain.Entities.Enums.OS;

namespace OticaSaas.Domain.Services.OS;

public interface IOpticalServiceOrderTransitionPolicy
{
    bool CanTransition(ServiceOrderStatus current, ServiceOrderStatus next);
    IEnumerable<ServiceOrderStatus> GetAvailableTransitions(ServiceOrderStatus current, ServiceOrderStatus? previousHoldStatus = null);
}

public class OpticalServiceOrderTransitionPolicy : IOpticalServiceOrderTransitionPolicy
{
    private static readonly Dictionary<ServiceOrderStatus, HashSet<ServiceOrderStatus>> AllowedTransitions = new()
    {
        { ServiceOrderStatus.DRAFT, new HashSet<ServiceOrderStatus> { ServiceOrderStatus.AWAITING_FRAME, ServiceOrderStatus.READY_FOR_LAB, ServiceOrderStatus.CANCELED } },
        { ServiceOrderStatus.AWAITING_FRAME, new HashSet<ServiceOrderStatus> { ServiceOrderStatus.READY_FOR_LAB, ServiceOrderStatus.ON_HOLD, ServiceOrderStatus.CANCELED } },
        { ServiceOrderStatus.READY_FOR_LAB, new HashSet<ServiceOrderStatus> { ServiceOrderStatus.SENT_TO_LAB, ServiceOrderStatus.ON_HOLD, ServiceOrderStatus.CANCELED } },
        { ServiceOrderStatus.SENT_TO_LAB, new HashSet<ServiceOrderStatus> { ServiceOrderStatus.RECEIVED_FROM_LAB, ServiceOrderStatus.ON_HOLD, ServiceOrderStatus.CANCELED } },
        { ServiceOrderStatus.RECEIVED_FROM_LAB, new HashSet<ServiceOrderStatus> { ServiceOrderStatus.IN_INSPECTION, ServiceOrderStatus.ON_HOLD, ServiceOrderStatus.CANCELED } },
        { ServiceOrderStatus.IN_INSPECTION, new HashSet<ServiceOrderStatus> { ServiceOrderStatus.READY_FOR_DELIVERY, ServiceOrderStatus.REMAKE, ServiceOrderStatus.ON_HOLD, ServiceOrderStatus.CANCELED } },
        { ServiceOrderStatus.REMAKE, new HashSet<ServiceOrderStatus> { ServiceOrderStatus.READY_FOR_LAB, ServiceOrderStatus.SENT_TO_LAB, ServiceOrderStatus.ON_HOLD, ServiceOrderStatus.CANCELED } },
        { ServiceOrderStatus.READY_FOR_DELIVERY, new HashSet<ServiceOrderStatus> { ServiceOrderStatus.DELIVERED, ServiceOrderStatus.ON_HOLD, ServiceOrderStatus.CANCELED } },
        // ON_HOLD transitions are handled dynamically based on HoldPreviousStatus in the Entity
        { ServiceOrderStatus.DELIVERED, new HashSet<ServiceOrderStatus>() }, // Terminal
        { ServiceOrderStatus.CANCELED, new HashSet<ServiceOrderStatus>() } // Terminal
    };

    public bool CanTransition(ServiceOrderStatus current, ServiceOrderStatus next)
    {
        if (current == next) return true; // Idempotent

        if (current == ServiceOrderStatus.ON_HOLD)
        {
            // The entity logic guarantees it can only return to its previous state or be canceled.
            return true; 
        }

        return AllowedTransitions.TryGetValue(current, out var allowedNextStates) && allowedNextStates.Contains(next);
    }

    public IEnumerable<ServiceOrderStatus> GetAvailableTransitions(ServiceOrderStatus current, ServiceOrderStatus? previousHoldStatus = null)
    {
        if (current == ServiceOrderStatus.ON_HOLD)
        {
            if (previousHoldStatus.HasValue)
                yield return previousHoldStatus.Value;
            yield return ServiceOrderStatus.CANCELED;
            yield break;
        }

        if (AllowedTransitions.TryGetValue(current, out var allowedNextStates))
        {
            foreach (var state in allowedNextStates)
            {
                yield return state;
            }
        }
    }
}
