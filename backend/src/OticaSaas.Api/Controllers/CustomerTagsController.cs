using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Api.Security;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.CustomerTags.Commands;
using OticaSaas.Application.Modules.CustomerTags.DTOs;
using OticaSaas.Application.Modules.CustomerTags.Queries;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/customer-tags")]
public class CustomerTagsController : ControllerBase
{
    private readonly ICommandDispatcher _commandDispatcher;
    private readonly IQueryDispatcher _queryDispatcher;

    public CustomerTagsController(
        ICommandDispatcher commandDispatcher,
        IQueryDispatcher queryDispatcher)
    {
        _commandDispatcher = commandDispatcher;
        _queryDispatcher = queryDispatcher;
    }

    [HttpPost]
    [RequirePermission(Permissions.Customers.Edit)]
    public async Task<IActionResult> Create([FromBody] CreateCustomerTagDto dto)
    {
        var command = new CreateCustomerTagCommand(dto);
        var result = await _commandDispatcher.DispatchAsync<CreateCustomerTagCommand, Result<Guid>>(command);
        
        if (result.IsFailure)
        {
            if (result.Error.Contains("já existe") || result.Error.Contains("já cadastrado"))
                return Conflict(result.Error);
            return BadRequest(result.Error);
        }

        return Ok(result.Value);
    }

    [HttpPut("{id}")]
    [RequirePermission(Permissions.Customers.Edit)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCustomerTagDto dto)
    {
        var command = new UpdateCustomerTagCommand(id, dto);
        var result = await _commandDispatcher.DispatchAsync<UpdateCustomerTagCommand, Result>(command);
        
        if (result.IsFailure)
            return BadRequest(result.Error);

        return Ok();
    }

    [HttpDelete("{id}")]
    [RequirePermission(Permissions.Customers.Delete)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var command = new DeleteCustomerTagCommand(id);
        var result = await _commandDispatcher.DispatchAsync<DeleteCustomerTagCommand, Result>(command);
        
        if (result.IsFailure)
            return BadRequest(result.Error);

        return Ok();
    }

    [HttpGet("{id}")]
    [RequirePermission(Permissions.Customers.View)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var query = new GetCustomerTagByIdQuery(id);
        var result = await _queryDispatcher.DispatchAsync<GetCustomerTagByIdQuery, Result<CustomerTagDto>>(query);
        
        if (result.IsFailure)
            return NotFound(result.Error);

        return Ok(result.Value);
    }

    [HttpGet]
    [RequirePermission(Permissions.Customers.View)]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] bool? activeOnly = null)
    {
        var query = new ListCustomerTagsQuery(page, pageSize, search, activeOnly);
        var result = await _queryDispatcher.DispatchAsync<ListCustomerTagsQuery, Result<PagedResult<CustomerTagDto>>>(query);
        
        if (result.IsFailure)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }
}
