using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Application.Features.Stock.Commands.Inventory;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/stock-inventories")]
[Authorize]
public class StockInventoryController : ControllerBase
{
    [HttpPost]
    [RequirePermission(Permissions.Stock.InventoryStart)]
    public async Task<ActionResult<Guid>> CreateInventory(
        [FromBody] CreateInventoryCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        command.TenantId = tenantId;
        command.UserId = userId;

        var result = await sender.Send(command, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:guid}/start")]
    [RequirePermission(Permissions.Stock.InventoryStart)]
    public async Task<ActionResult<object>> StartInventory(
        Guid id,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var command = new StartInventoryCommand
        {
            InventoryId = id,
            TenantId = tenantId,
            UserId = userId
        };

        var result = await sender.Send(command, cancellationToken);
        return Ok(new { success = result });
    }

    [HttpPost("{id:guid}/counts")]
    [RequirePermission(Permissions.Stock.InventoryCount)]
    public async Task<ActionResult<object>> SubmitCount(
        Guid id,
        [FromBody] SubmitInventoryCountCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        command.InventoryId = id;
        command.TenantId = tenantId;
        command.UserId = userId;

        var result = await sender.Send(command, cancellationToken);
        return Ok(new { success = result });
    }

    [HttpPost("{id:guid}/scan")]
    [RequirePermission(Permissions.Stock.InventoryCount)]
    public async Task<ActionResult<OticaSaas.Application.DTOs.Inventory.InventoryScanResultDto>> ScanBarcode(
        Guid id,
        [FromBody] ScanInventoryBarcodeCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        command.InventoryId = id;
        command.TenantId = tenantId;
        command.UserId = userId;

        var result = await sender.Send(command, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:guid}/correct")]
    [RequirePermission(Permissions.Stock.InventoryCount)]
    public async Task<ActionResult<OticaSaas.Application.DTOs.Inventory.InventoryScanResultDto>> CorrectCount(
        Guid id,
        [FromBody] CorrectInventoryCountCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        command.InventoryId = id;
        command.TenantId = tenantId;
        command.UserId = userId;

        var result = await sender.Send(command, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:guid}/approve")]
    [RequirePermission(Permissions.Stock.InventoryApprove)]
    public async Task<ActionResult<object>> ApproveInventory(
        Guid id,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var command = new ApproveInventoryCommand
        {
            InventoryId = id,
            TenantId = tenantId,
            UserId = userId
        };

        var result = await sender.Send(command, cancellationToken);
        return Ok(new { success = result });
    }

    [HttpPost("{id:guid}/post")]
    [RequirePermission(Permissions.Stock.InventoryPost)]
    public async Task<ActionResult<object>> PostInventory(
        Guid id,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var command = new PostInventoryCommand
        {
            InventoryId = id,
            TenantId = tenantId,
            UserId = userId
        };

        var result = await sender.Send(command, cancellationToken);
        return Ok(new { success = result });
    }

    [HttpGet("{id:guid}/execute")]
    [RequirePermission(Permissions.Stock.InventoryView)]
    public async Task<ActionResult<OticaSaas.Application.DTOs.Inventory.InventoryExecutionDto>> GetExecution(
        Guid id,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var query = new OticaSaas.Application.Features.Stock.Queries.Inventory.GetInventoryExecutionQuery
        {
            InventoryId = id,
            TenantId = tenantId
        };

        var result = await sender.Send(query, cancellationToken);
        return Ok(result);
    }
}
