using System;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Domain.Services;

public class StockOperationClassificationService
{
    /// <summary>
    /// Classifica juridicamente e fiscalmente uma movimentação de estoque entre estabelecimentos e depósitos.
    /// Valida titularidade real, CNPJ alfanumérico e regras fiscais (LC 204/2023 e Convênio ICMS 109/2024).
    /// </summary>
    public StockOperationClassificationResult Classify(
        Guid tenantId,
        Branch originBranch,
        Warehouse originWarehouse,
        Branch destinationBranch,
        Warehouse destinationWarehouse,
        FiscalCompanySettings? originFiscal = null,
        FiscalCompanySettings? destinationFiscal = null)
    {
        // 1. Validação de fronteira Multi-Tenant (FAIL-CLOSED)
        if (originBranch.TenantId != tenantId || destinationBranch.TenantId != tenantId ||
            originWarehouse.TenantId != tenantId || destinationWarehouse.TenantId != tenantId)
        {
            return new StockOperationClassificationResult
            {
                IsAllowed = false,
                Classification = StockTransferConstants.ClassificationUnclassifiedBlocked,
                Description = "Bloqueio de segurança multi-tenant: estabelecimento ou depósito pertence a outro tenant.",
                BlockReason = "MULTI_TENANT_VIOLATION"
            };
        }

        // 2. Validação de status ativo
        if (originBranch.DeletedAt.HasValue || destinationBranch.DeletedAt.HasValue)
        {
            return new StockOperationClassificationResult
            {
                IsAllowed = false,
                Classification = StockTransferConstants.ClassificationUnclassifiedBlocked,
                Description = "Um dos estabelecimentos informados está inativo ou excluído.",
                BlockReason = "INACTIVE_BRANCH"
            };
        }

        if (!originWarehouse.IsActive || !destinationWarehouse.IsActive)
        {
            return new StockOperationClassificationResult
            {
                IsAllowed = false,
                Classification = StockTransferConstants.ClassificationUnclassifiedBlocked,
                Description = "Um dos depósitos informados está desativado.",
                BlockReason = "INACTIVE_WAREHOUSE"
            };
        }

        // 3. Validação de consistência de amarração de depósito ao estabelecimento
        if (originWarehouse.BranchId != originBranch.Id || destinationWarehouse.BranchId != destinationBranch.Id)
        {
            return new StockOperationClassificationResult
            {
                IsAllowed = false,
                Classification = StockTransferConstants.ClassificationUnclassifiedBlocked,
                Description = "Inconsistência cadastral: o depósito não pertence à filial selecionada.",
                BlockReason = "WAREHOUSE_BRANCH_MISMATCH"
            };
        }

        // 4. Cenário: mesma filial e mesmo depósito (operação nula)
        if (originBranch.Id == destinationBranch.Id && originWarehouse.Id == destinationWarehouse.Id)
        {
            return new StockOperationClassificationResult
            {
                IsAllowed = false,
                Classification = StockTransferConstants.ClassificationUnclassifiedBlocked,
                Description = "A origem e o destino são idênticos. Não há movimentação física necessária.",
                BlockReason = "IDENTICAL_ORIGIN_AND_DESTINATION"
            };
        }

        // 5. Cenário A: Mesmo Estabelecimento, depósitos distintos
        if (originBranch.Id == destinationBranch.Id)
        {
            return new StockOperationClassificationResult
            {
                IsAllowed = true,
                Classification = StockTransferConstants.ClassificationInternalWarehouse,
                Description = "Movimentação logística interna entre depósitos do mesmo estabelecimento.",
                RequiresFiscalDocument = false,
                RecommendedFiscalOperation = "DISPENSED_INTERNAL_TRANSFER",
                OriginCnpj = CnpjValidator.Normalize(originBranch.Cnpj),
                DestinationCnpj = CnpjValidator.Normalize(destinationBranch.Cnpj)
            };
        }

        // 6. Estabelecimentos distintos: Validar CNPJs e Titularidade Jurídica
        var rawOriginCnpj = originBranch.Cnpj ?? originFiscal?.Cnpj;
        var rawDestCnpj = destinationBranch.Cnpj ?? destinationFiscal?.Cnpj;

        var originCnpj = CnpjValidator.Normalize(rawOriginCnpj);
        var destCnpj = CnpjValidator.Normalize(rawDestCnpj);

        if (string.IsNullOrWhiteSpace(originCnpj) || string.IsNullOrWhiteSpace(destCnpj))
        {
            return new StockOperationClassificationResult
            {
                IsAllowed = false,
                Classification = StockTransferConstants.ClassificationUnclassifiedBlocked,
                Description = "CNPJ não cadastrado ou incompleto em uma das filiais. Impossível determinar titularidade jurídica.",
                BlockReason = "MISSING_CNPJ"
            };
        }

        if (!CnpjValidator.IsValid(originCnpj) || !CnpjValidator.IsValid(destCnpj))
        {
            return new StockOperationClassificationResult
            {
                IsAllowed = false,
                Classification = StockTransferConstants.ClassificationUnclassifiedBlocked,
                Description = "CNPJ inválido (erro de formato ou dígito verificador na Receita Federal).",
                BlockReason = "INVALID_CNPJ",
                OriginCnpj = originCnpj,
                DestinationCnpj = destCnpj
            };
        }

        var originRoot = CnpjValidator.ExtractRoot(originCnpj);
        var destRoot = CnpjValidator.ExtractRoot(destCnpj);

        // 7. Cenário B: Estabelecimentos diferentes da mesma pessoa jurídica (Mesmo Titular)
        if (string.Equals(originRoot, destRoot, StringComparison.OrdinalIgnoreCase))
        {
            var isInterstate = originFiscal != null && destinationFiscal != null &&
                               !string.Equals(originFiscal.Uf, destinationFiscal.Uf, StringComparison.OrdinalIgnoreCase);

            var operationText = isInterstate
                ? "Transferência interestadual de mercadoria entre estabelecimentos do mesmo titular (LC 204/2023, Convênio ICMS 109/2024 e Ajuste SINIEF 33/2024)."
                : "Transferência interna entre filiais do mesmo titular (não incidência de ICMS, emissão obrigatória de NF-e sem destaque de imposto).";

            return new StockOperationClassificationResult
            {
                IsAllowed = true,
                Classification = StockTransferConstants.ClassificationSameOwnerTransfer,
                Description = operationText,
                RequiresFiscalDocument = true,
                RecommendedFiscalOperation = isInterstate ? "INTERSTATE_SAME_OWNER_TRANSFER" : "INTRASTATE_SAME_OWNER_TRANSFER",
                OriginCnpj = originCnpj,
                DestinationCnpj = destCnpj,
                OriginCnpjRoot = originRoot,
                DestinationCnpjRoot = destRoot
            };
        }

        // 8. Cenário C: Pessoas Jurídicas Distintas (CNPJ Raiz Diferente)
        // Bloqueia transferência comum e exige fluxo de Venda Intercompany
        return new StockOperationClassificationResult
        {
            IsAllowed = false,
            Classification = StockTransferConstants.ClassificationIntercompanySaleRequired,
            Description = "As filiais pertencem a pessoas jurídicas diferentes (CNPJs de raiz distinta). É obrigatório fluxo comercial mercantil de Venda Intercompany com faturamento e entrada fiscal correspondente.",
            RequiresFiscalDocument = true,
            RecommendedFiscalOperation = "INTERCOMPANY_COMMERCIAL_SALE",
            BlockReason = "INTERCOMPANY_OPERATION_REQUIRED",
            OriginCnpj = originCnpj,
            DestinationCnpj = destCnpj,
            OriginCnpjRoot = originRoot,
            DestinationCnpjRoot = destRoot
        };
    }
}
