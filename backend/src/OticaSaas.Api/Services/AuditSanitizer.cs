using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace OticaSaas.Api.Services;

public static class AuditSanitizer
{
    private static readonly HashSet<string> FullyRedactedFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "password",
        "senha",
        "token",
        "refreshToken",
        "refresh_token",
        "apiKey",
        "api_key",
        "secret",
        "certificate",
        "privateKey",
        "private_key",
        "accessKey",
        "access_key",
        "creditCard",
        "credit_card",
        "cardNumber",
        "card_number",
        "cvv",
        "pin"
    };

    private static readonly HashSet<string> PartiallyMaskedFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "cpf",
        "cnpj",
        "document",
        "insuranceId",
        "insurance_id",
        "rg",
        "phone",
        "whatsapp",
        "email"
    };

    private static readonly string FullyMaskedValue = "***REDACTED***";

    public static object? Sanitize(object? data)
    {
        if (data is null)
            return null;

        var json = JsonSerializer.Serialize(data);
        var node = JsonNode.Parse(json);

        if (node is JsonObject obj)
        {
            SanitizeNode(obj);
            return JsonSerializer.Deserialize<object>(node.ToJsonString());
        }

        return data;
    }

    private static void SanitizeNode(JsonNode node)
    {
        if (node is JsonObject obj)
        {
            var keysToRemove = new List<string>();

            foreach (var property in obj)
            {
                if (IsFullyRedactedField(property.Key))
                {
                    obj[property.Key] = FullyMaskedValue;
                }
                else if (IsPartiallyMaskedField(property.Key) && property.Value != null)
                {
                    var value = property.Value.ToString();
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        obj[property.Key] = MaskPartially(property.Key, value);
                    }
                }
                else if (property.Value is JsonObject childObj)
                {
                    SanitizeNode(childObj);
                }
                else if (property.Value is JsonArray childArray)
                {
                    SanitizeArray(childArray);
                }
            }
        }
    }

    private static void SanitizeArray(JsonArray array)
    {
        foreach (var item in array)
        {
            if (item is JsonObject obj)
            {
                SanitizeNode(obj);
            }
            else if (item is JsonArray childArray)
            {
                SanitizeArray(childArray);
            }
        }
    }

    private static bool IsFullyRedactedField(string fieldName)
    {
        return FullyRedactedFields.Contains(fieldName);
    }

    private static bool IsPartiallyMaskedField(string fieldName)
    {
        return PartiallyMaskedFields.Contains(fieldName);
    }

    private static string MaskPartially(string fieldName, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        var normalized = Regex.Replace(value, @"\D", ""); // Remove não-dígitos

        // CPF: ***.456.789-** (mostra últimos 4 dígitos)
        if (fieldName.Equals("cpf", StringComparison.OrdinalIgnoreCase) ||
            fieldName.Equals("cnpj", StringComparison.OrdinalIgnoreCase) ||
            fieldName.Equals("document", StringComparison.OrdinalIgnoreCase))
        {
            if (normalized.Length >= 4)
            {
                var last4 = normalized.Substring(normalized.Length - 4);
                return $"***{last4}";
            }
            return "***";
        }

        // RG: ***.***.***-X (mostra último caractere)
        if (fieldName.Equals("rg", StringComparison.OrdinalIgnoreCase))
        {
            if (normalized.Length >= 1)
            {
                var last1 = normalized.Substring(normalized.Length - 1);
                return $"***{last1}";
            }
            return "***";
        }

        // Telefone/WhatsApp: **98765-**** (mostra prefixo)
        if (fieldName.Equals("phone", StringComparison.OrdinalIgnoreCase) ||
            fieldName.Equals("whatsapp", StringComparison.OrdinalIgnoreCase))
        {
            if (normalized.Length >= 5)
            {
                var prefix = normalized.Substring(normalized.Length - 5);
                return $"**{prefix}";
            }
            return "**";
        }

        // Email: u***@domain.com (mostra primeira letra e domínio)
        if (fieldName.Equals("email", StringComparison.OrdinalIgnoreCase))
        {
            var atIndex = value.IndexOf('@');
            if (atIndex > 1)
            {
                var firstChar = value.Substring(0, 1);
                var domain = value.Substring(atIndex);
                return $"{firstChar}***{domain}";
            }
            return "***";
        }

        // InsuranceId: ***123 (mostra últimos 3 dígitos)
        if (fieldName.Equals("insuranceId", StringComparison.OrdinalIgnoreCase) ||
            fieldName.Equals("insurance_id", StringComparison.OrdinalIgnoreCase))
        {
            if (normalized.Length >= 3)
            {
                var last3 = normalized.Substring(normalized.Length - 3);
                return $"***{last3}";
            }
            return "***";
        }

        return value;
    }
}
