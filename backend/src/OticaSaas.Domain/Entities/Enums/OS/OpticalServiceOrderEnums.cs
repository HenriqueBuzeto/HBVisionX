namespace OticaSaas.Domain.Entities.Enums.OS;

public enum ServiceOrderStatus
{
    DRAFT,
    AWAITING_FRAME,
    READY_FOR_LAB,
    SENT_TO_LAB,
    IN_PRODUCTION,
    RECEIVED_FROM_LAB,
    IN_INSPECTION,
    READY_FOR_DELIVERY,
    DELIVERED,
    ON_HOLD,
    REMAKE,
    CANCELED
}

public enum FrameSource
{
    CATALOG,
    CUSTOMER_OWNED,
    EXTERNAL
}

public enum LensEye
{
    RIGHT,
    LEFT
}

public enum PrismHorizontalBase
{
    IN,
    OUT
}

public enum PrismVerticalBase
{
    UP,
    DOWN
}

public enum InspectionOutcome
{
    APPROVED,
    ISSUE_FOUND,
    REMAKE_REQUIRED
}

public enum RemakeResponsibleParty
{
    LAB,
    CLINIC,
    CUSTOMER,
    STORE
}

public enum ServiceOrderEventType
{
    CREATE,
    EDIT,
    STATUS_CHANGE,
    PRESCRIPTION_CHANGE,
    LAB_EVENT,
    INSPECTION,
    REMAKE,
    DELIVERY,
    CANCELED,
    UPDATED
}
