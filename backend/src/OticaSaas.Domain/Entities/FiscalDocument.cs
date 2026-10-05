using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

public sealed class FiscalDocument : AuditableEntity
{
    public Guid BranchId { get; set; }

    public Guid? SaleId { get; set; }
    public Guid? PurchaseInvoiceId { get; set; }

    public string Model { get; set; } = "65";
    public string OperationType { get; set; } = "sale";
    public string Environment { get; set; } = "homologation";

    public string Status { get; set; } = "draft";

    public string? AccessKey { get; set; }
    public int? Number { get; set; }
    public int? Series { get; set; }

    public string? Protocol { get; set; }
    public string? ReceiptNumber { get; set; }
    public string? IdempotencyKey { get; set; }

    public string? SefazStatusCode { get; set; }
    public string? SefazMessage { get; set; }

    public string? XmlContent { get; set; }
    public byte[]? DanfeContent { get; set; }
    public string? ProviderName { get; set; }
    public string? LastError { get; set; }
    public string? CancellationReason { get; set; }

    public DateTimeOffset? IssuedAt { get; set; }
    public DateTimeOffset? AuthorizedAt { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }

    public string? Reason { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public int TransmissionAttempts { get; set; }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public DateTimeOffset? LastTransmissionAttemptAt { get; set; }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public DateTimeOffset? NextRetryAt { get; set; }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public int MaxRetries { get; set; }

    public Branch? Branch { get; set; }

    public ICollection<FiscalDocumentItem> Items { get; set; } = new List<FiscalDocumentItem>();
    public ICollection<FiscalEvent> Events { get; set; } = [];
    public ICollection<FiscalFile> Files { get; set; } = new List<FiscalFile>();

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public Guid? AuthorizedById { get; set; }
}
