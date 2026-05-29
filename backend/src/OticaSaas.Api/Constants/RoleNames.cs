namespace OticaSaas.Api.Constants;

/// <summary>
/// Nomes de perfis/roles de usuário do sistema.
/// </summary>
public static class RoleNames
{
    /// <summary>
    /// Administrador master com acesso total ao sistema.
    /// </summary>
    public const string AdminMaster = "Admin Master";

    /// <summary>
    /// Administrador com acesso gerencial.
    /// </summary>
    public const string Admin = "Admin";

    /// <summary>
    /// Gerente de loja/vendas.
    /// </summary>
    public const string Manager = "Gerente";

    /// <summary>
    /// Vendedor de loja.
    /// </summary>
    public const string Seller = "Vendedor";

    /// <summary>
    /// Operador de caixa PDV.
    /// </summary>
    public const string Cashier = "Operador de Caixa";
}
