using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Enums;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public sealed class CampaignService
{
    private readonly AppDbContext _dbContext;
    private readonly CrmSupervisorAgentService _supervisorAgent;
    private readonly Services.WhatsApp.IWhatsAppProvider _whatsAppProvider;
    private readonly CustomerScoringService _customerScoringService;
    private readonly NextBestActionService _nextBestActionService;
    private readonly CrmAuditLogService _auditLogService;

    public CampaignService(
        AppDbContext dbContext,
        CrmSupervisorAgentService supervisorAgent,
        Services.WhatsApp.IWhatsAppProvider whatsAppProvider,
        CustomerScoringService customerScoringService,
        NextBestActionService nextBestActionService,
        CrmAuditLogService auditLogService)
    {
        _dbContext = dbContext;
        _supervisorAgent = supervisorAgent;
        _whatsAppProvider = whatsAppProvider;
        _customerScoringService = customerScoringService;
        _nextBestActionService = nextBestActionService;
        _auditLogService = auditLogService;
    }

    /// <summary>
    /// Creates a new campaign.
    /// </summary>
    public async Task<CrmCampaign> CreateCampaignAsync(
        Guid tenantId,
        CreateCampaignRequest request,
        CancellationToken cancellationToken = default)
    {
        var campaign = new CrmCampaign
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name,
            Description = request.Description,
            Type = request.Type,
            Status = "draft",
            SegmentId = request.SegmentId,
            MinDaysSinceLastPurchase = request.MinDaysSinceLastPurchase,
            MaxDaysSinceLastPurchase = request.MaxDaysSinceLastPurchase,
            MinLifetimeValue = request.MinLifetimeValue,
            MinRiskScore = request.MinRiskScore,
            MaxRiskScore = request.MaxRiskScore,
            HasInsurance = request.HasInsurance,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            MaxDailySends = request.MaxDailySends ?? 100,
            CooldownDaysPerCustomer = request.CooldownDaysPerCustomer ?? 30,
            RequiresHumanApproval = request.RequiresHumanApproval ?? false,
            QuietHourStart = request.QuietHourStart,
            QuietHourEnd = request.QuietHourEnd,
            MessageTemplate = request.MessageTemplate,
            UseNbaMessage = request.UseNbaMessage,
            Channel = request.Channel ?? "whatsapp",
            IdempotencyKey = request.IdempotencyKey,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.CrmCampaigns.Add(campaign);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(
            tenantId,
            "campaign_created",
            inputData: System.Text.Json.JsonSerializer.Serialize(request),
            cancellationToken: cancellationToken);

        return campaign;
    }

    /// <summary>
    /// Lists campaigns for a tenant.
    /// </summary>
    public async Task<List<CrmCampaign>> ListCampaignsAsync(
        Guid tenantId,
        string? status = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.CrmCampaigns
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId);

        if (!string.IsNullOrEmpty(status))
            query = query.Where(x => x.Status == status);

        return await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Gets a campaign by ID.
    /// </summary>
    public async Task<CrmCampaign?> GetCampaignAsync(
        Guid tenantId,
        Guid campaignId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.CrmCampaigns
            .AsNoTracking()
            .Include(x => x.Targets)
            .Include(x => x.Executions)
            .FirstOrDefaultAsync(x =>
                x.TenantId == tenantId &&
                x.Id == campaignId,
                cancellationToken);
    }

    /// <summary>
    /// Previews eligible targets for a campaign without creating them.
    /// </summary>
    public async Task<List<CampaignTargetPreview>> PreviewTargetsAsync(
        Guid tenantId,
        Guid campaignId,
        CancellationToken cancellationToken = default)
    {
        var campaign = await _dbContext.CrmCampaigns
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.TenantId == tenantId &&
                x.Id == campaignId,
                cancellationToken);

        if (campaign is null)
            throw new InvalidOperationException("Campaign not found");

        var customerIds = _dbContext.Customers
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId)
            .Select(x => x.Id)
            .ToList();

        // Get sales for all customers
        var sales = await _dbContext.Sales
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.CustomerId.HasValue && customerIds.Contains(x.CustomerId.Value))
            .ToListAsync(cancellationToken);

        var salesByCustomer = sales
            .Where(s => s.CustomerId.HasValue)
            .GroupBy(s => s.CustomerId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        var query = _dbContext.Customers
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId);

        // Apply targeting rules
        if (campaign.MinDaysSinceLastPurchase.HasValue)
        {
            var minDate = DateTimeOffset.UtcNow.AddDays(-campaign.MinDaysSinceLastPurchase.Value);
            var customersWithRecentSales = sales
                .Where(s => s.CreatedAt >= minDate)
                .Select(s => s.CustomerId)
                .Distinct()
                .ToList();

            query = query.Where(x => !customersWithRecentSales.Contains(x.Id) || !salesByCustomer.ContainsKey(x.Id));
        }

        if (campaign.MaxDaysSinceLastPurchase.HasValue)
        {
            var maxDate = DateTimeOffset.UtcNow.AddDays(-campaign.MaxDaysSinceLastPurchase.Value);
            var customersWithOldSales = sales
                .Where(s => s.CreatedAt > maxDate)
                .Select(s => s.CustomerId)
                .Distinct()
                .ToList();

            query = query.Where(x => customersWithOldSales.Contains(x.Id) || !salesByCustomer.ContainsKey(x.Id));
        }

        if (campaign.MinLifetimeValue.HasValue)
        {
            var highValueCustomers = sales
                .GroupBy(s => s.CustomerId)
                .Where(g => g.Sum(s => s.TotalAmount) >= campaign.MinLifetimeValue.Value)
                .Select(g => g.Key)
                .Distinct()
                .ToList();

            query = query.Where(x => highValueCustomers.Contains(x.Id));
        }

        if (campaign.HasInsurance == "true")
        {
            query = query.Where(x => x.InsuranceId.HasValue);
        }
        else if (campaign.HasInsurance == "false")
        {
            query = query.Where(x => !x.InsuranceId.HasValue);
        }

        var customers = await query.Take(100).ToListAsync(cancellationToken);

        // Get scores for these customers
        var ids = customers.Select(c => c.Id).ToList();
        var scores = await _dbContext.CrmCustomerScores
            .AsNoTracking()
            .Where(x => ids.Contains(x.CustomerId))
            .ToListAsync(cancellationToken);

        var scoreMap = scores.ToDictionary(x => x.CustomerId);

        var previews = new List<CampaignTargetPreview>();
        foreach (var customer in customers)
        {
            var score = scoreMap.GetValueOrDefault(customer.Id);
            if (score is not null)
            {
                if (campaign.MinRiskScore.HasValue && score.RiskScore < campaign.MinRiskScore.Value)
                    continue;
                if (campaign.MaxRiskScore.HasValue && score.RiskScore > campaign.MaxRiskScore.Value)
                    continue;
            }

            var customerSales = salesByCustomer.GetValueOrDefault(customer.Id, new List<Sale>());
            var lifetimeValue = customerSales.Sum(s => s.TotalAmount);
            var lastSale = customerSales.OrderByDescending(s => s.CreatedAt).FirstOrDefault();

            previews.Add(new CampaignTargetPreview
            {
                CustomerId = customer.Id,
                CustomerName = customer.Name,
                Phone = customer.Phone ?? customer.Whatsapp ?? string.Empty,
                LifetimeValue = score?.LifetimeValue ?? lifetimeValue,
                RiskScore = score?.RiskScore ?? 0,
                DaysSinceLastPurchase = lastSale != null
                    ? (int)(DateTimeOffset.UtcNow - lastSale.CreatedAt).TotalDays
                    : 999
            });
        }

        return previews;
    }

    /// <summary>
    /// Starts a campaign by creating targets and execution.
    /// </summary>
    public async Task<CrmCampaign> StartCampaignAsync(
        Guid tenantId,
        Guid campaignId,
        CancellationToken cancellationToken = default)
    {
        var campaign = await _dbContext.CrmCampaigns
            .FirstOrDefaultAsync(x =>
                x.TenantId == tenantId &&
                x.Id == campaignId,
                cancellationToken);

        if (campaign is null)
            throw new InvalidOperationException("Campaign not found");

        if (campaign.Status != "draft")
            throw new InvalidOperationException("Campaign is not in draft status");

        // Get eligible targets
        var previews = await PreviewTargetsAsync(tenantId, campaignId, cancellationToken);

        // Create targets
        foreach (var preview in previews)
        {
            var target = new CrmCampaignTarget
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CampaignId = campaignId,
                CustomerId = preview.CustomerId,
                Status = CampaignTargetStatus.Pending.ToString(),
                PhoneNumber = preview.Phone,
                Message = campaign.MessageTemplate
                    .Replace("{name}", preview.CustomerName)
                    .Replace("{lifetime_value}", preview.LifetimeValue.ToString("F2")),
                EstimatedValue = preview.LifetimeValue * 0.2m,
                CreatedAt = DateTimeOffset.UtcNow
            };

            _dbContext.CrmCampaignTargets.Add(target);
        }

        // Update campaign
        campaign.Status = CampaignStatus.Active.ToString();
        campaign.TotalTargets = previews.Count;
        campaign.StartedAt = DateTimeOffset.UtcNow;
        campaign.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(
            tenantId,
            "campaign_started",
            inputData: System.Text.Json.JsonSerializer.Serialize(new { campaignId, totalTargets = previews.Count }),
            cancellationToken: cancellationToken);

        return campaign;
    }

    /// <summary>
    /// Processes campaign targets (called by worker).
    /// </summary>
    public async Task<int> ProcessCampaignAsync(
        Guid tenantId,
        Guid campaignId,
        int batchSize = 50,
        CancellationToken cancellationToken = default)
    {
        var campaign = await _dbContext.CrmCampaigns
            .FirstOrDefaultAsync(x =>
                x.TenantId == tenantId &&
                x.Id == campaignId,
                cancellationToken);

        if (campaign is null || campaign.Status != CampaignStatus.Active.ToString())
            return 0;

        // Check quiet hours
        var now = DateTimeOffset.UtcNow;
        var currentHour = now.Hour;
        if (campaign.QuietHourStart.HasValue && campaign.QuietHourEnd.HasValue)
        {
            if (currentHour >= campaign.QuietHourStart.Value && currentHour < campaign.QuietHourEnd.Value)
                return 0; // In quiet hours
        }

        // Check daily send limit
        var todayStart = now.Date;
        var sentToday = await _dbContext.CrmCampaignTargets
            .CountAsync(x =>
                x.TenantId == tenantId &&
                x.CampaignId == campaignId &&
                x.SentAt.HasValue &&
                x.SentAt.Value >= todayStart,
                cancellationToken);

        if (sentToday >= campaign.MaxDailySends)
            return 0; // Daily limit reached

        // Get pending targets respecting daily limit and not currently being processed
        var remainingSends = campaign.MaxDailySends - sentToday;
        var processingTimeout = now.AddMinutes(-5); // 5 minute timeout for stuck targets
        
        var targets = await _dbContext.CrmCampaignTargets
            .Include(x => x.Customer)
            .Where(x =>
                x.TenantId == tenantId &&
                x.CampaignId == campaignId &&
                x.Status == CampaignTargetStatus.Pending.ToString() &&
                (x.NextRetryAt == null || x.NextRetryAt <= now) &&
                (x.ProcessingAt == null || x.ProcessingAt < processingTimeout))
            .Take(Math.Min(batchSize, remainingSends))
            .ToListAsync(cancellationToken);

        var processedCount = 0;
        foreach (var target in targets)
        {
            try
            {
                // Mark as processing to prevent parallel processing
                target.ProcessingAt = now;
                await _dbContext.SaveChangesAsync(cancellationToken);
                // Check cooldown
                var lastCampaignTarget = await _dbContext.CrmCampaignTargets
                    .Where(x =>
                        x.TenantId == tenantId &&
                        x.CustomerId == target.CustomerId &&
                        x.SentAt.HasValue)
                    .OrderByDescending(x => x.SentAt)
                    .FirstOrDefaultAsync(cancellationToken);

                if (lastCampaignTarget is not null)
                {
                    var daysSinceLastSend = (now - lastCampaignTarget.SentAt.Value).TotalDays;
                    if (daysSinceLastSend < campaign.CooldownDaysPerCustomer)
                    {
                        target.Status = "skipped";
                        target.SkipReason = "cooldown";
                        target.UpdatedAt = DateTimeOffset.UtcNow;
                        await _dbContext.SaveChangesAsync(cancellationToken);
                        continue;
                    }
                }

                // Check supervisor agent if required
                if (campaign.RequiresHumanApproval)
                {
                    var decision = await _supervisorAgent.ShouldRequireHumanApprovalAsync(
                        tenantId,
                        target.CustomerId,
                        cancellationToken);

                    if (decision.RequiresHumanApproval)
                    {
                        target.Status = "skipped";
                        target.SkipReason = "human_approval_required";
                        target.RequiresHumanApproval = true;
                        target.UpdatedAt = DateTimeOffset.UtcNow;
                        await _dbContext.SaveChangesAsync(cancellationToken);
                        continue;
                    }
                }

                // Determine message to send
                string messageToSend;
                if (campaign.UseNbaMessage)
                {
                    // Use Next Best Action for message decision
                    var nba = await _nextBestActionService.GetNextBestActionAsync(
                        tenantId,
                        target.CustomerId,
                        cancellationToken);

                    messageToSend = nba.Message;
                }
                else
                {
                    // Use campaign template
                    messageToSend = target.Message;
                }

                // Send message
                var result = await _whatsAppProvider.SendMessageAsync(
                    tenantId,
                    target.PhoneNumber,
                    messageToSend,
                    cancellationToken);

                if (result.Success)
                {
                    target.Status = "sent";
                    target.ExternalMessageId = result.MessageId;
                    target.SentAt = result.SentAt;
                    campaign.SentMessages++;

                    await _auditLogService.LogAsync(
                        tenantId,
                        "campaign_message_sent",
                        inputData: System.Text.Json.JsonSerializer.Serialize(new { campaignId, targetId = target.Id, customerId = target.CustomerId, message = messageToSend }),
                        cancellationToken: cancellationToken);
                }
                else
                {
                    target.Status = CampaignTargetStatus.Failed.ToString();
                    target.RetryCount++;
                    if (target.RetryCount < 3)
                    {
                        target.NextRetryAt = now.AddHours(Math.Pow(2, target.RetryCount));
                    }

                    await _auditLogService.LogAsync(
                        tenantId,
                        "campaign_message_failed",
                        inputData: System.Text.Json.JsonSerializer.Serialize(new { campaignId, targetId = target.Id, customerId = target.CustomerId, error = result.ErrorMessage }),
                        cancellationToken: cancellationToken);
                }

                target.UpdatedAt = DateTimeOffset.UtcNow;
                campaign.UpdatedAt = DateTimeOffset.UtcNow;
                processedCount++;
            }
            catch (Exception ex)
            {
                target.Status = "failed";
                target.RetryCount++;
                target.UpdatedAt = DateTimeOffset.UtcNow;
            }
            finally
            {
                // Clear processing lock
                target.ProcessingAt = null;
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        // Check if campaign is complete
        var remainingTargets = await _dbContext.CrmCampaignTargets
            .CountAsync(x =>
                x.TenantId == tenantId &&
                x.CampaignId == campaignId &&
                x.Status == CampaignTargetStatus.Pending.ToString(),
                cancellationToken);

        if (remainingTargets == 0)
        {
            campaign.Status = CampaignStatus.Completed.ToString();
            campaign.CompletedAt = DateTimeOffset.UtcNow;
            campaign.UpdatedAt = DateTimeOffset.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return processedCount;
    }

    /// <summary>
    /// Lists executions for a campaign.
    /// </summary>
    public async Task<List<CrmCampaignExecution>> ListExecutionsAsync(
        Guid tenantId,
        Guid campaignId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.CrmCampaignExecutions
            .AsNoTracking()
            .Where(x =>
                x.TenantId == tenantId &&
                x.CampaignId == campaignId)
            .OrderByDescending(x => x.StartedAt)
            .ToListAsync(cancellationToken);
    }
}

public sealed class CreateCampaignRequest
{
    [Required(ErrorMessage = "Nome da campanha é obrigatório")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "Nome deve ter entre 3 e 200 caracteres")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Descrição não pode exceder 1000 caracteres")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Tipo da campanha é obrigatório")]
    [RegularExpression("^(custom|birthday|reactivation|promotion)$", ErrorMessage = "Tipo deve ser custom, birthday, reactivation ou promotion")]
    public string Type { get; set; } = "custom";

    [StringLength(100, ErrorMessage = "SegmentId não pode exceder 100 caracteres")]
    public string? SegmentId { get; set; }

    [Range(0, 3650, ErrorMessage = "MinDaysSinceLastPurchase deve estar entre 0 e 3650")]
    public int? MinDaysSinceLastPurchase { get; set; }

    [Range(0, 3650, ErrorMessage = "MaxDaysSinceLastPurchase deve estar entre 0 e 3650")]
    public int? MaxDaysSinceLastPurchase { get; set; }

    [Range(0, 1000000, ErrorMessage = "MinLifetimeValue deve ser não negativo")]
    public decimal? MinLifetimeValue { get; set; }

    [Range(0, 100, ErrorMessage = "MinRiskScore deve estar entre 0 e 100")]
    public decimal? MinRiskScore { get; set; }

    [Range(0, 100, ErrorMessage = "MaxRiskScore deve estar entre 0 e 100")]
    public decimal? MaxRiskScore { get; set; }

    [RegularExpression("^(yes|no|both)$", ErrorMessage = "HasInsurance deve ser yes, no ou both")]
    public string? HasInsurance { get; set; }

    public DateTimeOffset? StartDate { get; set; }

    public DateTimeOffset? EndDate { get; set; }

    [Range(1, 10000, ErrorMessage = "MaxDailySends deve estar entre 1 e 10000")]
    public int? MaxDailySends { get; set; }

    [Range(0, 365, ErrorMessage = "CooldownDaysPerCustomer deve estar entre 0 e 365")]
    public int? CooldownDaysPerCustomer { get; set; }

    public bool? RequiresHumanApproval { get; set; }

    [Range(0, 23, ErrorMessage = "QuietHourStart deve estar entre 0 e 23")]
    public int? QuietHourStart { get; set; }

    [Range(0, 23, ErrorMessage = "QuietHourEnd deve estar entre 0 e 23")]
    public int? QuietHourEnd { get; set; }

    [Required(ErrorMessage = "MessageTemplate é obrigatório")]
    [StringLength(5000, MinimumLength = 1, ErrorMessage = "MessageTemplate deve ter entre 1 e 5000 caracteres")]
    public string MessageTemplate { get; set; } = string.Empty;

    public bool UseNbaMessage { get; set; } = false;

    [RegularExpression("^(whatsapp|email|sms)$", ErrorMessage = "Channel deve ser whatsapp, email ou sms")]
    public string? Channel { get; set; }

    [StringLength(100, ErrorMessage = "IdempotencyKey não pode exceder 100 caracteres")]
    public string? IdempotencyKey { get; set; }
}

public sealed class CampaignTargetPreview
{
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public decimal LifetimeValue { get; set; }
    public decimal RiskScore { get; set; }
    public int DaysSinceLastPurchase { get; set; }
}
