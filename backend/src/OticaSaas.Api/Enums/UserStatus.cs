using System.Text.Json.Serialization;

namespace OticaSaas.Api.Enums;

/// <summary>
/// Status de um usuário.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum UserStatus
{
    /// <summary>
    /// Ativo - usuário pode acessar o sistema.
    /// </summary>
    Active,

    /// <summary>
    /// Inativo - usuário não pode acessar o sistema.
    /// </summary>
    Inactive
}
