using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Common;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/customer")]
public sealed class CustomerMobileController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public CustomerMobileController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    private (Guid customerId, Guid tenantId) GetCurrentCustomerAndTenant()
    {
        var subClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var tenantClaim = User.FindFirst("tenant_id")?.Value;

        if (string.IsNullOrEmpty(subClaim) || string.IsNullOrEmpty(tenantClaim))
            throw new UnauthorizedAccessException();

        return (Guid.Parse(subClaim), Guid.Parse(tenantClaim));
    }

    private async Task<List<Guid>> GetAllowedCustomerIdsAsync(Guid customerId, Guid tenantId, CancellationToken cancellationToken)
    {
        var allowed = new List<Guid> { customerId };
        var dependentIds = await _dbContext.CustomerDependents
            .Where(x => x.TenantId == tenantId && x.ResponsibleCustomerId == customerId)
            .Select(x => x.DependentCustomerId)
            .ToListAsync(cancellationToken);
        allowed.AddRange(dependentIds);
        return allowed;
    }

    private static string GenerateRandomAlphanumeric(int length)
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var result = new StringBuilder(length);
        using var rng = RandomNumberGenerator.Create();
        var bytes = new byte[length];
        rng.GetBytes(bytes);
        foreach (var b in bytes)
        {
            result.Append(chars[b % chars.Length]);
        }
        return result.ToString();
    }

    // ==========================================
    // APPOINTMENTS
    // ==========================================

    [HttpPost("appointments")]
    [Authorize(Roles = "customer")]
    public async Task<IActionResult> CreateAppointment([FromBody] CreateAppointmentRequest request, CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();
        var allowedIds = await GetAllowedCustomerIdsAsync(customerId, tenantId, cancellationToken);

        var targetCustomerId = request.CustomerId ?? customerId;
        if (!allowedIds.Contains(targetCustomerId))
        {
            return Forbid("Acesso não autorizado para o cliente selecionado.");
        }

        if (request.ScheduledAt <= DateTimeOffset.UtcNow)
        {
            return BadRequest("Não é permitido agendar consultas no passado.");
        }

        var branch = await _dbContext.Branches
            .FirstOrDefaultAsync(b => b.Id == request.BranchId && b.TenantId == tenantId, cancellationToken);

        if (branch == null)
        {
            return NotFound("Filial não encontrada.");
        }

        // Capacity validation
        var totalExisting = await _dbContext.CustomerAppointments
            .CountAsync(x => x.BranchId == request.BranchId && x.ScheduledAt == request.ScheduledAt && x.Status != "cancelled" && x.TenantId == tenantId, cancellationToken);

        if (totalExisting >= branch.MaxAppointmentsPerSlot)
        {
            return BadRequest("Capacidade esgotada para este horário.");
        }

        var appointment = new CustomerAppointment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = targetCustomerId,
            BranchId = request.BranchId,
            DoctorId = request.DoctorId,
            AppointmentType = request.AppointmentType ?? "exam",
            ScheduledAt = request.ScheduledAt,
            DurationMinutes = request.DurationMinutes > 0 ? request.DurationMinutes : branch.AppointmentSlotMinutes,
            Status = "scheduled",
            Notes = request.Notes,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.CustomerAppointments.Add(appointment);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(appointment);
    }

    [HttpGet("appointments")]
    [Authorize(Roles = "customer")]
    public async Task<IActionResult> GetAppointments(CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();
        var allowedIds = await GetAllowedCustomerIdsAsync(customerId, tenantId, cancellationToken);

        var appointments = await _dbContext.CustomerAppointments
            .AsNoTracking()
            .Include(a => a.Branch)
            .Include(a => a.Doctor)
            .Where(a => allowedIds.Contains(a.CustomerId) && a.TenantId == tenantId)
            .OrderByDescending(a => a.ScheduledAt)
            .ToListAsync(cancellationToken);

        return Ok(appointments);
    }

    [HttpPut("appointments/{id}/reschedule")]
    [Authorize(Roles = "customer")]
    public async Task<IActionResult> RescheduleAppointment(Guid id, [FromBody] RescheduleAppointmentRequest request, CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();
        var allowedIds = await GetAllowedCustomerIdsAsync(customerId, tenantId, cancellationToken);

        var appointment = await _dbContext.CustomerAppointments
            .FirstOrDefaultAsync(a => a.Id == id && a.TenantId == tenantId, cancellationToken);

        if (appointment == null) return NotFound("Agendamento não encontrado.");

        if (!allowedIds.Contains(appointment.CustomerId))
        {
            return Forbid();
        }

        if (request.NewScheduledAt <= DateTimeOffset.UtcNow)
        {
            return BadRequest("Não é permitido agendar consultas no passado.");
        }

        var branch = await _dbContext.Branches.FindAsync(new object[] { appointment.BranchId }, cancellationToken);
        if (branch == null) return NotFound("Filial não encontrada.");

        // Reschedule limit window check
        if (appointment.ScheduledAt.AddHours(-branch.MinRescheduleHours) < DateTimeOffset.UtcNow)
        {
            return BadRequest("Horário limite para reagendamento expirou.");
        }

        // Capacity validation
        var totalExisting = await _dbContext.CustomerAppointments
            .CountAsync(x => x.BranchId == appointment.BranchId && x.ScheduledAt == request.NewScheduledAt && x.Status != "cancelled" && x.TenantId == tenantId, cancellationToken);

        if (totalExisting >= branch.MaxAppointmentsPerSlot)
        {
            return BadRequest("Capacidade esgotada para este horário.");
        }

        appointment.ScheduledAt = request.NewScheduledAt;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(appointment);
    }

    [HttpPost("appointments/{id}/cancel")]
    [Authorize(Roles = "customer")]
    public async Task<IActionResult> CancelAppointment(Guid id, [FromBody] CancelAppointmentRequest request, CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();
        var allowedIds = await GetAllowedCustomerIdsAsync(customerId, tenantId, cancellationToken);

        var appointment = await _dbContext.CustomerAppointments
            .FirstOrDefaultAsync(a => a.Id == id && a.TenantId == tenantId, cancellationToken);

        if (appointment == null) return NotFound("Agendamento não encontrado.");

        if (!allowedIds.Contains(appointment.CustomerId))
        {
            return Forbid();
        }

        appointment.Status = "cancelled";
        appointment.CancelledAt = DateTimeOffset.UtcNow;
        appointment.CancelledByCustomerId = customerId;
        appointment.CancellationReason = request.Reason;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(appointment);
    }

    // ==========================================
    // PUSH NOTIFICATIONS
    // ==========================================

    [HttpPost("push-subscriptions")]
    [Authorize(Roles = "customer")]
    public async Task<IActionResult> RegisterPushSubscription([FromBody] PushSubscriptionRequest request, CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();

        if (string.IsNullOrWhiteSpace(request.Endpoint))
        {
            return BadRequest("Endpoint inválido.");
        }

        var account = await _dbContext.CustomerPortalAccounts
            .FirstOrDefaultAsync(a => a.CustomerId == customerId && a.TenantId == tenantId, cancellationToken);

        if (account == null) return Unauthorized();

        // Deduplication by Endpoint
        var existing = await _dbContext.PushSubscriptions
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Endpoint == request.Endpoint, cancellationToken);

        if (existing != null)
        {
            existing.IsActive = true;
            existing.LastUsedAt = DateTimeOffset.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
            return Ok(existing);
        }

        var userAgent = HttpContext.Request.Headers["User-Agent"].ToString() ?? "Unknown";

        var subscription = new PushSubscription
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerPortalAccountId = account.Id,
            Endpoint = request.Endpoint,
            P256dh = request.P256dh,
            Auth = request.Auth,
            IsActive = true,
            UserAgent = userAgent,
            DeviceType = request.DeviceType ?? "unknown",
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.PushSubscriptions.Add(subscription);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(subscription);
    }

    [HttpDelete("push-subscriptions/{id}")]
    [Authorize(Roles = "customer")]
    public async Task<IActionResult> DeletePushSubscription(Guid id, CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();

        var account = await _dbContext.CustomerPortalAccounts
            .FirstOrDefaultAsync(a => a.CustomerId == customerId && a.TenantId == tenantId, cancellationToken);

        if (account == null) return Unauthorized();

        var subscription = await _dbContext.PushSubscriptions
            .FirstOrDefaultAsync(s => s.Id == id && s.CustomerPortalAccountId == account.Id && s.TenantId == tenantId, cancellationToken);

        if (subscription != null)
        {
            subscription.IsActive = false;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return Ok(new { message = "Subscrição desativada com sucesso." });
    }

    // ==========================================
    // SUPPORT CHAT
    // ==========================================

    [HttpGet("support/conversations")]
    [Authorize(Roles = "customer")]
    public async Task<IActionResult> GetConversations(CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();

        var conversations = await _dbContext.CustomerSupportConversations
            .AsNoTracking()
            .Where(c => c.CustomerId == customerId && c.TenantId == tenantId)
            .OrderByDescending(c => c.LastMessageAt)
            .ToListAsync(cancellationToken);

        return Ok(conversations);
    }

    [HttpPost("support/conversations")]
    [Authorize(Roles = "customer")]
    public async Task<IActionResult> CreateConversation(CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();

        var conversation = new CustomerSupportConversation
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            Status = "open",
            LastMessageAt = DateTimeOffset.UtcNow,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.CustomerSupportConversations.Add(conversation);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(conversation);
    }

    [HttpGet("support/conversations/{id}")]
    [Authorize(Roles = "customer")]
    public async Task<IActionResult> GetConversationDetails(Guid id, CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();

        var conversation = await _dbContext.CustomerSupportConversations
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId, cancellationToken);

        if (conversation == null) return NotFound("Conversa não encontrada.");

        if (conversation.CustomerId != customerId)
        {
            return Forbid();
        }

        var messages = await _dbContext.CustomerSupportMessages
            .AsNoTracking()
            .Where(m => m.ConversationId == id && m.TenantId == tenantId)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            Conversation = conversation,
            Messages = messages
        });
    }

    [HttpPost("support/conversations/{id}/messages")]
    [Authorize(Roles = "customer")]
    public async Task<IActionResult> SendChatMessage(Guid id, [FromBody] SendChatMessageRequest request, CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();

        var conversation = await _dbContext.CustomerSupportConversations
            .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId, cancellationToken);

        if (conversation == null) return NotFound("Conversa não encontrada.");

        if (conversation.CustomerId != customerId)
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(request.MessageText))
        {
            return BadRequest("Texto da mensagem é obrigatório.");
        }

        var message = new CustomerSupportMessage
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ConversationId = id,
            Sender = "customer",
            MessageText = request.MessageText,
            CreatedAt = DateTimeOffset.UtcNow
        };

        conversation.LastMessageAt = DateTimeOffset.UtcNow;
        conversation.Status = "waiting_staff";

        _dbContext.CustomerSupportMessages.Add(message);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(message);
    }

    // ==========================================
    // QR CODE PORTAL
    // ==========================================

    [HttpGet("profile/qr-code")]
    [Authorize(Roles = "customer")]
    public async Task<IActionResult> GetQrCode(CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();

        var account = await _dbContext.CustomerPortalAccounts
            .FirstOrDefaultAsync(a => a.CustomerId == customerId && a.TenantId == tenantId, cancellationToken);

        if (account == null) return Unauthorized();

        if (string.IsNullOrEmpty(account.PersonalQrCode))
        {
            account.PersonalQrCode = "CUST-" + GenerateRandomAlphanumeric(12);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return Ok(new { QrCode = account.PersonalQrCode });
    }

    // ==========================================
    // ADMIN QR RESOLUTION
    // ==========================================

    [HttpPost("/api/admin/customer/resolve-qr")]
    [Authorize] // Admin Auth
    public async Task<IActionResult> ResolveQrCode([FromBody] ResolveQrRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.QrCode))
        {
            return BadRequest("Código QR é obrigatório.");
        }

        var account = await _dbContext.CustomerPortalAccounts
            .Include(a => a.Customer)
            .FirstOrDefaultAsync(a => a.PersonalQrCode == request.QrCode, cancellationToken);

        if (account == null)
        {
            return NotFound("Código QR não reconhecido.");
        }

        // Return Customer details to admin
        return Ok(new
        {
            CustomerId = account.CustomerId,
            Name = account.Customer?.Name,
            Email = account.Email,
            TenantId = account.TenantId
        });
    }
}

public sealed class CreateAppointmentRequest
{
    public Guid? CustomerId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? DoctorId { get; set; }
    public string? AppointmentType { get; set; }
    public DateTimeOffset ScheduledAt { get; set; }
    public int DurationMinutes { get; set; }
    public string? Notes { get; set; }
}

public sealed class RescheduleAppointmentRequest
{
    public DateTimeOffset NewScheduledAt { get; set; }
}

public sealed class CancelAppointmentRequest
{
    public string? Reason { get; set; }
}

public sealed class PushSubscriptionRequest
{
    public string Endpoint { get; set; } = string.Empty;
    public string P256dh { get; set; } = string.Empty;
    public string Auth { get; set; } = string.Empty;
    public string? DeviceType { get; set; }
}

public sealed class SendChatMessageRequest
{
    public string MessageText { get; set; } = string.Empty;
}

public sealed class ResolveQrRequest
{
    public string QrCode { get; set; } = string.Empty;
}
