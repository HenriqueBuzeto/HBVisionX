using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Enums;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public sealed class PlaybookService
{
    private readonly AppDbContext _dbContext;
    private readonly CrmSupervisorAgentService _supervisorAgent;
    private readonly Services.WhatsApp.IWhatsAppProvider _whatsAppProvider;
    private readonly NextBestActionService _nextBestActionService;
    private readonly CrmAuditLogService _auditLogService;

    public PlaybookService(
        AppDbContext dbContext,
        CrmSupervisorAgentService supervisorAgent,
        Services.WhatsApp.IWhatsAppProvider whatsAppProvider,
        NextBestActionService nextBestActionService,
        CrmAuditLogService auditLogService)
    {
        _dbContext = dbContext;
        _supervisorAgent = supervisorAgent;
        _whatsAppProvider = whatsAppProvider;
        _nextBestActionService = nextBestActionService;
        _auditLogService = auditLogService;
    }

    /// <summary>
    /// Creates a new playbook.
    /// </summary>
    public async Task<Domain.Entities.CrmPlaybook> CreatePlaybookAsync(
        Guid tenantId,
        CreatePlaybookRequest request,
        CancellationToken cancellationToken = default)
    {
        var playbook = new Domain.Entities.CrmPlaybook
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name,
            Description = request.Description,
            TriggerCondition = request.TriggerCondition,
            IsActive = request.IsActive ?? true,
            Priority = request.Priority ?? 0,
            CooldownDaysPerCustomer = request.CooldownDaysPerCustomer ?? 30,
            RequiresHumanApproval = request.RequiresHumanApproval ?? false,
            QuietHourStart = request.QuietHourStart,
            QuietHourEnd = request.QuietHourEnd,
            PauseOnCustomerResponse = request.PauseOnCustomerResponse ?? true,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = request.CreatedBy
        };

        _dbContext.CrmPlaybooks.Add(playbook);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(
            tenantId,
            "playbook_created",
            inputData: System.Text.Json.JsonSerializer.Serialize(request),
            cancellationToken: cancellationToken);

        return playbook;
    }

    /// <summary>
    /// Lists all playbooks for a tenant.
    /// </summary>
    public async Task<List<Domain.Entities.CrmPlaybook>> ListPlaybooksAsync(
        Guid tenantId,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.CrmPlaybooks
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Gets a specific playbook by ID.
    /// </summary>
    public async Task<Domain.Entities.CrmPlaybook?> GetPlaybookAsync(
        Guid tenantId,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.CrmPlaybooks
            .AsNoTracking()
            .Include(x => x.Steps.OrderBy(s => s.Order))
            .Where(x => x.TenantId == tenantId && x.Id == id && x.DeletedAt == null)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Enrolls a customer in a playbook.
    /// </summary>
    public async Task<Domain.Entities.CrmPlaybookEnrollment> EnrollCustomerAsync(
        Guid tenantId,
        Guid playbookId,
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        // Check if customer is already enrolled
        var existingEnrollment = await _dbContext.CrmPlaybookEnrollments
            .Where(x =>
                x.TenantId == tenantId &&
                x.PlaybookId == playbookId &&
                x.CustomerId == customerId &&
                x.Status == PlaybookStatus.Active.ToString())
            .FirstOrDefaultAsync(cancellationToken);

        if (existingEnrollment != null)
        {
            return existingEnrollment;
        }

        // Check cooldown
        var playbook = await _dbContext.CrmPlaybooks
            .FirstOrDefaultAsync(x => x.Id == playbookId, cancellationToken);

        if (playbook == null)
        {
            throw new InvalidOperationException("Playbook not found");
        }

        var lastEnrollment = await _dbContext.CrmPlaybookEnrollments
            .Where(x =>
                x.TenantId == tenantId &&
                x.PlaybookId == playbookId &&
                x.CustomerId == customerId)
            .OrderByDescending(x => x.EnrolledAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (lastEnrollment != null)
        {
            var cooldownEnd = lastEnrollment.EnrolledAt.AddDays(playbook.CooldownDaysPerCustomer);
            if (DateTimeOffset.UtcNow < cooldownEnd)
            {
                throw new InvalidOperationException("Customer is in cooldown period");
            }
        }

        var enrollment = new Domain.Entities.CrmPlaybookEnrollment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            PlaybookId = playbookId,
            CustomerId = customerId,
            Status = PlaybookStatus.Active.ToString(),
            CurrentStepIndex = 0,
            EnrolledAt = DateTimeOffset.UtcNow,
            StartedAt = DateTimeOffset.UtcNow,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.CrmPlaybookEnrollments.Add(enrollment);
        playbook.TotalEnrollments++;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return enrollment;
    }

    /// <summary>
    /// Lists all enrollments for a playbook.
    /// </summary>
    public async Task<List<Domain.Entities.CrmPlaybookEnrollment>> ListEnrollmentsAsync(
        Guid tenantId,
        Guid playbookId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.CrmPlaybookEnrollments
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.StepExecutions)
            .Where(x => x.TenantId == tenantId && x.PlaybookId == playbookId)
            .OrderByDescending(x => x.EnrolledAt)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Processes active playbook enrollments.
    /// </summary>
    public async Task ProcessPlaybooksAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;

        // Get active enrollments that need processing
        var enrollments = await _dbContext.CrmPlaybookEnrollments
            .Include(x => x.Playbook)
            .Include(x => x.Customer)
            .Include(x => x.StepExecutions)
            .Where(x =>
                x.Status == PlaybookStatus.Active.ToString() &&
                !x.CustomerResponded &&
                x.Playbook.IsActive)
            .ToListAsync(cancellationToken);

        foreach (var enrollment in enrollments)
        {
            await ProcessEnrollmentAsync(enrollment, now, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task ProcessEnrollmentAsync(
        Domain.Entities.CrmPlaybookEnrollment enrollment,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var playbook = enrollment.Playbook;

        // Check quiet hours
        if (playbook.QuietHourStart.HasValue && playbook.QuietHourEnd.HasValue)
        {
            var currentHour = now.Hour;
            if (currentHour >= playbook.QuietHourStart && currentHour < playbook.QuietHourEnd)
            {
                return; // Skip during quiet hours
            }
        }

        // Check if customer has responded
        if (playbook.PauseOnCustomerResponse && enrollment.CustomerResponded)
        {
            enrollment.Status = PlaybookStatus.Paused.ToString();
            enrollment.PausedAt = now;
            enrollment.PauseReason = "customer_responded";
            return;
        }

        // Get current step
        var steps = await _dbContext.CrmPlaybookSteps
            .Where(x => x.PlaybookId == enrollment.PlaybookId && x.IsActive)
            .OrderBy(x => x.Order)
            .ToListAsync(cancellationToken);

        if (enrollment.CurrentStepIndex >= steps.Count)
        {
            enrollment.Status = PlaybookStatus.Completed.ToString();
            enrollment.CompletedAt = now;
            playbook.CompletedEnrollments++;
            return;
        }

        var currentStep = steps[enrollment.CurrentStepIndex];

        // Check if step is due (DayOffset days from enrollment)
        var stepDueDate = enrollment.EnrolledAt.AddDays(currentStep.DayOffset);
        if (now < stepDueDate)
        {
            return; // Not due yet
        }

        // Check if step already executed
        var existingExecution = enrollment.StepExecutions
            .FirstOrDefault(x => x.StepId == currentStep.Id);

        if (existingExecution != null && existingExecution.Status != PlaybookExecutionStatus.Pending.ToString())
        {
            enrollment.CurrentStepIndex++;
            return; // Already executed, move to next step
        }

        // Execute step
        await ExecuteStepAsync(enrollment, currentStep, now, cancellationToken);
    }

    private async Task ExecuteStepAsync(
        Domain.Entities.CrmPlaybookEnrollment enrollment,
        Domain.Entities.CrmPlaybookStep step,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var tenantId = enrollment.TenantId;
        var customerId = enrollment.CustomerId;

        // Check supervisor agent if required
        if (enrollment.Playbook.RequiresHumanApproval)
        {
            var decision = await _supervisorAgent.ShouldRequireHumanApprovalAsync(
                tenantId,
                customerId,
                cancellationToken);

            if (decision.RequiresHumanApproval)
            {
                enrollment.Status = PlaybookStatus.Paused.ToString();
                enrollment.PausedAt = now;
                enrollment.PauseReason = "human_approval_required";
                return;
            }
        }

        // Handle different step types
        switch (step.Type.ToLower())
        {
            case "message":
                await ExecuteMessageStepAsync(enrollment, step, now, cancellationToken);
                break;
            case "human_handoff":
                await ExecuteHumanHandoffStepAsync(enrollment, step, now, cancellationToken);
                break;
            case "delay":
                // Just mark as scheduled, will be processed later
                break;
            default:
                // Unknown step type, skip
                break;
        }

        enrollment.CurrentStepIndex++;
    }

    private async Task ExecuteMessageStepAsync(
        Domain.Entities.CrmPlaybookEnrollment enrollment,
        Domain.Entities.CrmPlaybookStep step,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var tenantId = enrollment.TenantId;
        var customerId = enrollment.CustomerId;

        // Get playbook for quiet hours check
        var playbook = await _dbContext.CrmPlaybooks
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == enrollment.PlaybookId, cancellationToken);

        // Get customer phone
        var customer = await _dbContext.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == customerId, cancellationToken);

        if (customer == null || string.IsNullOrEmpty(customer.Phone))
        {
            return;
        }

        // Determine message to send
        string messageToSend;
        if (step.UseNbaMessage)
        {
            var nba = await _nextBestActionService.GetNextBestActionAsync(
                tenantId,
                customerId,
                cancellationToken);
            messageToSend = nba.Message;
        }
        else
        {
            messageToSend = step.MessageTemplate ?? string.Empty;
        }

        // Check quiet hours
        var currentHour = now.Hour;
        if (playbook != null && playbook.QuietHourStart.HasValue && playbook.QuietHourEnd.HasValue)
        {
            if (currentHour >= playbook.QuietHourStart.Value && currentHour < playbook.QuietHourEnd.Value)
            {
                // Skip due to quiet hours
                var skippedExecution = new Domain.Entities.CrmPlaybookStepExecution
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    EnrollmentId = enrollment.Id,
                    StepId = step.Id,
                    Status = "skipped",
                    Message = messageToSend,
                    PhoneNumber = customer.Phone,
                    CreatedAt = now
                };
                _dbContext.CrmPlaybookStepExecutions.Add(skippedExecution);
                await _dbContext.SaveChangesAsync(cancellationToken);
                return;
            }
        }

        // Send message
        var result = await _whatsAppProvider.SendMessageAsync(
            tenantId,
            customer.Phone,
            messageToSend,
            cancellationToken);

        // Create step execution
        var execution = new Domain.Entities.CrmPlaybookStepExecution
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EnrollmentId = enrollment.Id,
            StepId = step.Id,
            Status = result.Success ? PlaybookExecutionStatus.Sent.ToString() : PlaybookExecutionStatus.Failed.ToString(),
            Message = messageToSend,
            PhoneNumber = customer.Phone,
            ExternalMessageId = result.MessageId,
            SentAt = result.SentAt,
            CreatedAt = now
        };

        _dbContext.CrmPlaybookStepExecutions.Add(execution);
        await _dbContext.SaveChangesAsync(cancellationToken);

        // Log step execution
        if (result.Success)
        {
            await _auditLogService.LogAsync(
                enrollment.TenantId,
                "playbook_step_sent",
                inputData: System.Text.Json.JsonSerializer.Serialize(new { playbookId = enrollment.PlaybookId, enrollmentId = enrollment.Id, stepId = step.Id, customerId = enrollment.CustomerId, message = messageToSend }),
                cancellationToken: cancellationToken);
        }
        else
        {
            await _auditLogService.LogAsync(
                enrollment.TenantId,
                "playbook_step_failed",
                inputData: System.Text.Json.JsonSerializer.Serialize(new { playbookId = enrollment.PlaybookId, enrollmentId = enrollment.Id, stepId = step.Id, customerId = enrollment.CustomerId, error = result.ErrorMessage }),
                cancellationToken: cancellationToken);
        }
    }

    private async Task ExecuteHumanHandoffStepAsync(
        Domain.Entities.CrmPlaybookEnrollment enrollment,
        Domain.Entities.CrmPlaybookStep step,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var execution = new Domain.Entities.CrmPlaybookStepExecution
        {
            Id = Guid.NewGuid(),
            TenantId = enrollment.TenantId,
            EnrollmentId = enrollment.Id,
            StepId = step.Id,
            Status = PlaybookExecutionStatus.Pending.ToString(),
            RequiresHumanAction = true,
            CreatedAt = now
        };

        _dbContext.CrmPlaybookStepExecutions.Add(execution);

        enrollment.Status = PlaybookStatus.Paused.ToString();
        enrollment.PausedAt = now;
        enrollment.PauseReason = "human_handoff_required";
    }
}

