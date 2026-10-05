namespace OticaSaas.Domain.Constants;

public static class FinancialPayablePermissions
{
    public const string View = "financeiro.pagar.visualizar";
    public const string Pay = "financeiro.pagar.baixar";
    public const string CreateManual = "financeiro.pagar.criar_manual";
    public const string Cancel = "financeiro.pagar.cancelar";
    public const string Reverse = "financeiro.pagar.estornar";
    public const string Approve = "financeiro.pagar.aprovar";
}
