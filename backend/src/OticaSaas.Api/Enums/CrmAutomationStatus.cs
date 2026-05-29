using System.Text.Json.Serialization;

namespace OticaSaas.Api.Enums;

/// <summary>
/// Status de uma automação CRM.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CrmAutomationStatus
{
    /// <summary>
    /// Ativo - automação em execução.
    /// </summary>
    Active,

    /// <summary>
    /// Pendente - automação aguardando processamento.
    /// </summary>
    Pending,

    /// <summary>
    /// Bloqueado - automação bloqueada (supervisor).
    /// </summary>
    Blocked,

    /// <summary>
    /// Falha - automação falhou.
    /// </summary>
    Failed,

    /// <summary>
    /// Cancelado - automação cancelada.
    /// </summary>
    Cancelled,

    /// <summary>
    /// Completado - automação concluída com sucesso.
    /// </summary>
    Completed
}
