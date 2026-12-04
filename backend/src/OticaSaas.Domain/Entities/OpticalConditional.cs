using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

/// <summary>
/// Módulo Condicional Óptica (Fase 2)
/// Armações e óculos entregues a clientes para experimentação e prova com controle de devolução ou conversão em venda.
/// </summary>
public class OpticalConditional : AuditableEntity
{
    public string ConditionalNumber { get; set; } = string.Empty;

    public Guid BranchId { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid ResponsibleUserId { get; set; }

    public DateTimeOffset? DispatchedAt { get; set; }
    public DateTimeOffset DueDate { get; set; }
    public DateTimeOffset? FiscalDueDate { get; set; } // Prazo legal de suspensão (Art. 319 RICMS/SP - até 60 dias)

    public string Status { get; set; } = "DRAFT";
    public string FiscalFramework { get; set; } = "INTERNAL_DISPENSED";
    public string FiscalStatus { get; set; } = "NOT_REQUIRED";
    public Guid? FiscalDocumentId { get; set; }
    public string? FiscalDocumentKey { get; set; }

    public string? TermAcceptedHash { get; set; }
    public DateTimeOffset? TermAcceptedAt { get; set; }
    public string? Notes { get; set; }

    public long Version { get; set; } = 1;

    public Branch Branch { get; set; } = null!;
    public Warehouse Warehouse { get; set; } = null!;
    public Customer Customer { get; set; } = null!;
    public FiscalDocument? FiscalDocument { get; set; }

    public ICollection<OpticalConditionalItem> Items { get; set; } = new List<OpticalConditionalItem>();
    public ICollection<OpticalConditionalEvent> Events { get; set; } = new List<OpticalConditionalEvent>();
}
