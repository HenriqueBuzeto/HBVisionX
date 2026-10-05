namespace OticaSaas.Domain.Entities.Enums;

public enum FinancialAccountNature
{
    OPERATING_EXPENSE = 1,
    FINANCIAL_EXPENSE = 2,
    FINANCIAL_REVENUE = 3,
    INVENTORY_ACQUISITION = 4,
    CAPEX = 5,
    TAX = 6,
    OTHER = 7
}

public enum DreBehavior
{
    REVENUE_DEDUCTION = 1,
    OPERATING_EXPENSE = 2,
    FINANCIAL_RESULT = 3,
    NON_DRE = 4
}
