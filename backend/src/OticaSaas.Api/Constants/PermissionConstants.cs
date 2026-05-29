// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. Constantes mantidas para compatibilidade mas não são usadas no fluxo ativo.
// Futuramente refazer RBAC do zero com nova arquitetura.

namespace OticaSaas.Api.Constants;

/// <summary>
/// Constantes de permissões e códigos do sistema.
/// CRÍTICO: Estes valores são usados como chaves no sistema RBAC.
/// Alterações aqui afetam toda a matriz de permissões.
/// </summary>
public static class PermissionConstants
{
    /// <summary>
    /// Prefixo usado nas políticas de autorização do ASP.NET Core.
    /// Exemplo: "perm:admin.users.manage"
    /// </summary>
    public const string PolicyPrefix = "perm:";
}

/// <summary>
/// Códigos de permissão do módulo admin.
/// Usados no sistema RBAC para controle de acesso.
/// </summary>
public static class PermissionCodes
{
    public const string AdminAccess = "admin.access";
    public const string AdminUsersManage = "admin.users.manage";
    public const string AdminProfilesManage = "admin.profiles.manage";
    public const string AdminPermissionsManage = "admin.permissions.manage";
    public const string AdminAuditView = "admin.audit.view";
    public const string AdminLogsView = "admin.logs.view";
    public const string AdminSecurityPoliciesManage = "admin.security.policies.manage";
    public const string AdminSessionsManage = "admin.sessions.manage";
    public const string AdminUserOverridesManage = "admin.user.overrides.manage";
    public const string AdminPermissionChangesView = "admin.permission.changes.view";
    public const string AdminDataMigrationManage = "admin.data_migration.manage";
}

/// <summary>
/// Códigos de planos de assinatura.
/// </summary>
public static class PlanCodes
{
    public const string Start = "START";
    public const string Pro = "PRO";
    public const string Plus = "PLUS";
}

/// <summary>
/// Tipos de canais de comunicação (CRM, WhatsApp, etc).
/// </summary>
public static class ChannelTypes
{
    public const string Whatsapp = "whatsapp";
    public const string Email = "email";
    public const string Sms = "sms";
}

/// <summary>
/// Tipos de métodos de pagamento.
/// </summary>
public static class PaymentMethodType
{
    public const string Pix = "pix";
    public const string Cash = "cash";
    public const string Card = "card";
    public const string Credit = "credit";
    public const string Debit = "debit";
}

/// <summary>
/// Ambientes fiscais (SEFAZ).
/// </summary>
public static class FiscalEnvironment
{
    public const string Homologation = "homologation";
    public const string Production = "production";
}

/// <summary>
/// Modelos de documentos fiscais.
/// </summary>
public static class FiscalDocumentModel
{
    /// <summary>
    /// NFC-e (Nota Fiscal do Consumidor Eletrônica).
    /// </summary>
    public const string Nfce = "65";
}
