using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("admin/data-migration-templates")]
[Route("api/admin/data-migration-templates")]
public sealed class AdminDataMigrationTemplatesController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public AdminDataMigrationTemplatesController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<List<MigrationTemplate>>> List(CancellationToken cancellationToken)
    {
        var templates = await _dbContext.MigrationTemplates
            .AsNoTracking()
            .OrderBy(mt => mt.Name)
            .ToListAsync(cancellationToken);

        return Ok(templates);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MigrationTemplate>> Get(Guid id, CancellationToken cancellationToken)
    {
        var template = await _dbContext.MigrationTemplates
            .AsNoTracking()
            .Include(mt => mt.TableMappings)
            .Include(mt => mt.ColumnMappings)
            .FirstOrDefaultAsync(mt => mt.Id == id, cancellationToken);

        if (template == null)
        {
            return NotFound(new { message = "Template de migração não encontrado." });
        }

        return Ok(template);
    }

    [HttpPost]
    public async Task<ActionResult<MigrationTemplate>> Create([FromBody] CreateMigrationTemplateRequest request, CancellationToken cancellationToken)
    {
        var template = new MigrationTemplate
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            SourceSystemName = request.SourceSystemName,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.MigrationTemplates.Add(template);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = template.Id }, template);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<MigrationTemplate>> Update(Guid id, [FromBody] UpdateMigrationTemplateRequest request, CancellationToken cancellationToken)
    {
        var template = await _dbContext.MigrationTemplates
            .FirstOrDefaultAsync(mt => mt.Id == id, cancellationToken);

        if (template == null)
        {
            return NotFound(new { message = "Template de migração não encontrado." });
        }

        template.Name = request.Name;
        template.SourceSystemName = request.SourceSystemName;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(template);
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var template = await _dbContext.MigrationTemplates
            .FirstOrDefaultAsync(mt => mt.Id == id, cancellationToken);

        if (template == null)
        {
            return NotFound(new { message = "Template de migração não encontrado." });
        }

        _dbContext.MigrationTemplates.Remove(template);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { success = true });
    }
}

public record CreateMigrationTemplateRequest(string Name, string SourceSystemName);
public record UpdateMigrationTemplateRequest(string Name, string SourceSystemName);
