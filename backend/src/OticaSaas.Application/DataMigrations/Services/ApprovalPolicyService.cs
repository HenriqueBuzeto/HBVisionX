using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DataMigrations.Abstractions;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Services;

public sealed class ApprovalPolicyService : IApprovalPolicyService
{
    private readonly AppDbContext _dbContext;

    private static readonly HashSet<string> CriticalEntities = new(StringComparer.OrdinalIgnoreCase)
    {
        "customers",
        "sales",
        "financial_payables",
        "financial_receivables",
        "commissions",
        "tenant_financial_ledgers",
        "subscription_invoices"
    };

    public ApprovalPolicyService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ApprovalRequirementResult> AssessApprovalRequirementsAsync(Guid jobId, CancellationToken cancellationToken)
    {
        var mappings = await _dbContext.MigrationTableMappings
            .AsNoTracking()
            .Where(m => m.MigrationJobId == jobId)
            .ToListAsync(cancellationToken);

        if (mappings.Count == 0)
        {
            return new ApprovalRequirementResult(false, 0, "Nenhum mapeamento registrado para aprovação.");
        }

        bool hasCriticalEntity = false;
        bool hasVeryLowConfidence = false;
        bool hasManualOverride = false;

        foreach (var mapping in mappings)
        {
            if (CriticalEntities.Contains(mapping.TargetTableName))
            {
                hasCriticalEntity = true;
            }

            if (mapping.Confidence < 0.40)
            {
                hasVeryLowConfidence = true;
            }

            if (mapping.Status == "validated" && mapping.Confidence < 0.75)
            {
                hasManualOverride = true;
            }
        }

        if (hasCriticalEntity || hasVeryLowConfidence)
        {
            return new ApprovalRequirementResult(
                RequiresApproval: true,
                RequiredApprovalsCount: 2,
                Reason: "Entidade fiscal/financeira ou mapeamento com confiança inferior a 40% exige dupla aprovação."
            );
        }

        if (hasManualOverride)
        {
            return new ApprovalRequirementResult(
                RequiresApproval: true,
                RequiredApprovalsCount: 1,
                Reason: "Mapeamento com override manual exige aprovação única de supervisor."
            );
        }

        return new ApprovalRequirementResult(
            RequiresApproval: true,
            RequiredApprovalsCount: 1,
            Reason: "Mapeamentos padrão exigem aprovação de supervisor para liberação do job."
        );
    }
}
