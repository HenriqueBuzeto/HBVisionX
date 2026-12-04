namespace OticaSaas.Domain.Constants;

public static class StockAlertConstants
{
    // Categorias de Alerta
    public const string CategoryStock = "STOCK";
    public const string CategoryTransfer = "TRANSFER";
    public const string CategoryConditional = "CONDITIONAL";
    public const string CategoryConsignment = "CONSIGNMENT";
    public const string CategoryInventory = "INVENTORY";
    public const string CategoryIntegrity = "INTEGRITY";

    // Severidades Oficiais
    public const string SeverityCritical = "CRITICAL";
    public const string SeverityHigh = "HIGH";
    public const string SeverityMedium = "MEDIUM";
    public const string SeverityLow = "LOW";

    // Status Operacionais
    public const string StatusOpen = "OPEN";
    public const string StatusAcknowledged = "ACKNOWLEDGED";
    public const string StatusInProgress = "IN_PROGRESS";
    public const string StatusResolved = "RESOLVED";
    public const string StatusReopened = "REOPENED";

    // Tipos de Alerta - Estoque
    public const string TypeStockBelowMinimum = "STOCK_BELOW_MINIMUM";
    public const string TypeStockout = "STOCKOUT";
    public const string TypeStockExcess = "STOCK_EXCESS";
    public const string TypeStockDeadOrSlow = "STOCK_DEAD_OR_SLOW";
    public const string TypeStockNegative = "STOCK_NEGATIVE";
    public const string TypeStockLedgerDiscrepancy = "STOCK_LEDGER_DISCREPANCY";

    // Tipos de Alerta - Transferência
    public const string TypeTransferOverdue = "TRANSFER_OVERDUE";
    public const string TypeTransferPendingReceipt = "TRANSFER_PENDING_RECEIPT";
    public const string TypeTransferDiscrepancy = "TRANSFER_DISCREPANCY";
    public const string TypeTransferInTransitTooLong = "TRANSFER_IN_TRANSIT_TOO_LONG";

    // Tipos de Alerta - Condicional
    public const string TypeConditionalOverdue = "CONDITIONAL_OVERDUE";
    public const string TypeConditionalPendingReturn = "CONDITIONAL_PENDING_RETURN";
    public const string TypeConditionalFiscalCritical = "CONDITIONAL_FISCAL_CRITICAL";

    // Tipos de Alerta - Consignação
    public const string TypeConsignmentExpiring = "CONSIGNMENT_EXPIRING";
    public const string TypeConsignmentPendingReturn = "CONSIGNMENT_PENDING_RETURN";
    public const string TypeConsignmentSettlementPending = "CONSIGNMENT_SETTLEMENT_PENDING";
    public const string TypeConsignmentFiscalPending = "CONSIGNMENT_FISCAL_PENDING";
    public const string TypeConsignmentCustodyDiscrepancy = "CONSIGNMENT_CUSTODY_DISCREPANCY";

    // Tipos de Alerta - Inventário
    public const string TypeInventoryCountOverdue = "INVENTORY_COUNT_OVERDUE";
    public const string TypeInventoryDiscrepancyPending = "INVENTORY_DISCREPANCY_PENDING";
    public const string TypeInventoryRecountNeeded = "INVENTORY_RECOUNT_NEEDED";
    public const string TypeInventoryApprovalPending = "INVENTORY_APPROVAL_PENDING";
}
