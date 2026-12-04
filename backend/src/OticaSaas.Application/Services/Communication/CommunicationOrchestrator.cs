using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Application.Services;
using OticaSaas.Domain.Common;

namespace OticaSaas.Application.Services.Communication;

public sealed class CommunicationOrchestrator
{
    private readonly AppDbContext _dbContext;
    private readonly CustomerConsentService _consentService;
    private readonly IEnumerable<ICommunicationProvider> _providers;
    private readonly IEncryptionService _encryptionService;
    private readonly TimeProvider _timeProvider;

    public CommunicationOrchestrator(
        AppDbContext dbContext,
        CustomerConsentService consentService,
        IEnumerable<ICommunicationProvider> providers,
        IEncryptionService encryptionService,
        TimeProvider? timeProvider = null)
    {
        _dbContext = dbContext;
        _consentService = consentService;
        _providers = providers;
        _encryptionService = encryptionService;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task PublishEventAsync(Guid tenantId, string eventType, object payload, CancellationToken cancellationToken)
    {
        var outboxEvent = new CommunicationOutboxEvent
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EventType = eventType,
            PayloadJson = JsonSerializer.Serialize(payload),
            Status = "pending",
            Attempts = 0,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.CommunicationOutboxEvents.Add(outboxEvent);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ProcessOutboxAsync(CancellationToken cancellationToken)
    {
        var events = await _dbContext.CommunicationOutboxEvents
            .Where(x => x.Status == "pending")
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        foreach (var ev in events)
        {
            ev.Attempts++;
            try
            {
                await HandleEventAsync(ev, cancellationToken);
                ev.Status = "processed";
                ev.ProcessedAt = DateTimeOffset.UtcNow;
            }
            catch (Exception ex)
            {
                ev.LastError = ex.Message;
                ev.Attempts++;
                if (ev.Attempts >= 3)
                {
                    ev.Status = "failed";
                }
                await _dbContext.SaveChangesAsync(cancellationToken);
                throw;
            }
        }
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task HandleEventAsync(CommunicationOutboxEvent ev, CancellationToken cancellationToken)
    {
        var payload = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrEmpty(ev.PayloadJson))
        {
            using var doc = JsonDocument.Parse(ev.PayloadJson);
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in doc.RootElement.EnumerateObject())
                {
                    payload[prop.Name] = prop.Value.ToString() ?? "";
                }
            }
        }

        if (!payload.TryGetValue("CustomerId", out var customerIdStr) || !Guid.TryParse(customerIdStr, out var customerId))
        {
            throw new ArgumentException("Payload must contain a valid CustomerId");
        }

        var customer = await _dbContext.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == customerId && c.TenantId == ev.TenantId, cancellationToken);

        if (customer == null)
        {
            throw new InvalidOperationException($"Customer {customerId} not found");
        }

        // Get tenant communication settings
        var settings = await GetTenantSettingsAsync(ev.TenantId, cancellationToken);

