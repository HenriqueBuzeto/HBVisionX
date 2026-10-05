using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Origins.Commands;
using OticaSaas.Application.Modules.Origins.DTOs;
using OticaSaas.Application.Modules.Origins.Queries;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/origins")]
[Authorize]
public class OriginsController : ControllerBase
{
    private readonly ICommandDispatcher _commandDispatcher;
    private readonly IQueryDispatcher _queryDispatcher;

    public OriginsController(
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
        
        var dto = System.Text.Json.JsonSerializer.Deserialize<CreateOriginDto>(body, options);

        if (dto == null)
            return BadRequest("Invalid request body");

        var command = new CreateOriginCommand(dto);
        var result = await _commandDispatcher.DispatchAsync<CreateOriginCommand, Result<Guid>>(command);
        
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
        
        var dto = System.Text.Json.JsonSerializer.Deserialize<UpdateOriginDto>(body, options);

        if (dto == null)
            return BadRequest("Invalid request body");

        var command = new UpdateOriginCommand(id, dto);
        var result = await _commandDispatcher.DispatchAsync<UpdateOriginCommand, Result>(command);
        
        if (result.IsFailure)
            return BadRequest(result.Error);

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var command = new DeleteOriginCommand(id);
        var result = await _commandDispatcher.DispatchAsync<DeleteOriginCommand, Result>(command);
        
        if (result.IsFailure)
            return BadRequest(result.Error);

        return NoContent();
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var query = new GetOriginByIdQuery(id);
        var result = await _queryDispatcher.DispatchAsync<GetOriginByIdQuery, Result<OriginDto>>(query);
        
        if (result.IsFailure)
            return NotFound(result.Error);

        return Ok(result.Value);
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] bool? activeOnly = null)
    {
        var query = new ListOriginsQuery(page, pageSize, search, activeOnly);
        var result = await _queryDispatcher.DispatchAsync<ListOriginsQuery, Result<PagedResult<OriginDto>>>(query);
        
        if (result.IsFailure)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }
}
