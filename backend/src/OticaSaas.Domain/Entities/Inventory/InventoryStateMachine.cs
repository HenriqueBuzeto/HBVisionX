using System;

namespace OticaSaas.Domain.Entities.Inventory;

public static class InventoryStateMachine
{
    public const string StatusDraft = "DRAFT";
    public const string StatusPlanned = "PLANNED";
    public const string StatusCounting = "COUNTING";
    public const string StatusRecountRequired = "RECOUNT_REQUIRED";
    public const string StatusReview = "REVIEW";
    public const string StatusApproved = "APPROVED";
    public const string StatusPosted = "POSTED";
    public const string StatusCanceled = "CANCELED";
    public const string StatusRejected = "REJECTED";

    public static void EnsureCanStart(string currentStatus)
    {
        if (currentStatus != StatusDraft && currentStatus != StatusPlanned)
            throw new Exception($"Cannot start inventory from status '{currentStatus}'. Expected {StatusDraft} or {StatusPlanned}.");
    }

    public static void EnsureCanSubmitCount(string currentStatus)
    {
        if (currentStatus != StatusCounting && currentStatus != StatusRecountRequired)
            throw new Exception($"Cannot submit count from status '{currentStatus}'. Expected {StatusCounting} or {StatusRecountRequired}.");
    }

    public static void EnsureCanReview(string currentStatus)
    {
        if (currentStatus != StatusCounting && currentStatus != StatusRecountRequired)
            throw new Exception($"Cannot move to review from status '{currentStatus}'. Expected {StatusCounting} or {StatusRecountRequired}.");
    }

    public static void EnsureCanApprove(string currentStatus)
    {
        if (currentStatus != StatusReview)
            throw new Exception($"Cannot approve inventory from status '{currentStatus}'. Expected {StatusReview}.");
    }

    public static void EnsureCanPost(string currentStatus)
    {
        if (currentStatus != StatusApproved)
            throw new Exception($"Cannot post inventory from status '{currentStatus}'. Expected {StatusApproved}.");
    }

    public static void EnsureCanCancel(string currentStatus)
    {
        if (currentStatus == StatusPosted || currentStatus == StatusCanceled || currentStatus == StatusRejected)
            throw new Exception($"Cannot cancel inventory from terminal status '{currentStatus}'.");
    }
}
