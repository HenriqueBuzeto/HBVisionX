using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public sealed class WhatsAppWebhookService
{
    private readonly AppDbContext _dbContext;
    private readonly CrmService _crmService;

    public WhatsAppWebhookService(AppDbContext dbContext, CrmService crmService)
    {
        _dbContext = dbContext;
        _crmService = crmService;
    }

    /// <summary>
    /// Processes an incoming WhatsApp message webhook.
    /// </summary>
    public async Task ProcessMessageAsync(
        Guid tenantId,
        string phoneNumber,
        string message,
        string? externalMessageId,
        CancellationToken cancellationToken = default)
    {
        // Normalize phone number (remove +, spaces, dashes)
        var normalizedPhone = NormalizePhoneNumber(phoneNumber);

        // Find customer by phone number
        var customer = await _dbContext.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.TenantId == tenantId &&
                (x.Phone == normalizedPhone || x.Whatsapp == normalizedPhone),
                cancellationToken);

        if (customer is null)
        {
            // Customer not found, log and return
            // Could create a lead here in the future
            return;
        }

        // Find or create conversation
        var conversation = await _dbContext.CrmConversations
            .FirstOrDefaultAsync(x =>
                x.TenantId == tenantId &&
                x.CustomerId == customer.Id &&
                x.PhoneNumber == normalizedPhone &&
                x.Status != "closed",
                cancellationToken);

        if (conversation is null)
        {
            conversation = new CrmConversation
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customer.Id,
                Channel = "whatsapp",
                PhoneNumber = normalizedPhone,
                Status = "open",
                Priority = "normal",
                MessageCount = 0,
                LastMessageAt = DateTimeOffset.UtcNow,
                LastActivityAt = DateTimeOffset.UtcNow,
                CreatedAt = DateTimeOffset.UtcNow
            };

            _dbContext.CrmConversations.Add(conversation);
        }
        else
        {
            conversation.LastActivityAt = DateTimeOffset.UtcNow;
            conversation.UpdatedAt = DateTimeOffset.UtcNow;
        }

        // Classify message (simple rule-based classification)
        var classification = ClassifyMessage(message);

        // Create message
        var crmMessage = new CrmMessage
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ConversationId = conversation.Id,
            CustomerId = customer.Id,
            Direction = "inbound",
            Channel = "whatsapp",
            Content = message,
            ExternalMessageId = externalMessageId,
            Status = "delivered",
            Classification = classification,
            ClassificationConfidence = 0.6m, // Default confidence for rule-based
            IsAutomated = false,
            SentAt = DateTimeOffset.UtcNow,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.CrmMessages.Add(crmMessage);

        // Update conversation
        conversation.MessageCount++;
        conversation.LastMessageAt = DateTimeOffset.UtcNow;
        conversation.LastMessageId = crmMessage.Id;
        conversation.Classification = classification;

        // Update priority based on classification
        conversation.Priority = GetPriorityFromClassification(classification);

        await _dbContext.SaveChangesAsync(cancellationToken);

        // Log in CRM audit log
        await _crmService.LogWhatsAppMessageAsync(
            tenantId,
            customer.Id,
            normalizedPhone,
            message,
            externalMessageId,
            cancellationToken);

        // Trigger CRM event for message received
        // This could trigger automations based on message classification
        await _crmService.TriggerEventAsync(
            tenantId,
            "whatsapp.message_received",
            customer.Id,
            null,
            cancellationToken);
    }

    private string NormalizePhoneNumber(string phoneNumber)
    {
        // Remove +, spaces, dashes, parentheses
        return phoneNumber?.Replace("+", "")
            .Replace(" ", "")
            .Replace("-", "")
            .Replace("(", "")
            .Replace(")", "") ?? string.Empty;
    }

    private string ClassifyMessage(string message)
    {
        var lowerMessage = message.ToLowerInvariant();

        // Interested signals
        if (lowerMessage.Contains("quero") || lowerMessage.Contains("interess") || lowerMessage.Contains("sim") ||
            lowerMessage.Contains("vou") || lowerMessage.Contains("aceito") || lowerMessage.Contains("comprar"))
        {
            return "interested";
        }

        // Not interested signals
        if (lowerMessage.Contains("não") && (lowerMessage.Contains("quero") || lowerMessage.Contains("interess")) ||
            lowerMessage.Contains("não quero") || lowerMessage.Contains("não tenho interesse") ||
            lowerMessage.Contains("cancelar") || lowerMessage.Contains("pare"))
        {
            return "not_interested";
        }

        // Pricing/question signals
        if (lowerMessage.Contains("quanto") || lowerMessage.Contains("preço") || lowerMessage.Contains("valor") ||
            lowerMessage.Contains("custa") || lowerMessage.Contains("?"))
        {
            return "question";
        }

        // Complaint signals
        if (lowerMessage.Contains("problema") || lowerMessage.Contains("erro") || lowerMessage.Contains("reclama") ||
            lowerMessage.Contains("insatisfeito") || lowerMessage.Contains("não gostei"))
        {
            return "complaint";
        }

        // Later signals
        if (lowerMessage.Contains("depois") || lowerMessage.Contains("mais tarde") || lowerMessage.Contains("agora não") ||
            lowerMessage.Contains("outro dia"))
        {
            return "later";
        }

        // Default: question
        return "question";
    }

    private string GetPriorityFromClassification(string classification)
    {
        return classification switch
        {
            "interested" => "high",
            "complaint" => "urgent",
            "question" => "normal",
            "not_interested" => "low",
            "later" => "low",
            _ => "normal"
        };
    }
}
