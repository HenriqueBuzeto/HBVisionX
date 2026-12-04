namespace OticaSaas.Domain.Constants;

public static class ConditionalConstants
{
    // Estados Operacionais da Condicional
    public const string StatusDraft = "DRAFT";
    public const string StatusPendingApproval = "PENDING_APPROVAL";
    public const string StatusReadyForDispatch = "READY_FOR_DISPATCH";
    public const string StatusOutWithCustomer = "OUT_WITH_CUSTOMER";
    public const string StatusPartiallyReturned = "PARTIALLY_RETURNED";
    public const string StatusPartiallyConverted = "PARTIALLY_CONVERTED";
    public const string StatusAwaitingReturn = "AWAITING_RETURN";
    public const string StatusReturned = "RETURNED";
    public const string StatusConvertedToSale = "CONVERTED_TO_SALE";
    public const string StatusOverdue = "OVERDUE";
    public const string StatusCancelled = "CANCELLED";
    public const string StatusException = "EXCEPTION";

    // Enquadramento Fiscal
    public const string FiscalFrameworkDemonstration = "DEMONSTRATION"; // Remessa para Demonstração (Art. 319 RICMS/SP / Portaria SRE 41/2023)
    public const string FiscalFrameworkInternalDispensed = "INTERNAL_DISPENSED"; // Dispensado (operações locais rápidas sem circulação com NF)
    public const string FiscalFrameworkInterstateRequired = "INTERSTATE_REQUIRED"; // Interestadual (sempre com documento fiscal)

    // Status Fiscal
    public const string FiscalStatusNotRequired = "NOT_REQUIRED";
    public const string FiscalStatusAwaitingIssue = "AWAITING_ISSUE";
    public const string FiscalStatusAuthorized = "AUTHORIZED";
    public const string FiscalStatusRejected = "REJECTED";
    public const string FiscalStatusCancelled = "CANCELLED";
}
