using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public sealed class CrmAuditLogService
{
    private readonly AppDbContext _dbContext;

    public CrmAuditLogService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task LogAsync(
        Guid tenantId,
        string action,
        Guid? automationId = null,
        Guid? workflowId = null,
        Guid? workflowStepId = null,
        Guid? customerId = null,
        Guid? triggerSaleId = null,
        string? channel = null,
        string? provider = null,
        string? blockReason = null,
        string? errorMessage = null,
        string? errorDetails = null,
        string? inputData = null,
        string? outputData = null,
        string? messagePreview = null,
        string? recipient = null,
        Guid? actorUserId = null,
        string? ipAddress = null,
        string? userAgent = null,
        CancellationToken cancellationToken = default)
    {
        // Sanitize sensitive fields that may contain phone, email, CPF, etc.
        var sanitizedRecipient = SanitizeRecipient(recipient);
        var sanitizedInputData = SanitizeJsonData(inputData);
        var sanitizedOutputData = SanitizeJsonData(outputData);
        var sanitizedMessagePreview = SanitizeMessagePreview(messagePreview);
        var sanitizedErrorMessage = SanitizeErrorMessage(errorMessage);

        var log = new CrmAuditLog
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            AutomationId = automationId,
            WorkflowId = workflowId,
            WorkflowStepId = workflowStepId,
            CustomerId = customerId,
            TriggerSaleId = triggerSaleId,
            Action = action,
            Channel = channel,
            Provider = provider,
            BlockReason = blockReason,
            ErrorMessage = sanitizedErrorMessage,
            ErrorDetails = errorDetails,
            InputData = sanitizedInputData,
            OutputData = sanitizedOutputData,
            MessagePreview = sanitizedMessagePreview,
            Recipient = sanitizedRecipient,
            ActorUserId = actorUserId,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.CrmAuditLogs.Add(log);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string? SanitizeRecipient(string? recipient)
    {
        if (string.IsNullOrWhiteSpace(recipient))
            return recipient;

        // If it's a phone number (digits only or with formatting), mask it
        var normalized = System.Text.RegularExpressions.Regex.Replace(recipient, @"\D", "");
        if (normalized.Length >= 5 && System.Text.RegularExpressions.Regex.IsMatch(recipient, @"^[\d\s\-\(\)]+$"))
        {
            var prefix = normalized.Substring(normalized.Length - 5);
            return $"**{prefix}";
        }

        // If it's an email, mask it
        if (recipient.Contains('@'))
        {
            var atIndex = recipient.IndexOf('@');
            if (atIndex > 1)
            {
                var firstChar = recipient.Substring(0, 1);
                var domain = recipient.Substring(atIndex);
                return $"{firstChar}***{domain}";
            }
        }

        return recipient;
    }

    private static string? SanitizeJsonData(string? jsonData)
    {
        if (string.IsNullOrWhiteSpace(jsonData))
            return jsonData;

        try
        {
            var sanitized = AuditSanitizer.Sanitize(jsonData);
            return sanitized?.ToString();
        }
        catch
        {
            // If sanitization fails, return original to avoid breaking logs
            return jsonData;
        }
    }

    private static string? SanitizeMessagePreview(string? messagePreview)
    {
        if (string.IsNullOrWhiteSpace(messagePreview))
            return messagePreview;

        // Mask phone numbers in message preview
        var phonePattern = @"(\+?\d{1,3}[-.\s]?)?\(?\d{2,3}\)?[-.\s]?\d{4,5}[-.\s]?\d{4}";
        var masked = System.Text.RegularExpressions.Regex.Replace(messagePreview, phonePattern, "**PHONE**");

        // Mask CPF in message preview
        var cpfPattern = @"\d{3}\.?\d{3}\.?\d{3}-?\d{2}";
        masked = System.Text.RegularExpressions.Regex.Replace(masked, cpfPattern, "***CPF**");

        // Mask email in message preview
        var emailPattern = @"[\w\.-]+@[\w\.-]+\.\w+";
        masked = System.Text.RegularExpressions.Regex.Replace(masked, emailPattern, "***EMAIL**");

        return masked;
    }

    private static string? SanitizeErrorMessage(string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(errorMessage))
            return errorMessage;

        // Mask phone numbers in error messages
        var phonePattern = @"(\+?\d{1,3}[-.\s]?)?\(?\d{2,3}\)?[-.\s]?\d{4,5}[-.\s]?\d{4}";
        var masked = System.Text.RegularExpressions.Regex.Replace(errorMessage, phonePattern, "**PHONE**");

        // Mask CPF in error messages
        var cpfPattern = @"\d{3}\.?\d{3}\.?\d{3}-?\d{2}";
        masked = System.Text.RegularExpressions.Regex.Replace(masked, cpfPattern, "***CPF**");

        // Mask email in error messages
        var emailPattern = @"[\w\.-]+@[\w\.-]+\.\w+";
        masked = System.Text.RegularExpressions.Regex.Replace(masked, emailPattern, "***EMAIL**");

        return masked;
    }

    public async Task<List<CrmAuditLog>> GetLogsAsync(
        Guid tenantId,
        Guid? automationId = null,
        Guid? customerId = null,
        string? action = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.CrmAuditLogs
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId);

        if (automationId.HasValue)
            query = query.Where(x => x.AutomationId == automationId.Value);

        if (customerId.HasValue)
            query = query.Where(x => x.CustomerId == customerId.Value);

        if (!string.IsNullOrEmpty(action))
            query = query.Where(x => x.Action == action);

        if (startDate.HasValue)
            query = query.Where(x => x.CreatedAt >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(x => x.CreatedAt <= endDate.Value);

        return await query
            .OrderByDescending(x => x.CreatedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }
}
