using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DataMigrations.Sales.Mapping;
using OticaSaas.Application.DataMigrations.Sales.Resolution;
using OticaSaas.Application.DataMigrations.Sales.Validation;
using OticaSaas.Application.DataMigrations.Sales.Deduplication;
using OticaSaas.Application.DataMigrations.Sales.Reconciliation;

namespace OticaSaas.Application.DataMigrations.Sales.Orchestration;

public sealed class SalesAggregateMigrationService : ISalesAggregateMigrationService
{
    private readonly ISalesSourceDatasetBuilder _datasetBuilder;
    private readonly ISalesCanonicalMapper _mapper;
    private readonly ISalesReferenceResolver _resolver;
    private readonly ISalesMigrationValidator _validator;
    private readonly ISalesDeduplicationService _deduplication;
    private readonly ISalesReconciliationService _reconciliation;
    private readonly ISalesPromotionPlanHasher _hasher;

    public SalesAggregateMigrationService(
        ISalesSourceDatasetBuilder datasetBuilder,
        ISalesCanonicalMapper mapper,
        ISalesReferenceResolver resolver,
        ISalesMigrationValidator validator,
        ISalesDeduplicationService deduplication,
        ISalesReconciliationService reconciliation,
        ISalesPromotionPlanHasher hasher)
    {
        _datasetBuilder = datasetBuilder;
        _mapper = mapper;
        _resolver = resolver;
        _validator = validator;
        _deduplication = deduplication;
        _reconciliation = reconciliation;
        _hasher = hasher;
    }

    public async Task<DryRunSummary> ExecuteDryRunAsync(
        string connectionString,
        string tenantId,
        string branchId,
        string approvedBlueprintHash,
        CancellationToken cancellationToken)
    {
        var logs = new List<string>();
        int total = 0;
        int ready = 0;
        int historical = 0;
        int ignored = 0;
        int quarantined = 0;
        int conflict = 0;
        int manualReview = 0;
        int technicalFailures = 0;

        logs.Add($"[{DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm:ss}] Iniciando Dry Run de Vendas Módulo Físico...");

        try
        {
            // 1. Extract raw datasets
            var rawDatasets = await _datasetBuilder.BuildDatasetAsync(connectionString, cancellationToken);
            total = rawDatasets.Count;
            logs.Add($"Extraídos {total} agregados de venda brutos da base SQLite legada.");

            foreach (var raw in rawDatasets)
            {
                logs.Add($"\n--- Analisando Venda ID: {raw.Header.Id} (Número: {raw.Header.Numero}) ---");

                // 2. Map to canonical aggregate
                var canonical = _mapper.MapToCanonical(raw, tenantId, branchId);
                logs.Add($"Mapeado para CanonicalSaleAggregate. Status: {canonical.Sale.Status}");

                // 3. Resolve references
                var refs = await _resolver.ResolveReferencesAsync(canonical, tenantId, cancellationToken);
                var itemRefs = new List<(string? ProductId, string? VariantId, bool ProductResolved, bool VariantResolved)>();
                foreach (var item in canonical.Items)
                {
                    var resolvedItem = await _resolver.ResolveItemReferencesAsync(item, tenantId, cancellationToken);
                    itemRefs.Add(resolvedItem);
                }

                // 4. Check Deduplication
                var dedupResult = await _deduplication.CheckDeduplicationAsync(canonical, tenantId, branchId, cancellationToken);
                if (dedupResult.Action == "Skip")
                {
                    historical++;
                    logs.Add($"[Skip] Venda já importada anteriormente: {dedupResult.Message}");
                    continue;
                }
                else if (dedupResult.Action == "Conflict")
                {
                    conflict++;
                    logs.Add($"[Conflict] Conflito de número/documento detectado: {dedupResult.Message}");
                    continue;
                }
                else if (dedupResult.Action == "ManualReview")
                {
                    manualReview++;
                    logs.Add($"[ManualReview] Deduplicação suspeita encaminhada para revisão manual.");
                    continue;
                }

                // 5. Run math & finance reconciliation
                var recon = _reconciliation.ReconcileAggregate(canonical);
                logs.Add($"Reconciliação Matemática: {recon.MathematicalReconciled} | Financeira: {recon.FinancialReconciled}");

                // 6. Validate aggregate rules
                var report = _validator.ValidateAggregate(canonical, refs, itemRefs);
                logs.Add($"Validação Categoria: {report.Category}");

                switch (report.Category)
                {
                    case "ReadyForPromotion":
                        ready++;
                        break;
                    case "HistoricalOnly":
                        historical++;
                        break;
                    case "IgnoredWithJustification":
                        ignored++;
                        break;
                    case "Quarantined":
                        quarantined++;
                        break;
                    case "Conflict":
                        conflict++;
                        break;
                    case "ManualReview":
                        manualReview++;
                        break;
                    default:
                        manualReview++;
                        break;
                }

                if (!report.IsValid)
                {
                    foreach (var err in report.ErrorCodes)
                    {
                        logs.Add($"[Erro Validação] Código: {err}");
                    }
                    foreach (var det in report.Details)
                    {
                        logs.Add($"  - Detalhe: {det}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            technicalFailures++;
            logs.Add($"[ERRO TÉCNICO] Falha durante a execução do Dry Run: {ex.Message}");
        }

        string planHash = _hasher.GeneratePromotionPlanHash(approvedBlueprintHash);

        return new DryRunSummary(
            TotalSaleAggregates: total,
            ReadyForPromotion: ready,
            HistoricalOnly: historical,
            IgnoredWithJustification: ignored,
            Quarantined: quarantined,
            Conflict: conflict,
            ManualReview: manualReview,
            TechnicalFailureCount: technicalFailures,
            ReconciliationStatus: technicalFailures == 0 ? "Closed" : "Failed",
            SalesPromotionPlanHash: planHash,
            Logs: logs
        );
    }
}
