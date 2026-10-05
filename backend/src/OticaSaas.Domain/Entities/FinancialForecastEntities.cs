using System;
using System.Collections.Generic;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Domain.Entities;

/// <summary>
/// Cenário Lógico de Forecast (Forecast Scenario).
/// Agrupa versões/revisões imutáveis por Tenant, Filial (null = Corporativo Consolidado) e Exercício.
/// </summary>
public class FinancialForecastScenario
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    
    /// <summary>
    /// Filial do cenário. Se null, representa o Cenário Corporativo Consolidado do Tenant.
    /// </summary>
    public Guid? BranchId { get; set; }
    
    public int FiscalYear { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    
    public ScenarioType ScenarioType { get; set; } = ScenarioType.BASE;
    public ForecastHorizonMode HorizonMode { get; set; } = ForecastHorizonMode.FISCAL_YEAR;
    
    public DateOnly HorizonStart { get; set; }
    public DateOnly HorizonEnd { get; set; }

    /// <summary>
    /// Token para Optimistic Concurrency Control (OCC).
    /// </summary>
    public byte[] Version { get; set; } = Array.Empty<byte>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Navigation Properties
    public ICollection<FinancialForecastRevision> Revisions { get; set; } = new List<FinancialForecastRevision>();
}

/// <summary>
/// Revisão Operacional Imutável do Cenário de Forecast.
/// Contém o Snapshot Congelado da Baseline e os Drivers e Projeções vinculados.
/// </summary>
public class FinancialForecastRevision
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid ScenarioId { get; set; }

    public int RevisionNumber { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? ChangeReason { get; set; }
    public ForecastStatus Status { get; set; } = ForecastStatus.DRAFT;
    public bool IsActive { get; set; } = false;

    // --- Congelamento Auditável de Baseline (Snapshot Hash) ---
    public Guid? BaselineBudgetRevisionId { get; set; }
    public DateTimeOffset BaselineCutoffAt { get; set; } = DateTimeOffset.UtcNow;
    public string BaselineDataHash { get; set; } = string.Empty;
    public DateTimeOffset GeneratedAt { get; set; } = DateTimeOffset.UtcNow;

    // Token para Optimistic Concurrency Control (OCC)
    public byte[] Version { get; set; } = Array.Empty<byte>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTimeOffset? ApprovedAt { get; set; }
    public string? ApprovedByUserId { get; set; }

    // Navigation Properties
    public FinancialForecastScenario? Scenario { get; set; }
    public ICollection<ForecastDriverParameter> Drivers { get; set; } = new List<ForecastDriverParameter>();
    public ICollection<ForecastProjectedLine> ProjectedLines { get; set; } = new List<ForecastProjectedLine>();
}

/// <summary>
/// Parâmetro de Driver de Sensibilidade por Revisão de Forecast.
/// </summary>
public class ForecastDriverParameter
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid RevisionId { get; set; }

    public ForecastDriverType DriverType { get; set; }
    public DriverValueMode ValueMode { get; set; }

    public decimal NumericValue { get; set; }
    public string? Description { get; set; }

    // Navigation
    public FinancialForecastRevision? Revision { get; set; }
}

/// <summary>
/// Linha de Projeção Gerada pela Revisão de Forecast.
/// Contém apuração segregada de DRE Projetada e Caixa Projetado.
/// </summary>
public class ForecastProjectedLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid RevisionId { get; set; }

    public int Month { get; set; }
    public Guid? AccountId { get; set; }
    public Guid? CostCenterId { get; set; }

    // DRE Projetada (Econômico / Competência)
    public decimal ProjectedAccruedGrossRevenue { get; set; }
    public decimal ProjectedAccruedOperatingExpenses { get; set; }
    public decimal ProjectedAccruedNetProfit { get; set; }

    // Caixa Projetado (Financeiro / Tesouraria)
    public decimal ProjectedCashInflow { get; set; }
    public decimal ProjectedCashOutflow { get; set; }
    public decimal ProjectedNetCashBalance { get; set; }
    public decimal ProjectedCashShortfall { get; set; } // Insuficiência de Caixa (se < 0)

    // Navigation
    public FinancialForecastRevision? Revision { get; set; }
}
