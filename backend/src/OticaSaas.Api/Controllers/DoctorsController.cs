using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Api.Services;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/doctors")]
public sealed class DoctorsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AuditLogService _audit;

    public DoctorsController(AppDbContext db, AuditLogService audit)
    {
        _db = db;
        _audit = audit;
    }

    [HttpGet]
    [RequirePermission(Permissions.Doctors.View)]
    public async Task<IActionResult> GetDoctors(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var doctors = await _db.Doctors
            .AsNoTracking()
            .Where(d => d.TenantId == tenantId && d.DeletedAt == null)
            .OrderBy(d => d.Name)
            .ToListAsync(cancellationToken);
        return Ok(doctors);
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(Permissions.Doctors.View)]
    public async Task<IActionResult> GetDoctor(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var doctor = await _db.Doctors
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id && d.TenantId == tenantId && d.DeletedAt == null, cancellationToken);
        if (doctor == null) return NotFound(new { message = "Médico não encontrado" });
        return Ok(doctor);
    }

    [HttpPost]
    [RequirePermission(Permissions.Doctors.Manage)]
    public async Task<IActionResult> CreateDoctor([FromBody] DoctorUpsertDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var doctor = new Doctor
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = dto.Name,
            Crm = dto.Crm,
            Specialty = dto.Specialty,
            Cpf = dto.Cpf,
            Email = dto.Email,
            Phone = dto.Phone,
            Address = dto.Address,
            Tags = dto.Tags,
            Notes = dto.Notes,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId
        };

        _db.Doctors.Add(doctor);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "doctor.created", "Doctor", doctor.Id, userId, null,
            after: new { doctor.Id, doctor.Name, doctor.Crm }, cancellationToken: cancellationToken);

        return CreatedAtAction(nameof(GetDoctor), new { id = doctor.Id }, doctor);
    }

    [HttpPut("{id:guid}")]
    [HttpPatch("{id:guid}")]
    [RequirePermission(Permissions.Doctors.Manage)]
    public async Task<IActionResult> UpdateDoctor(Guid id, [FromBody] DoctorUpsertDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var doctor = await _db.Doctors
            .FirstOrDefaultAsync(d => d.Id == id && d.TenantId == tenantId && d.DeletedAt == null, cancellationToken);
        if (doctor == null) return NotFound(new { message = "Médico não encontrado" });

        var before = new { doctor.Name, doctor.Crm, doctor.Specialty };

        doctor.Name = dto.Name;
        doctor.Crm = dto.Crm;
        doctor.Specialty = dto.Specialty;
        doctor.Cpf = dto.Cpf;
        doctor.Email = dto.Email;
        doctor.Phone = dto.Phone;
        doctor.Address = dto.Address;
        doctor.Tags = dto.Tags;
        doctor.Notes = dto.Notes;
        doctor.UpdatedAt = DateTimeOffset.UtcNow;
        doctor.UpdatedBy = userId;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "doctor.updated", "Doctor", doctor.Id, userId, null,
            before: before, after: new { doctor.Name, doctor.Crm, doctor.Specialty }, cancellationToken: cancellationToken);

        return Ok(doctor);
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission(Permissions.Doctors.Manage)]
    public async Task<IActionResult> DeleteDoctor(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var doctor = await _db.Doctors
            .FirstOrDefaultAsync(d => d.Id == id && d.TenantId == tenantId && d.DeletedAt == null, cancellationToken);
        if (doctor == null) return NotFound(new { message = "Médico não encontrado" });

        doctor.DeletedAt = DateTimeOffset.UtcNow;
        doctor.UpdatedBy = userId;
        doctor.UpdatedAt = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "doctor.deleted", "Doctor", doctor.Id, userId, null,
            before: new { doctor.Id, doctor.Name }, cancellationToken: cancellationToken);

        return Ok(new { success = true, message = "Médico excluído com sucesso" });
    }
}

public sealed class DoctorUpsertDto
{
    public string Name { get; set; } = string.Empty;
    public string? Crm { get; set; }
    public string? Specialty { get; set; }
    public string? Cpf { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string[]? Tags { get; set; }
    public string? Notes { get; set; }
}
