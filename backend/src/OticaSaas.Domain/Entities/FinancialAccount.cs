using System;
using System.Collections.Generic;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Domain.Entities;

public class FinancialAccount : AuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string NormalizedCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Guid? ParentId { get; set; }
    public int Level { get; set; } = 1;
    public FinancialAccountNature Nature { get; set; } = FinancialAccountNature.OTHER;
    public DreBehavior DreBehavior { get; set; } = DreBehavior.NON_DRE;
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; } = 0;
    public int Version { get; set; } = 1;

    public FinancialAccount? Parent { get; set; }
    public ICollection<FinancialAccount> Children { get; set; } = new List<FinancialAccount>();
    public ICollection<FinancialPayable> Payables { get; set; } = new List<FinancialPayable>();

    public static bool ValidateNatureAndDreBehavior(FinancialAccountNature nature, DreBehavior dreBehavior)
    {
        // Regras canônicas de coerência contábil/gerencial:
        // 1. INVENTORY_ACQUISITION não transita em despesas da DRE (entra no ativo de estoque -> CMV na saída)
        if (nature == FinancialAccountNature.INVENTORY_ACQUISITION && dreBehavior != DreBehavior.NON_DRE)
            return false;

        // 2. CAPEX é investimento no Ativo Imobilizado/Intangível, não é despesa operacional direta
        if (nature == FinancialAccountNature.CAPEX && dreBehavior != DreBehavior.NON_DRE)
            return false;

        // 3. OPERATING_EXPENSE mapeia para OPERATING_EXPENSE ou NON_DRE
        if (nature == FinancialAccountNature.OPERATING_EXPENSE && (dreBehavior != DreBehavior.OPERATING_EXPENSE && dreBehavior != DreBehavior.NON_DRE))
            return false;

        // 4. FINANCIAL_EXPENSE / FINANCIAL_REVENUE mapeia para FINANCIAL_RESULT ou NON_DRE
        if ((nature == FinancialAccountNature.FINANCIAL_EXPENSE || nature == FinancialAccountNature.FINANCIAL_REVENUE) &&
            (dreBehavior != DreBehavior.FINANCIAL_RESULT && dreBehavior != DreBehavior.NON_DRE))
            return false;

        // 5. TAX mapeia para REVENUE_DEDUCTION, OPERATING_EXPENSE ou NON_DRE
        if (nature == FinancialAccountNature.TAX && 
            (dreBehavior != DreBehavior.REVENUE_DEDUCTION && dreBehavior != DreBehavior.OPERATING_EXPENSE && dreBehavior != DreBehavior.NON_DRE))
            return false;

        // 6. OTHER por governança estrita nunca pode ir automaticamente para DRE sem classificação específica
        if (nature == FinancialAccountNature.OTHER && dreBehavior != DreBehavior.NON_DRE)
            return false;

        return true;
    }

    private static bool FinancialAccountRevenue(FinancialAccountNature nature) => nature == FinancialAccountNature.FINANCIAL_REVENUE;
}
