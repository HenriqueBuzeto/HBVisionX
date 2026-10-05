using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Enums;
using OticaSaas.Domain;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Application.Services;
namespace OticaSaas.Api.Services;

public sealed class CrmService
{
    private readonly AppDbContext _dbContext;
    private readonly TenantFeatureService _featureService;
    private readonly CustomerConsentService _consentService;
    private readonly SilenceWindowService _silenceWindowService;
    private readonly TemplateValidationService _templateValidationService;
    private readonly CrmAuditLogService _auditLogService;
    private readonly CrmSupervisorAgentService _supervisorAgent;

    public CrmService(
        AppDbContext dbContext,
        TenantFeatureService featureService,
        CustomerConsentService consentService,
        SilenceWindowService silenceWindowService,
        TemplateValidationService templateValidationService,
        CrmAuditLogService auditLogService,
        CrmSupervisorAgentService supervisorAgent)
    {
        _dbContext = dbContext;
        _featureService = featureService;
        _consentService = consentService;
        _silenceWindowService = silenceWindowService;
        _templateValidationService = templateValidationService;
        _auditLogService = auditLogService;
        _supervisorAgent = supervisorAgent;
    }

    /// <summary>
    /// Triggers automation workflows for a specific event.
    /// </summary>
    public async Task TriggerEventAsync(
        Guid tenantId,
        string eventType,
        Guid? customerId = null,
        Guid? saleId = null,
        CancellationToken cancellationToken = default)
    {
        // Check if CRM automation is enabled for this tenant
        var automationEnabled = await _featureService.IsCrmAutomationEnabledAsync(tenantId, cancellationToken);
        if (!automationEnabled)
        {
            await _auditLogService.LogAsync(
                tenantId,
                "workflow_blocked",
                customerId: customerId,
                triggerSaleId: saleId,
                blockReason: "feature_flag_disabled",
                cancellationToken: cancellationToken);
            return;
        }

        // Find active workflows for this event
        var workflows = await _dbContext.CrmWorkflows
            .AsNoTracking()
            .Where(x =>
                x.TenantId == tenantId &&
                x.TriggerEvent == eventType &&
                x.IsActive &&
                x.DeletedAt == null)
            .OrderByDescending(x => x.Priority)
            .ToListAsync(cancellationToken);

        if (!workflows.Any())
        {
            return;
        }

        // If no customer provided, skip
        if (customerId is null)
        {
            return;
        }

        // Create automation for each workflow
        foreach (var workflow in workflows)
        {
            // Check if automation already exists for this customer/workflow/sale
            var existingAutomation = await _dbContext.CrmAutomations
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.TenantId == tenantId &&
                    x.WorkflowId == workflow.Id &&
                    x.CustomerId == customerId.Value &&
                    x.TriggerSaleId == saleId &&
                    x.Status != CrmAutomationStatus.Cancelled.ToString() &&
                    x.Status != CrmAutomationStatus.Failed.ToString() &&
                    x.DeletedAt == null,
                cancellationToken);

            if (existingAutomation is not null)
            {
                continue; // Skip if automation already exists
            }

            // Create new automation
            var automation = new CrmAutomation
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                WorkflowId = workflow.Id,
                CustomerId = customerId.Value,
                TriggerSaleId = saleId,
                Status = CrmAutomationStatus.Pending.ToString(),
                CurrentStepIndex = 0,
                CreatedAt = DateTimeOffset.UtcNow
            };

