using System.Text.Json.Serialization;

namespace OticaSaas.Api.Enums;

/// <summary>
/// Status de um playbook CRM.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PlaybookStatus
{
    /// <summary>
    /// Ativo - playbook em execução.
    /// </summary>
    Active,

    /// <summary>
    /// Completado - playbook concluído.
    /// </summary>
    Completed,

    /// <summary>
    /// Pendente - playbook aguardando processamento.
    /// </summary>
    Pending,

    /// <summary>
    /// Pausado - playbook pausado temporariamente.
    /// </summary>
    Paused
}