        // Get customer preference
        var pref = await _dbContext.CommunicationPreferences
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.TenantId == ev.TenantId && p.CustomerId == customerId, cancellationToken);

        // Enforce campaign approval if the event is campaign-related
        if (ev.EventType.Contains("campaign"))
        {
            payload.TryGetValue("CampaignId", out var campaignIdStr);
            if (Guid.TryParse(campaignIdStr, out var campaignId))
            {
                var campaign = await _dbContext.CampaignApprovals
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Id == campaignId && c.TenantId == ev.TenantId, cancellationToken);
                
                if (campaign == null || campaign.Status != "approved")
                {
                    throw new InvalidOperationException($"Campaign {campaignId} is blocked or pending approval.");
                }
            }
            else
            {
                throw new InvalidOperationException("Campaign events must contain a valid CampaignId.");
            }
        }

        // Find active and approved templates for this event type
        var rawTemplates = await _dbContext.CommunicationTemplates
            .AsNoTracking()
            .Where(t => t.TenantId == ev.TenantId && t.EventType == ev.EventType && t.IsActive && t.IsApproved)
            .ToListAsync(cancellationToken);

        // Filter to keep only the latest version of each template (grouped by Channel, Name, and Variant)
        var templates = rawTemplates
            .GroupBy(t => new { t.Channel, t.Name, t.Variant })
            .Select(g => g.OrderByDescending(x => x.Version).First())
            .ToList();

        if (!templates.Any())
        {
            return; // No templates registered or approved
        }

        // Variable validation
        var allowedVariables = new HashSet<string> { "CustomerName", "WorkOrderCode", "TrackingCode", "BranchName", "BranchHours", "ProductName", "WarrantyEndDate", "InvitationUrl", "ResetUrl", "Variant" };

        foreach (var template in templates)
        {
            // A/B Testing split logic
            if (template.ABTestActive)
            {
                // Simulating/rolling a split using a pseudo-random roll
                var roll = Random.Shared.NextDouble();
                var selectedVariant = roll < template.TrafficSplitRatio ? "A" : "B";
                if (template.Variant != selectedVariant)
                {
                    continue; // Skip this variant since it wasn't selected
                }
            }

            // Validate template variables to prevent unknown variables
            var bodyCopy = template.Body;
            int startIdx = 0;
            while ((startIdx = bodyCopy.IndexOf("{{", startIdx)) != -1)
            {
                int endIdx = bodyCopy.IndexOf("}}", startIdx);
                if (endIdx == -1) break;
                var variableName = bodyCopy.Substring(startIdx + 2, endIdx - startIdx - 2).Trim();
                if (!allowedVariables.Contains(variableName))
                {
                    throw new InvalidOperationException($"Template contains unknown variable: {variableName}");
                }
                startIdx = endIdx + 2;
            }

            // Check channel eligibility based on preferences & tenant settings
            bool isChannelEnabled = template.Channel.ToLowerInvariant() switch
            {
                "whatsapp" => settings.EnableWhatsapp && (pref == null || pref.AllowWhatsapp),
                "email" => settings.EnableEmail && (pref == null || pref.AllowEmail),
                "sms" => settings.EnableSms && (pref == null || pref.AllowSms),
                _ => false
            };

            if (!isChannelEnabled) continue;

            // Check LGPD Consent
            bool hasConsent = template.Channel.ToLowerInvariant() switch
            {
                "whatsapp" => await _consentService.CanSendWhatsappAsync(ev.TenantId, customerId, cancellationToken),
                "email" => await _consentService.CanSendEmailAsync(ev.TenantId, customerId, cancellationToken),
                "sms" => await _consentService.CanSendSmsAsync(ev.TenantId, customerId, cancellationToken),
                _ => false
            };

            if (!hasConsent)
            {
                // Create a cancelled message to audit lack of consent
                var cancelledMsg = new CommunicationMessage
                {
                    Id = Guid.NewGuid(),
                    TenantId = ev.TenantId,
                    CustomerId = customerId,
                    Channel = template.Channel,
                    Recipient = "cancelled",
                    EventType = ev.EventType,
                    Status = "cancelled",
                    ErrorMessage = "Without LGPD Consent",
                    PayloadJson = ev.PayloadJson,
                    CreatedAt = DateTimeOffset.UtcNow
                };
                _dbContext.CommunicationMessages.Add(cancelledMsg);
                continue;
            }

            // Resolve recipient address/phone
            string? DecryptValue(string? raw)
            {
                if (string.IsNullOrEmpty(raw)) return null;
                var decrypted = _encryptionService?.Decrypt(raw);
                return !string.IsNullOrEmpty(decrypted) ? decrypted : raw;
            }

            string? recipient = template.Channel.ToLowerInvariant() switch
            {
                "email" => DecryptValue(customer.Email),
                "whatsapp" => DecryptValue(customer.Phone),
                "sms" => DecryptValue(customer.Phone),
                _ => null
            };

            if (string.IsNullOrEmpty(recipient)) continue;



            // Render template
            var renderedBody = RenderTemplate(template.Body, payload);
            var renderedSubject = template.Subject != null ? RenderTemplate(template.Subject, payload) : null;

            // Build payload
            var msgPayload = new Dictionary<string, string>(payload)
            {
                ["body"] = renderedBody
            };
            if (renderedSubject != null)
            {
                msgPayload["subject"] = renderedSubject;
            }

            var msg = new CommunicationMessage
            {
                Id = Guid.NewGuid(),
                TenantId = ev.TenantId,
                CustomerId = customerId,
                Channel = template.Channel,
                Recipient = recipient,
                EventType = ev.EventType,
                Status = "pending",
                PayloadJson = JsonSerializer.Serialize(msgPayload),
                CreatedAt = DateTimeOffset.UtcNow,
                CorrelationId = Guid.NewGuid(),
                Priority = "normal"
            };

            // Check Quiet Hours
            if (IsInQuietHours(settings, pref))
            {
                var endHours = pref?.QuietHoursEnd ?? settings.DefaultQuietHoursEnd;
                msg.Status = "scheduled";
                msg.ScheduledAt = new DateTimeOffset(_timeProvider.GetUtcNow().UtcDateTime.Date.AddDays(1).Add(endHours.ToTimeSpan()), TimeSpan.Zero);
            }

            _dbContext.CommunicationMessages.Add(msg);
        }
    }

    private string RenderTemplate(string template, Dictionary<string, string> variables)
    {
        var result = template;
        foreach (var kv in variables)
        {
            result = result.Replace($"{{{{{kv.Key}}}}}", kv.Value);
        }
        return result;
    }

    private bool IsInQuietHours(TenantCommunicationSettings tenantSettings, CommunicationPreference? customerPref)
    {
        var start = customerPref?.QuietHoursStart ?? tenantSettings.DefaultQuietHoursStart;
        var end = customerPref?.QuietHoursEnd ?? tenantSettings.DefaultQuietHoursEnd;
        var currentTime = TimeOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);

        if (start < end)
        {
            return currentTime >= start && currentTime <= end;
        }
        else
        {
            return currentTime >= start || currentTime <= end;
        }
    }

    private async Task<TenantCommunicationSettings> GetTenantSettingsAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var settings = await _dbContext.TenantCommunicationSettings
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        if (settings == null)
        {
            settings = new TenantCommunicationSettings
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                DefaultQuietHoursStart = new TimeOnly(21, 0),
                DefaultQuietHoursEnd = new TimeOnly(8, 0),
                EnableWhatsapp = true,
                EnableEmail = true,
                EnableSms = true,
                EnableFallback = true,
                MaxRetries = 3,
                RetryIntervalMinutes = 15
            };
            _dbContext.TenantCommunicationSettings.Add(settings);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        return settings;
    }

    public async Task SendPendingMessagesAsync(CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();
        var messages = await _dbContext.CommunicationMessages
            .Where(x => (x.Status == "pending" || x.Status == "scheduled" || (x.Status == "failed" && x.Retries < 3 && x.NextRetryAt <= now)))
            .ToListAsync(cancellationToken);

        // Filter scheduled messages whose scheduled time has arrived
        var activeMessages = messages.Where(x => x.Status != "scheduled" || (x.ScheduledAt != null && x.ScheduledAt <= now)).ToList();

        foreach (var msg in activeMessages)
        {
            msg.LastAttemptAt = DateTimeOffset.UtcNow;
            msg.Retries++;

            var provider = _providers.FirstOrDefault(p => p.Channel == msg.Channel);
            if (provider == null)
            {
                msg.Status = "failed";
                msg.ErrorMessage = $"No provider registered for channel: {msg.Channel}";
                continue;
            }

            var payload = JsonSerializer.Deserialize<Dictionary<string, string>>(msg.PayloadJson) ?? new();
            var body = payload.TryGetValue("body", out var b) ? b : "";
            var subject = payload.TryGetValue("subject", out var s) ? s : null;

            try
            {
                var response = await provider.SendAsync(new CommunicationRequest(msg.Recipient, subject, body, msg.EventType), cancellationToken);
                msg.ProviderMessageId = response.ProviderMessageId;
                msg.ProviderResponseJson = response.ProviderResponseJson;

                if (response.Success)
                {
                    msg.Status = "sent";
                    msg.SentAt = DateTimeOffset.UtcNow;
                    msg.DeliveredAt = DateTimeOffset.UtcNow;
                }
                else
                {
                    msg.ErrorMessage = response.ErrorMessage;
                    msg.Status = "failed";
                    msg.FailedAt = DateTimeOffset.UtcNow;

                    var tenantSettings = await GetTenantSettingsAsync(msg.TenantId, cancellationToken);
                    if (msg.Retries < tenantSettings.MaxRetries)
                    {
                        msg.NextRetryAt = DateTimeOffset.UtcNow.AddMinutes(tenantSettings.RetryIntervalMinutes);
                    }
                    else
                    {
                        bool fallbackTriggered = false;
                        // Fallback Whatsapp -> Email (only if not already a fallback message)
                        if (tenantSettings.EnableFallback && msg.Channel == "whatsapp" && msg.ParentMessageId == null)
                        {
                            var customer = await _dbContext.Customers
                                .AsNoTracking()
                                .FirstOrDefaultAsync(c => c.Id == msg.CustomerId, cancellationToken);

                            var customerEmail = customer?.Email != null ? (_encryptionService?.Decrypt(customer.Email) ?? customer.Email) : null;
                            if (!string.IsNullOrEmpty(customerEmail))
                            {
                                var emailTemplate = await _dbContext.CommunicationTemplates
                                    .FirstOrDefaultAsync(t => t.TenantId == msg.TenantId && t.EventType == msg.EventType && t.Channel == "email" && t.IsActive && t.IsApproved, cancellationToken);

                                if (emailTemplate != null)
                                {
                                    var existingFallback = await _dbContext.CommunicationMessages
                                        .AnyAsync(m => m.ParentMessageId == msg.Id, cancellationToken);

                                    if (!existingFallback)
                                    {
                                        fallbackTriggered = true;
                                        var renderedEmailBody = RenderTemplate(emailTemplate.Body, payload);
                                        var fallbackMsg = new CommunicationMessage
                                        {
                                            Id = Guid.NewGuid(),
                                            TenantId = msg.TenantId,
                                            CustomerId = msg.CustomerId,
                                            Channel = "email",
                                            Recipient = customerEmail,
                                            EventType = msg.EventType,
                                            Status = "pending",
                                            PayloadJson = JsonSerializer.Serialize(new Dictionary<string, string>(payload)
                                            {
                                                ["body"] = renderedEmailBody,
                                                ["subject"] = emailTemplate.Subject ?? "Notificação"
                                            }),
                                            CreatedAt = DateTimeOffset.UtcNow,
                                            CorrelationId = msg.CorrelationId ?? msg.Id,
                                            ParentMessageId = msg.Id,
                                            Priority = msg.Priority
                                        };
                                        _dbContext.CommunicationMessages.Add(fallbackMsg);
                                    }
                                }
                            }
                        }

                        if (!fallbackTriggered)
                        {
                            msg.Status = "dead_letter";
                            var dlq = new CommunicationDeadLetter
                            {
                                Id = Guid.NewGuid(),
                                TenantId = msg.TenantId,
                                CommunicationMessageId = msg.Id,
                                Channel = msg.Channel,
                                EventType = msg.EventType,
                                Recipient = msg.Recipient,
                                PayloadJson = msg.PayloadJson,
                                FailureReason = msg.ErrorMessage ?? "Max retries exceeded",
                                ProviderName = provider.Channel,
                                RetryCount = msg.Retries,
                                LastError = msg.ErrorMessage,
                                MovedAt = DateTimeOffset.UtcNow,
                                Status = "open"
                            };
                            _dbContext.CommunicationDeadLetters.Add(dlq);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                msg.ErrorMessage = ex.Message;
                msg.Status = "failed";
                msg.FailedAt = DateTimeOffset.UtcNow;
            }
        }
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
