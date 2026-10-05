using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Security;
using OticaSaas.Api.Services;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/prescriptions")]
public sealed class PrescriptionsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AuditLogService _audit;

    public PrescriptionsController(AppDbContext db, AuditLogService audit)
    {
        _db = db;
        _audit = audit;
    }

    [HttpPost]
    public async Task<IActionResult> CreatePrescription([FromBody] CreatePrescriptionDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var prescription = new Prescription
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = dto.CustomerId,
            DoctorId = dto.DoctorId,
            ExamDate = dto.ExamDate,
            ExpiryDate = dto.ExpiryDate,
            OdSpherical = dto.OdSpherical,
            OdCylinder = dto.OdCylinder,
            OdAxis = dto.OdAxis,
            OdAddition = dto.OdAddition,
            OdPrism = dto.OdPrism,
            OeSpherical = dto.OeSpherical,
            OeCylinder = dto.OeCylinder,
            OeAxis = dto.OeAxis,
            OeAddition = dto.OeAddition,
            OePrism = dto.OePrism,
            DnpOd = dto.DnpOd,
            DnpOe = dto.DnpOe,
            HeightOd = dto.HeightOd,
            HeightOe = dto.HeightOe,
            Notes = dto.Notes,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId
        };

        try
        {
            prescription.Validate();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }

        _db.Prescriptions.Add(prescription);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "prescription.created", "Prescription", prescription.Id, userId, dto.BranchId,
            after: new { prescription.Id, prescription.CustomerId, prescription.DoctorId }, cancellationToken: cancellationToken);

        return Ok(prescription);
    }

    [HttpGet]
    public async Task<IActionResult> GetPrescriptions(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var prescriptions = await _db.Prescriptions
            .Where(p => p.TenantId == tenantId && p.DeletedAt == null)
            .ToListAsync(cancellationToken);
        return Ok(prescriptions);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetPrescription(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var prescription = await _db.Prescriptions
            .FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);
        if (prescription == null) return NotFound();
        return Ok(prescription);
    }
}

public sealed class CreatePrescriptionDto
{
    public Guid BranchId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid DoctorId { get; set; }
    public DateTime ExamDate { get; set; }
    public DateTime? ExpiryDate { get; set; }

    // Right Eye
    public decimal? OdSpherical { get; set; }
    public decimal? OdCylinder { get; set; }
    public int? OdAxis { get; set; }
    public decimal? OdAddition { get; set; }
    public decimal? OdPrism { get; set; }

    // Left Eye
    public decimal? OeSpherical { get; set; }
    public decimal? OeCylinder { get; set; }
    public int? OeAxis { get; set; }
    public decimal? OeAddition { get; set; }
    public decimal? OePrism { get; set; }

    // DNP & Altura
    public decimal? DnpOd { get; set; }
    public decimal? DnpOe { get; set; }
    public decimal? HeightOd { get; set; }
    public decimal? HeightOe { get; set; }

    public string? Notes { get; set; }
}
