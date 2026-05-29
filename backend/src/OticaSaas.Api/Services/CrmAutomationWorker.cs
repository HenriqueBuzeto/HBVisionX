using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Enums;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public sealed class CrmAutomationWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CrmAutomationWorker> _logger;

    public CrmAutomationWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<CrmAutomationWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("CRM Automation Worker started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var crmService = scope.ServiceProvider.GetRequiredService<CrmService>();
                var campaignService = scope.ServiceProvider.GetRequiredService<CampaignService>();
                var playbookService = scope.ServiceProvider.GetRequiredService<PlaybookService>();

                // Process automations
                await crmService.ExecutePendingAutomationsAsync(50, stoppingToken);

                // Process active campaigns
                await ProcessActiveCampaignsAsync(campaignService, 50, stoppingToken);

                // Process playbooks
                await playbookService.ProcessPlaybooksAsync(stoppingToken);

                _logger.LogInformation("CRM Automation Worker cycle completed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao executar ciclo do orquestrador CRM");
            }

            // Wait 30 seconds before next check
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }

        _logger.LogInformation("CRM Automation Worker parado.");
    }

    private async Task<int> ProcessActiveCampaignsAsync(
        CampaignService campaignService,
        int batchSize,
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Get active campaigns
        var activeCampaigns = await dbContext.CrmCampaigns
            .AsNoTracking()
            .Where(x =>
                x.Status == CrmAutomationStatus.Active.ToString() &&
                (x.StartDate == null || x.StartDate <= DateTimeOffset.UtcNow) &&
                (x.EndDate == null || x.EndDate >= DateTimeOffset.UtcNow))
            .Select(x => new { x.Id, x.TenantId })
            .ToListAsync(cancellationToken);

        var totalProcessed = 0;

        foreach (var campaign in activeCampaigns)
        {
            try
            {
                var processed = await campaignService.ProcessCampaignAsync(
                    campaign.TenantId,
                    campaign.Id,
                    batchSize,
                    cancellationToken);

                totalProcessed += processed;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar campanha {CampaignId}", campaign.Id);
            }
        }

        return totalProcessed;
    }
}
