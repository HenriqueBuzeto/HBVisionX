using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.CustomerGroups.Commands;
using OticaSaas.Application.Modules.CustomerGroups.DTOs;
using OticaSaas.Application.Modules.CustomerGroups.Queries;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/customer-groups")]
[Route("customer-groups")]
[Authorize]
public sealed class CustomerGroupsController : ControllerBase
{
    private readonly ICommandDispatcher _commandDispatcher;
    private readonly IQueryDispatcher _queryDispatcher;

    public CustomerGroupsController(
        ICommandDispatcher commandDispatcher,
        IQueryDispatcher queryDispatcher)
    {
        _commandDispatcher = commandDispatcher;
        _queryDispatcher = queryDispatcher;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] string? query = null,
        [FromQuery] bool? activeOnly = null,
        [FromQuery] bool? active = null)
    {
        var searchQuery = search ?? query;
        var isActiveOnly = activeOnly ?? active;
        var q = new ListCustomerGroupsQuery(page, pageSize, searchQuery, isActiveOnly);
        var result = await _queryDispatcher.DispatchAsync<ListCustomerGroupsQuery, Result<PagedResult<CustomerGroupDto>>>(q);
        if (result.IsFailure)
            return BadRequest(result.Error);
        return Ok(result.Value);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var q = new GetCustomerGroupByIdQuery(id);
        var result = await _queryDispatcher.DispatchAsync<GetCustomerGroupByIdQuery, Result<CustomerGroupDto>>(q);
        if (result.IsFailure)
            return NotFound(result.Error);
        return Ok(result.Value);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCustomerGroupDto dto)
    {
        var cmd = new CreateCustomerGroupCommand(dto);
        var result = await _commandDispatcher.DispatchAsync<CreateCustomerGroupCommand, Result<Guid>>(cmd);
        if (result.IsFailure)
            return BadRequest(result.Error);
        return CreatedAtAction(nameof(GetById), new { id = result.Value }, result.Value);
    }

    [HttpPut("{id:guid}")]
    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCustomerGroupDto dto)
    {
        var cmd = new UpdateCustomerGroupCommand(id, dto);
        var result = await _commandDispatcher.DispatchAsync<UpdateCustomerGroupCommand, Result>(cmd);
        if (result.IsFailure)
            return BadRequest(result.Error);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var cmd = new DeleteCustomerGroupCommand(id);
        var result = await _commandDispatcher.DispatchAsync<DeleteCustomerGroupCommand, Result>(cmd);
        if (result.IsFailure)
            return BadRequest(result.Error);
        return NoContent();
    }
}

