using System.Text.Json.Serialization;

namespace OticaSaas.Api.Enums;

/// <summary>
/// Status de uma execução de playbook CRM.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PlaybookExecutionStatus
{
    /// <summary>
    /// Enviado - mensagem enviada com sucesso.
    /// </summary>
    Sent,

    /// <summary>
    /// Falha - envio falhou.
    /// </summary>
    Failed,

    /// <summary>
    /// Pendente - aguardando envio.
    /// </summary>
    Pending
}