public sealed class CreatePlaybookRequest
{
    [Required(ErrorMessage = "Nome do playbook é obrigatório")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "Nome deve ter entre 3 e 200 caracteres")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Descrição não pode exceder 1000 caracteres")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "TriggerCondition é obrigatório")]
    [StringLength(500, MinimumLength = 1, ErrorMessage = "TriggerCondition deve ter entre 1 e 500 caracteres")]
    public string TriggerCondition { get; set; } = string.Empty;

    public bool? IsActive { get; set; }

    [Range(0, 100, ErrorMessage = "Priority deve estar entre 0 e 100")]
    public int? Priority { get; set; }

    [Range(0, 365, ErrorMessage = "CooldownDaysPerCustomer deve estar entre 0 e 365")]
    public int? CooldownDaysPerCustomer { get; set; }

    public bool? RequiresHumanApproval { get; set; }

    [Range(0, 23, ErrorMessage = "QuietHourStart deve estar entre 0 e 23")]
    public int? QuietHourStart { get; set; }

    [Range(0, 23, ErrorMessage = "QuietHourEnd deve estar entre 0 e 23")]
    public int? QuietHourEnd { get; set; }

    public bool? PauseOnCustomerResponse { get; set; }

    public Guid? CreatedBy { get; set; }
}
