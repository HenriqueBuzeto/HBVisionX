using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Professions.Commands;
using OticaSaas.Application.Modules.Professions.DTOs;
using OticaSaas.Application.Modules.Professions.Queries;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/professions")]
[Authorize]
public class ProfessionsController : ControllerBase
{
    private readonly ICommandDispatcher _commandDispatcher;
    private readonly IQueryDispatcher _queryDispatcher;

    public ProfessionsController(
        ICommandDispatcher commandDispatcher,
        IQueryDispatcher queryDispatcher)
    {
        _commandDispatcher = commandDispatcher;
        _queryDispatcher = queryDispatcher;
    }

    [HttpPost]
    public async Task<IActionResult> Create()
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync();
        
        var options = new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
        
        var dto = System.Text.Json.JsonSerializer.Deserialize<CreateProfessionDto>(body, options);

        if (dto == null)
            return BadRequest("Invalid request body");

        var command = new CreateProfessionCommand(dto);
        var result = await _commandDispatcher.DispatchAsync<CreateProfessionCommand, Result<Guid>>(command);
        
        if (result.IsFailure)
        {
            if (result.Error.Contains("já existe", StringComparison.OrdinalIgnoreCase) || result.Error.Contains("já cadastrado", StringComparison.OrdinalIgnoreCase))
                return Conflict(result.Error);
            return BadRequest(result.Error);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value }, result.Value);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id)
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync();
        
        var options = new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
        
        var dto = System.Text.Json.JsonSerializer.Deserialize<UpdateProfessionDto>(body, options);

        if (dto == null)
            return BadRequest("Invalid request body");

        var command = new UpdateProfessionCommand(id, dto);
        var result = await _commandDispatcher.DispatchAsync<UpdateProfessionCommand, Result>(command);
        
        if (result.IsFailure)
            return BadRequest(result.Error);

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var command = new DeleteProfessionCommand(id);
        var result = await _commandDispatcher.DispatchAsync<DeleteProfessionCommand, Result>(command);
        
        if (result.IsFailure)
            return BadRequest(result.Error);

        return NoContent();
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var query = new GetProfessionByIdQuery(id);
        var result = await _queryDispatcher.DispatchAsync<GetProfessionByIdQuery, Result<ProfessionDto>>(query);
        
        if (result.IsFailure)
            return NotFound(result.Error);

        return Ok(result.Value);
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] bool? activeOnly = null)
    {
        var query = new ListProfessionsQuery(page, pageSize, search, activeOnly);
        var result = await _queryDispatcher.DispatchAsync<ListProfessionsQuery, Result<PagedResult<ProfessionDto>>>(query);
        
        if (result.IsFailure)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }
}