            _dbContext.CrmAutomations.Add(automation);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Logs a WhatsApp message in the CRM audit log.
    /// </summary>
    public async Task LogWhatsAppMessageAsync(
        Guid tenantId,
        Guid customerId,
        string phoneNumber,
        string message,
        string? messageId,
        CancellationToken cancellationToken = default)
    {
        await _auditLogService.LogAsync(
            tenantId,
            "whatsapp_sent",
            customerId: customerId,
            channel: "whatsapp",
            recipient: phoneNumber,
            messagePreview: message,
            inputData: messageId,
            cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Executes pending automations with batch limit and prioritization.
    /// </summary>
    public async Task<int> ExecutePendingAutomationsAsync(int batchSize = 50, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;

        // Find pending automations ready to execute, ordered by priority (created at for now, could be enhanced)
        var automations = await _dbContext.CrmAutomations
            .Where(x =>
                x.Status == CrmAutomationStatus.Pending.ToString() &&
                (x.NextRetryAt == null || x.NextRetryAt <= now) &&
                x.DeletedAt == null)
            .OrderBy(x => x.CreatedAt) // Prioritize older automations
            .Take(batchSize)
            .ToListAsync(cancellationToken);

        var executedCount = 0;

        foreach (var automation in automations)
        {
            try
            {
                await ExecuteAutomationAsync(automation, cancellationToken);
                executedCount++;
            }
            catch (Exception ex)
            {
                // Log error and mark as failed with retry logic
                automation.Status = CrmAutomationStatus.Failed.ToString();
                automation.FailedAt = DateTimeOffset.UtcNow;
                automation.FailureReason = ex.Message;
                automation.UpdatedAt = DateTimeOffset.UtcNow;
                automation.RetryCount++;

                // Calculate next retry with exponential backoff
                if (automation.RetryCount < 5)
                {
                    var backoffSeconds = Math.Pow(2, automation.RetryCount) * 30; // 30s, 60s, 120s, 240s, 480s
                    automation.NextRetryAt = DateTimeOffset.UtcNow.AddSeconds(backoffSeconds);
                    automation.Status = CrmAutomationStatus.Pending.ToString(); // Reset to pending for retry
                }

                await _dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        return executedCount;
    }

    private async Task ExecuteAutomationAsync(CrmAutomation automation, CancellationToken cancellationToken)
    {
        // Check supervisor agent for human approval requirement
        var supervisorDecision = await _supervisorAgent.ShouldRequireHumanApprovalAsync(
            automation.TenantId,
            automation.CustomerId,
            cancellationToken);

        if (supervisorDecision.RequiresHumanApproval)
        {
            automation.Status = CrmAutomationStatus.Blocked.ToString();
            automation.FailedAt = DateTimeOffset.UtcNow;
            automation.FailureReason = $"Supervisor blocked: {supervisorDecision.Reason} - {supervisorDecision.Recommendation}";
            automation.UpdatedAt = DateTimeOffset.UtcNow;

            await _auditLogService.LogAsync(
                automation.TenantId,
                "automation_blocked",
                automationId: automation.Id,
                customerId: automation.CustomerId,
                blockReason: supervisorDecision.Reason,
                errorMessage: supervisorDecision.Recommendation,
                cancellationToken: cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        // Get workflow steps
        var workflow = await _dbContext.CrmWorkflows
            .Include(x => x.Steps)
            .FirstOrDefaultAsync(x => x.Id == automation.WorkflowId, cancellationToken);

        if (workflow is null)
        {
            automation.Status = CrmAutomationStatus.Failed.ToString();
            automation.FailedAt = DateTimeOffset.UtcNow;
            automation.FailureReason = "Workflow not found";
            automation.UpdatedAt = DateTimeOffset.UtcNow;
            return;
        }

        // Get current step
        var step = workflow.Steps
            .Where(x => x.IsActive && x.DeletedAt == null)
            .OrderBy(x => x.Order)
            .Skip(automation.CurrentStepIndex)
            .FirstOrDefault();

        if (step is null)
        {
            // No more steps, mark as completed
            automation.Status = CrmAutomationStatus.Completed.ToString();
            automation.CompletedAt = DateTimeOffset.UtcNow;
            automation.UpdatedAt = DateTimeOffset.UtcNow;
            return;
        }

        // Execute step based on type
        await ExecuteStepAsync(automation, step, cancellationToken);

        // Move to next step
        automation.CurrentStepIndex++;
        automation.UpdatedAt = DateTimeOffset.UtcNow;

        // Check if there are more steps
        var nextStep = workflow.Steps
            .Where(x => x.IsActive && x.DeletedAt == null)
            .OrderBy(x => x.Order)
            .Skip(automation.CurrentStepIndex)
            .FirstOrDefault();

        if (nextStep is null)
        {
            automation.Status = CrmAutomationStatus.Completed.ToString();
            automation.CompletedAt = DateTimeOffset.UtcNow;
            automation.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task ExecuteStepAsync(CrmAutomation automation, CrmWorkflowStep step, CancellationToken cancellationToken)
    {
        // Create execution record
        var execution = new CrmAutomationExecution
        {
            Id = Guid.NewGuid(),
            TenantId = automation.TenantId,
            AutomationId = automation.Id,
            WorkflowStepId = step.Id,
            Status = "running",
            StepType = step.Type,
            StartedAt = DateTimeOffset.UtcNow,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.CrmAutomationExecutions.Add(execution);
        await _dbContext.SaveChangesAsync(cancellationToken);

        try
        {
            // Execute based on step type
            switch (step.Type.ToLowerInvariant())
            {
                case "delay":
                    await ExecuteDelayStepAsync(step, automation, cancellationToken);
                    break;
                case "message":
                    await ExecuteMessageStepAsync(step, automation, cancellationToken);
                    break;
                case "condition":
                    await ExecuteConditionStepAsync(step, automation, cancellationToken);
                    break;
                default:
                    throw new InvalidOperationException($"Unknown step type: {step.Type}");
            }

            execution.Status = CrmExecutionStatus.Completed.ToString();
            execution.CompletedAt = DateTimeOffset.UtcNow;
            execution.Duration = execution.CompletedAt - execution.StartedAt;
        }
        catch (Exception ex)
        {
            execution.Status = CrmExecutionStatus.Failed.ToString();
            execution.ErrorMessage = ex.Message;
            execution.CompletedAt = DateTimeOffset.UtcNow;
            execution.Duration = execution.CompletedAt - execution.StartedAt;
            throw;
        }

        execution.UpdatedAt = DateTimeOffset.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task ExecuteDelayStepAsync(CrmWorkflowStep step, CrmAutomation automation, CancellationToken cancellationToken)
    {
        // Parse delay from configuration
        var delayMinutes = 0;
        if (!string.IsNullOrWhiteSpace(step.Configuration))
        {
            var config = System.Text.Json.JsonDocument.Parse(step.Configuration);
            if (config.RootElement.TryGetProperty("delayMinutes", out var delayProp))
            {
                delayMinutes = delayProp.GetInt32();
            }
        }

        if (delayMinutes > 0)
        {
            automation.NextRetryAt = DateTimeOffset.UtcNow.AddMinutes(delayMinutes);
        }
    }

    private async Task ExecuteMessageStepAsync(CrmWorkflowStep step, CrmAutomation automation, CancellationToken cancellationToken)
    {
        // Get customer
        var customer = await _dbContext.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == automation.CustomerId, cancellationToken);

        if (customer is null)
        {
            throw new InvalidOperationException("Customer not found");
        }

        // Get message template from configuration
        var templateId = Guid.Empty;
        if (!string.IsNullOrWhiteSpace(step.Configuration))
        {
            var config = System.Text.Json.JsonDocument.Parse(step.Configuration);
            if (config.RootElement.TryGetProperty("templateId", out var templateProp))
            {
                templateId = templateProp.GetGuid();
            }
        }

        if (templateId == Guid.Empty)
        {
            throw new InvalidOperationException("Message template not specified");
        }

        var template = await _dbContext.CrmMessageTemplates
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == templateId && x.TenantId == automation.TenantId, cancellationToken);

        if (template is null)
        {
            throw new InvalidOperationException("Message template not found");
        }

        // Check consent for the channel
        var channel = template.Channel.ToLowerInvariant();
        var canSend = channel switch
        {
            "whatsapp" => await _consentService.CanSendWhatsappAsync(automation.TenantId, automation.CustomerId, cancellationToken),
            "email" => await _consentService.CanSendEmailAsync(automation.TenantId, automation.CustomerId, cancellationToken),
            "sms" => await _consentService.CanSendSmsAsync(automation.TenantId, automation.CustomerId, cancellationToken),
            _ => true
        };

        if (!canSend)
        {
            await _auditLogService.LogAsync(
                automation.TenantId,
                "message_blocked",
                automationId: automation.Id,
                workflowStepId: step.Id,
                customerId: automation.CustomerId,
                channel: channel,
                blockReason: "consent_denied",
                cancellationToken: cancellationToken);
            throw new InvalidOperationException("Customer consent denied for this channel");
        }

        // Check silence window
        var canSendNow = await _silenceWindowService.CanSendAsync(automation.TenantId, cancellationToken);
        if (!canSendNow)
        {
            await _auditLogService.LogAsync(
                automation.TenantId,
                "message_blocked",
                automationId: automation.Id,
                workflowStepId: step.Id,
                customerId: automation.CustomerId,
                channel: channel,
                blockReason: "silence_window",
                cancellationToken: cancellationToken);
            throw new InvalidOperationException("Outside allowed sending hours");
        }

        // Validate and render template
        var variables = new Dictionary<string, object>
        {
            { "customerName", customer.Name },
            { "customerId", customer.Id }
        };

        var (isValid, errorMessage, preview) = await _templateValidationService.ValidateAndRenderAsync(
            automation.TenantId, templateId, variables, cancellationToken);

        if (!isValid)
        {
            await _auditLogService.LogAsync(
                automation.TenantId,
                "template_invalid",
                automationId: automation.Id,
                workflowStepId: step.Id,
                customerId: automation.CustomerId,
                channel: channel,
                errorMessage: errorMessage,
                cancellationToken: cancellationToken);
            throw new InvalidOperationException($"Template validation failed: {errorMessage}");
        }

        // Log message rendered
        await _auditLogService.LogAsync(
            automation.TenantId,
            "message_rendered",
            automationId: automation.Id,
            workflowStepId: step.Id,
            customerId: automation.CustomerId,
            channel: channel,
            messagePreview: preview,
            cancellationToken: cancellationToken);

        // TODO: Send message via WhatsApp/Email/SMS
        // This will be implemented when we add the provider pattern

        // For now, just log that message would be sent
        System.Console.WriteLine($"[CRM] Would send {template.Channel} message to customer {customer.Name}: {template.Subject}");
    }

    private async Task ExecuteConditionStepAsync(CrmWorkflowStep step, CrmAutomation automation, CancellationToken cancellationToken)
    {
        // Evaluate condition from configuration
        // This will be implemented when we add more complex workflow logic
        // For now, just skip the step
    }
}
