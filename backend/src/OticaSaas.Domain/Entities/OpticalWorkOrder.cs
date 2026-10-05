using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

public class OpticalWorkOrder : AuditableEntity
{
    public Guid? SaleId { get; set; }
    public Guid? PrescriptionId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid? BranchId { get; set; }
    public string Status { get; set; } = "draft";
    public string? Notes { get; set; }

    // SLA properties
    public DateTimeOffset? SentToLabAt { get; set; }
    public DateTimeOffset? ReceivedFromLabAt { get; set; }
    public DateTime? PromisedDate { get; set; }
    public DateTime? ExpectedDeliveryDate { get; set; }
    public DateTimeOffset? ActualDeliveryDate { get; set; }
    public Guid? LaboratoryId { get; set; }

    // Production properties
    public Guid? AssembledProductId { get; set; }
    public DateTimeOffset? AssembledAt { get; set; }

    // Quality check properties
    public DateTimeOffset? QualityCheckedAt { get; set; }
    public Guid? QualityCheckedBy { get; set; }
    public string? QualityStatus { get; set; } // approved, rejected
    public string? QualityNotes { get; set; }

    // Delivery properties
    public DateTimeOffset? DeliveredAt { get; set; }
    public Guid? DeliveredBy { get; set; }
    public string? DeliveryRecipientName { get; set; }
    public string? DeliveryDocument { get; set; }
    public string? DeliveryNotes { get; set; }
    public string? CustomerSignatureUrl { get; set; }

    // Tracking properties
    public string TrackingCode { get; set; } = GenerateSecureTrackingCode();

    public static string GenerateSecureTrackingCode()
    {
        var year = DateTime.UtcNow.Year.ToString();
        var chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var randomBytes = new byte[8];
        using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create())
        {
            rng.GetBytes(randomBytes);
        }
        var randomPart = new char[8];
        for (int i = 0; i < 8; i++)
        {
            randomPart[i] = chars[randomBytes[i] % chars.Length];
        }
        return $"OR-{year}-{new string(randomPart)}";
    }

    public Customer? Customer { get; set; }
    public Branch? Branch { get; set; }
    public Prescription? Prescription { get; set; }
    public Sale? Sale { get; set; }
    public Laboratory? Laboratory { get; set; }
    public Product? AssembledProduct { get; set; }

    public ICollection<OpticalWorkOrderItem> Items { get; set; } = new List<OpticalWorkOrderItem>();

    public bool CanTransitionTo(string newStatus)
    {
        if (newStatus == "cancelled")
        {
            return Status switch
            {
                "assembled" => false,
                "quality_check" => false,
                "ready_for_delivery" => false,
                "delivered" => false,
                "cancelled" => false,
                _ => true
            };
        }

        return (Status, newStatus) switch
        {
            ("draft", "awaiting_approval") => true,
            ("awaiting_approval", "awaiting_lab") => true,
            ("awaiting_approval", "cancelled") => true,
            ("awaiting_approval", "awaiting_components") => true,

            ("awaiting_components", "awaiting_lab") => true,
            ("awaiting_components", "cancelled") => true,

            ("awaiting_lab", "sent_to_lab") => true,

            ("sent_to_lab", "in_production") => true,

            ("in_production", "received_from_lab") => true,

            ("received_from_lab", "ready_for_assembly") => true,

            ("ready_for_assembly", "assembled") => true,
            ("ready_for_assembly", "assembly_failed") => true,

            ("assembly_failed", "ready_for_assembly") => true,
            ("assembly_failed", "cancelled") => true,

            ("assembled", "quality_check") => true,

            ("quality_check", "ready_for_delivery") => true,
            ("quality_check", "ready_for_assembly") => true,

            ("ready_for_delivery", "delivered") => true,
            _ => false
        };
    }
}
