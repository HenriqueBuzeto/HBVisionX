using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System.Text.RegularExpressions;

namespace OticaSaas.Api.Services;

public sealed class TemplateValidationService
{
    private readonly AppDbContext _dbContext;

    public TemplateValidationService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<(bool IsValid, string? ErrorMessage, string? Preview)> ValidateAndRenderAsync(
        Guid tenantId,
        Guid templateId,
        Dictionary<string, object> variables,
        CancellationToken cancellationToken = default)
    {
        var template = await _dbContext.CrmMessageTemplates
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == templateId && x.DeletedAt == null, cancellationToken);

        if (template is null)
            return (false, "Template não encontrado", null);

        // Check if template is active
        if (!template.IsActive)
            return (false, "Template não está ativo", null);

        // Check channel match
        if (!string.IsNullOrEmpty(template.Channel) && !string.IsNullOrEmpty(variables.GetValueOrDefault("channel")?.ToString()))
        {
            var requestedChannel = variables["channel"].ToString()!.ToLowerInvariant();
            if (!requestedChannel.Equals(template.Channel.ToLowerInvariant()))
                return (false, $"Template é para canal {template.Channel}, mas solicitado {requestedChannel}", null);
        }

        // Validate template content is not empty
        if (string.IsNullOrWhiteSpace(template.Body))
            return (false, "Template vazio", null);

        // Validate size limits
        if (template.Body.Length > 5000)
            return (false, "Template excede limite de 5000 caracteres", null);

        // Validate required variables
        var missingVariables = GetMissingVariables(template.Body, variables);
        if (missingVariables.Count > 0)
            return (false, $"Variáveis obrigatórias faltando: {string.Join(", ", missingVariables)}", null);

        // Render preview
        var preview = RenderTemplate(template.Body, variables);

        // Validate rendered message is not empty
        if (string.IsNullOrWhiteSpace(preview))
            return (false, "Mensagem renderizada está vazia", null);

        // Validate rendered message size
        if (preview.Length > 10000)
            return (false, "Mensagem renderizada excede limite de 10000 caracteres", null);

        return (true, null, preview);
    }

    private List<string> GetMissingVariables(string template, Dictionary<string, object> variables)
    {
        var pattern = @"\{(\w+)\}";
        var matches = Regex.Matches(template, pattern);
        var templateVariables = new HashSet<string>();

        foreach (Match match in matches)
        {
            templateVariables.Add(match.Groups[1].Value);
        }

        var missing = new List<string>();
        foreach (var variable in templateVariables)
        {
            if (!variables.ContainsKey(variable) || variables[variable] == null)
            {
                missing.Add(variable);
            }
        }

        return missing;
    }

    private string RenderTemplate(string template, Dictionary<string, object> variables)
    {
        var result = template;
        foreach (var kvp in variables)
        {
            var pattern = $"\\{{{kvp.Key}\\}}";
            var replacement = kvp.Value?.ToString() ?? "";
            result = Regex.Replace(result, pattern, replacement, RegexOptions.IgnoreCase);
        }
        return result;
    }

    public async Task<bool> IsTemplateActiveAsync(Guid tenantId, Guid templateId, CancellationToken cancellationToken = default)
    {
        var template = await _dbContext.CrmMessageTemplates
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == templateId && x.DeletedAt == null, cancellationToken);

        return template?.IsActive ?? false;
    }
}
