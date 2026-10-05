using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Application.Common;
using OticaSaas.Application.Commands.Conventions;
using OticaSaas.Application.DTOs;
using OticaSaas.Application.Queries.Conventions;
using OticaSaas.Domain.Common;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class ConventionsController : ControllerBase
{
    private readonly ICommandDispatcher _commandDispatcher;
    private readonly IQueryDispatcher _queryDispatcher;

    public ConventionsController(
        ICommandDispatcher commandDispatcher,
        IQueryDispatcher queryDispatcher)
    {
        _commandDispatcher = commandDispatcher;
        _queryDispatcher = queryDispatcher;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] bool? activeOnly, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var query = new ListConventionsQuery(search, activeOnly, page, pageSize);
        var result = await _queryDispatcher.DispatchAsync<ListConventionsQuery, Result<PagedResult<ConventionDto>>>(query);
        
        if (result.IsFailure)
            return BadRequest(result.Error);
        
        return Ok(result.Value);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var query = new GetConventionByIdQuery(id);
        var result = await _queryDispatcher.DispatchAsync<GetConventionByIdQuery, Result<ConventionDto>>(query);
        
        if (result.IsFailure)
            return NotFound(result.Error);
        
        return Ok(result.Value);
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
        
        var createConvention = System.Text.Json.JsonSerializer.Deserialize<CreateConventionDto>(body, options);

        if (createConvention == null)
            return BadRequest("Invalid request body");

        var command = new CreateConventionCommand(createConvention.Name, createConvention.Code, createConvention.Description, createConvention.DefaultDiscountPercentage, createConvention.IsActive);
        var result = await _commandDispatcher.DispatchAsync<CreateConventionCommand, Result<Guid>>(command);
        
        if (result.IsFailure)
            return BadRequest(result.Error);
        
        return CreatedAtAction(nameof(GetById), new { id = result.Value }, result.Value);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id)
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync();
        
        var options = new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
        
        var dto = System.Text.Json.JsonSerializer.Deserialize<UpdateConventionDto>(body, options);

        if (dto == null)
            return BadRequest("Invalid request body");

        var command = new UpdateConventionCommand(id, dto);
        var result = await _commandDispatcher.DispatchAsync<UpdateConventionCommand, Result>(command);
        
        if (result.IsFailure)
            return BadRequest(result.Error);
        
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var command = new DeleteConventionCommand(id);
        var result = await _commandDispatcher.DispatchAsync<DeleteConventionCommand, Result>(command);
        
        if (result.IsFailure)
            return NotFound(result.Error);
        
        return NoContent();
    }
}
