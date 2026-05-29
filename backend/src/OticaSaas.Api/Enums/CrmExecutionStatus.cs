using System.Text.Json.Serialization;

namespace OticaSaas.Api.Enums;

/// <summary>
/// Status de uma execução de automação CRM.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CrmExecutionStatus
{
    /// <summary>
    /// Completado - execução concluída com sucesso.
    /// </summary>
    Completed,

    /// <summary>
    /// Falha - execução falhou.
    /// </summary>
    Failed
}
