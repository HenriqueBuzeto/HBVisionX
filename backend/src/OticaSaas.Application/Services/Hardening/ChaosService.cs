using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Hardening;

public sealed class ChaosService
{
    private readonly AppDbContext _dbContext;

    public ChaosService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ChaosSimulationLog> TriggerChaosSimulationAsync(string component, string environment, CancellationToken cancellationToken)
    {
        // Safe check: Only allow in Staging/Development to prevent production outages
        if (environment.Equals("Production", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Chaos simulation is disabled in Production environment.");
        }

        var log = new ChaosSimulationLog
        {
            Id = Guid.NewGuid(),
            SimulatedComponent = component,
            Status = "triggered",
            CreatedAt = DateTimeOffset.UtcNow
        };
        _dbContext.ChaosSimulationLogs.Add(log);
        await _dbContext.SaveChangesAsync(cancellationToken);

        // Simulate components response latency or soft failures
        var duration = Random.Shared.Next(50, 300);
        log.DurationMs = duration;
        log.Status = "recovered";

        await _dbContext.SaveChangesAsync(cancellationToken);
        return log;
    }
}
