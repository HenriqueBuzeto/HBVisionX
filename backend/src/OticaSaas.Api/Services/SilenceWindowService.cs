using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public sealed class SilenceWindowService
{
    private readonly AppDbContext _dbContext;

    public SilenceWindowService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> CanSendAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var features = await _dbContext.TenantFeatures
            .FirstOrDefaultAsync(x => x.TenantId == tenantId, cancellationToken);

        if (features is null)
            return true; // Default: allow if no config

        var now = DateTimeOffset.UtcNow;
        var localTime = now.ToLocalTime();

        // Check if current time is within allowed hours
        if (!IsWithinAllowedHours(localTime, features.AllowedStartTime, features.AllowedEndTime))
            return false;

        // Check if Sunday is allowed
        if (localTime.DayOfWeek == DayOfWeek.Sunday && !features.AllowSunday)
            return false;

        // Check if holidays are allowed (simplified - would need holiday calendar)
        if (!features.AllowHolidays && IsHoliday(localTime))
            return false;

        return true;
    }

    private bool IsWithinAllowedHours(DateTimeOffset localTime, string? startTime, string? endTime)
    {
        if (string.IsNullOrEmpty(startTime) || string.IsNullOrEmpty(endTime))
            return true; // No time restriction

        if (!TimeSpan.TryParse(startTime, out var start) || !TimeSpan.TryParse(endTime, out var end))
            return true; // Invalid format, allow

        var currentTime = localTime.TimeOfDay;

        if (start <= end)
        {
            // Same day range (e.g., 09:00 to 18:00)
            return currentTime >= start && currentTime <= end;
        }
        else
        {
            // Overnight range (e.g., 18:00 to 09:00)
            return currentTime >= start || currentTime <= end;
        }
    }

    private bool IsHoliday(DateTimeOffset date)
    {
        // Simplified holiday check - in production, use a holiday calendar service
        // For now, only block on fixed holidays
        var month = date.Month;
        var day = date.Day;

        // Brazil major holidays (simplified)
        if (month == 1 && day == 1) return true; // New Year
        if (month == 4 && day == 21) return true; // Tiradentes
        if (month == 5 && day == 1) return true; // Labor Day
        if (month == 9 && day == 7) return true; // Independence Day
        if (month == 10 && day == 12) return true; // Children's Day
        if (month == 11 && day == 2) return true; // All Souls Day
        if (month == 11 && day == 15) return true; // Republic Day
        if (month == 12 && day == 25) return true; // Christmas

        return false;
    }
}
