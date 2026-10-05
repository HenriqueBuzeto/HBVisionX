namespace OticaSaas.Domain.Constants;

public static class InventoryPermissions
{
    public const string View = "inventory.view";
    public const string ViewCost = "inventory.view.cost";
    
    public const string MovementsView = "inventory.movements.view";
    public const string MovementsExport = "inventory.movements.export";
    
    public const string AdjustmentView = "inventory.adjustment.view";
    public const string AdjustmentCreate = "inventory.adjustment.create";
    public const string AdjustmentApprove = "inventory.adjustment.approve";

    public const string ReservationView = "inventory.reservation.view";
    public const string ReservationCreate = "inventory.reservation.create";
    public const string ReservationRelease = "inventory.reservation.release";
    public const string ReservationConsume = "inventory.reservation.consume";

    public const string TransferView = "inventory.transfer.view";
    public const string TransferCreate = "inventory.transfer.create";
    public const string TransferDispatch = "inventory.transfer.dispatch";
    public const string TransferReceive = "inventory.transfer.receive";
    public const string TransferCancel = "inventory.transfer.cancel";
    
    // Sprint 03 - Inventory Counting & Audit
    public const string CountView = "inventory.count.view";
    public const string CountCreate = "inventory.count.create";
    public const string CountStart = "inventory.count.start";
    public const string CountExecute = "inventory.count.execute";
    public const string CountRecount = "inventory.count.recount";
    public const string CountReview = "inventory.count.review";
    public const string CountApprove = "inventory.count.approve";
    public const string CountPost = "inventory.count.post";
    public const string CountCancel = "inventory.count.cancel";

    public const string AuditView = "inventory.audit.view";
    public const string AuditTechnical = "inventory.audit.technical";

    public const string AlertsView = "inventory.alerts.view";
    public const string AlertsManage = "inventory.alerts.manage";
}
