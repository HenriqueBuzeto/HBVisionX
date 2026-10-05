using MediatR;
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
[Route("stock")]
public sealed class StockController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public StockController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    private bool HasPermission(string permission) => true;

    [HttpGet]
    public async Task<ActionResult<object>> List(
        [FromQuery] string? status,
        [FromQuery] Guid? categoryId,
        [FromQuery] Guid? brandId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 ? 20 : pageSize;
        pageSize = pageSize > 100 ? 100 : pageSize;

        var query = _dbContext.Products
            .AsNoTracking()
            .Include(p => p.Brand)
            .Include(p => p.Category)
            .Include(p => p.Collection)
            .Where(p => p.TenantId == tenantId && p.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(p => p.Status == status);
        }

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (brandId.HasValue)
        {
            query = query.Where(p => p.BrandId == brandId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p => p.Name.Contains(search) || (p.Sku != null && p.Sku.Contains(search)));
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(p => p.UpdatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            items,
            page,
            pageSize,
            total
        });
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Product>> Get(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var product = await _dbContext.Products
            .AsNoTracking()
            .Include(p => p.Brand)
            .Include(p => p.Category)
            .Include(p => p.Collection)
            .Include(p => p.Barcodes)
            .FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);

        if (product == null)
        {
            return NotFound(new { message = "Produto não encontrado." });
        }

        return Ok(product);
    }

    [HttpGet("balances")]
    public async Task<ActionResult<object>> GetBalances(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? productId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 ? 20 : pageSize;
        pageSize = pageSize > 100 ? 100 : pageSize;

        var query = _dbContext.StockBalances
            .AsNoTracking()
            .Include(sb => sb.Branch)
            .Include(sb => sb.Product)
            .Where(sb => sb.TenantId == tenantId);

        if (branchId.HasValue)
        {
            query = query.Where(sb => sb.BranchId == branchId.Value);
        }

        if (productId.HasValue)
        {
            query = query.Where(sb => sb.ProductId == productId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(sb => sb.Product.Name.Contains(search) || (sb.Product.Sku != null && sb.Product.Sku.Contains(search)));
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(sb => sb.UpdatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(sb => new {
                sb.Id,
                sb.BranchId,
                sb.WarehouseId,
                sb.ProductId,
                sb.ProductVariantId,
                ProductName = sb.Product.Name,
                sb.Product.Sku,
                sb.PhysicalQuantity,
                sb.ReservedQuantity,
                sb.AvailableQuantity
            })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            items,
            page,
            pageSize,
            total
        });
    }

    [HttpGet("movements")]
    public async Task<ActionResult<object>> GetMovements(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? productId,
        [FromQuery] string? movementType,
        [FromQuery] DateTimeOffset? startDate,
        [FromQuery] DateTimeOffset? endDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 ? 20 : pageSize;
        pageSize = pageSize > 100 ? 100 : pageSize;

        var query = _dbContext.StockMovements
            .AsNoTracking()
            .Include(sm => sm.Branch)
            .Include(sm => sm.Product)
            .Where(sm => sm.TenantId == tenantId);

        if (branchId.HasValue)
        {
            query = query.Where(sm => sm.BranchId == branchId.Value);
        }

        if (productId.HasValue)
        {
            query = query.Where(sm => sm.ProductId == productId.Value);
        }

        if (!string.IsNullOrWhiteSpace(movementType))
        {
            query = query.Where(sm => sm.MovementType == movementType);
        }

        if (startDate.HasValue)
        {
            query = query.Where(sm => sm.CreatedAt >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(sm => sm.CreatedAt <= endDate.Value);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(sm => sm.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            items,
            page,
            pageSize,
            total
        });
    }

    [HttpPost("adjustments")]
    public async Task<ActionResult<object>> CreateAdjustment(
        [FromBody] CreateAdjustmentRequest request,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        if (!HasPermission(OticaSaas.Domain.Constants.InventoryPermissions.AdjustmentCreate)) return Forbid();

        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = User.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var command = new Application.Features.Stock.Commands.Adjustments.CreateStockAdjustmentCommand
        {
            TenantId = tenantId,
            UserId = Guid.Parse(userId),
            BranchId = request.BranchId,
            WarehouseId = request.WarehouseId,
            ProductId = request.ProductId,
            ProductVariantId = request.ProductVariantId,
            TargetPhysicalQuantity = request.TargetPhysicalQuantity,
            ReasonCode = request.ReasonCode,
            Notes = request.Notes
        };

        var result = await sender.Send(command, cancellationToken);

        if (!result.Success)
        {
            return BadRequest(new { code = result.ErrorCode, message = result.ErrorMessage });
        }

        return Ok(new { success = true, movementId = result.MovementId, availableQuantity = result.ResultingAvailableQuantity });
    }

    [HttpPost("reservations")]
    public async Task<ActionResult<object>> CreateReservation([FromBody] Application.Features.Stock.Commands.Reservations.CreateStockReservationCommand command, [FromServices] IMediator mediator, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = User.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        command.TenantId = tenantId;
        command.UserId = Guid.Parse(userId);

        var result = await mediator.Send(command, cancellationToken);

        if (!result.Success) return BadRequest(new { code = result.ErrorCode, message = result.ErrorMessage });

        return Ok(new { success = true, reservationId = result.MovementId, availableQuantity = result.ResultingAvailableQuantity });
    }

    [HttpPost("reservations/{id:guid}/release")]
    public async Task<ActionResult<object>> ReleaseReservation(
        Guid id,
        [FromBody] Application.Features.Stock.Commands.Reservations.ReleaseStockReservationCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        if (!HasPermission(OticaSaas.Domain.Constants.InventoryPermissions.ReservationRelease)) return Forbid();

        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = User.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        command.ReservationId = id;
        command.TenantId = tenantId;
        command.UserId = Guid.Parse(userId);

        var result = await sender.Send(command, cancellationToken);

        if (!result.Success) return BadRequest(new { code = result.ErrorCode, message = result.ErrorMessage });

        return Ok(new { success = true, availableQuantity = result.ResultingAvailableQuantity });
    }

    [HttpPost("reservations/{id:guid}/consume")]
    public async Task<ActionResult<object>> ConsumeReservation(
        Guid id,
        [FromBody] Application.Features.Stock.Commands.Reservations.ConsumeStockReservationCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        if (!HasPermission(OticaSaas.Domain.Constants.InventoryPermissions.ReservationConsume)) return Forbid();

        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = User.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        command.ReservationId = id;
        command.TenantId = tenantId;
        command.UserId = Guid.Parse(userId);

        var result = await sender.Send(command, cancellationToken);

        if (!result.Success) return BadRequest(new { code = result.ErrorCode, message = result.ErrorMessage });

        return Ok(new { success = true, availableQuantity = result.ResultingAvailableQuantity });
    }

    [HttpPost("transfers")]
    public async Task<ActionResult<object>> RequestTransfer([FromBody] Application.Features.Stock.Commands.Transfers.RequestStockTransferCommand command, [FromServices] IMediator mediator, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = User.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        command.TenantId = tenantId;
        command.UserId = Guid.Parse(userId);

        var transferId = await mediator.Send(command, cancellationToken);

        return Ok(new { success = true, transferId });
    }

    [HttpPost("transfers/{id:guid}/dispatch")]
    public async Task<ActionResult<object>> DispatchTransfer(
        Guid id,
        [FromBody] Application.Features.Stock.Commands.Transfers.DispatchStockTransferCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        if (!HasPermission(OticaSaas.Domain.Constants.InventoryPermissions.TransferDispatch)) return Forbid();

        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = User.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        command.TransferId = id;
        command.TenantId = tenantId;
        command.UserId = Guid.Parse(userId);

        var result = await sender.Send(command, cancellationToken);

        if (!result.Success) return BadRequest(new { code = result.ErrorCode, message = result.ErrorMessage });

        return Ok(new { success = true });
    }

    [HttpPost("transfers/{id:guid}/receive")]
    public async Task<ActionResult<object>> ReceiveTransfer(
        Guid id,
        [FromBody] Application.Features.Stock.Commands.Transfers.ReceiveStockTransferCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        if (!HasPermission(OticaSaas.Domain.Constants.InventoryPermissions.TransferReceive)) return Forbid();

        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = User.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        command.TransferId = id;
        command.TenantId = tenantId;
        command.UserId = Guid.Parse(userId);

        var result = await sender.Send(command, cancellationToken);

        if (!result.Success) return BadRequest(new { code = result.ErrorCode, message = result.ErrorMessage });

        return Ok(new { success = true });
    }

    [HttpGet("reservations")]
    public async Task<ActionResult<object>> ListReservations(
        [FromQuery] string? status,
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? warehouseId,
        [FromQuery] Guid? productId,
        [FromQuery] string? referenceType,
        [FromQuery] DateTimeOffset? startDate,
        [FromQuery] DateTimeOffset? endDate,
        [FromServices] ISender sender,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!HasPermission(OticaSaas.Domain.Constants.InventoryPermissions.ReservationView) && 
            !HasPermission(OticaSaas.Domain.Constants.InventoryPermissions.View)) return Forbid();

        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var query = new Application.Features.Stock.Queries.Reservations.GetStockReservationsQuery
        {
            TenantId = tenantId,
            Status = status,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ProductId = productId,
            ReferenceType = referenceType,
            StartDate = startDate,
            EndDate = endDate,
            Page = page,
            PageSize = pageSize
        };

        var result = await sender.Send(query, cancellationToken);

        return Ok(new { items = result.Items, page = result.Page, pageSize = result.PageSize, total = result.Total, totalPages = result.TotalPages });
    }

    [HttpGet("transfers")]
    public async Task<ActionResult<object>> ListTransfers(
        [FromQuery] string? status,
        [FromQuery] Guid? originBranchId,
        [FromQuery] Guid? destinationBranchId,
        [FromQuery] string? search,
        [FromQuery] DateTimeOffset? startDate,
        [FromQuery] DateTimeOffset? endDate,
        [FromServices] ISender sender,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!HasPermission(OticaSaas.Domain.Constants.InventoryPermissions.TransferView) && 
            !HasPermission(OticaSaas.Domain.Constants.InventoryPermissions.View)) return Forbid();

        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var query = new Application.Features.Stock.Queries.Transfers.GetStockTransfersQuery
        {
            TenantId = tenantId,
            Status = status,
            OriginBranchId = originBranchId,
            DestinationBranchId = destinationBranchId,
            Search = search,
            StartDate = startDate,
            EndDate = endDate,
            Page = page,
            PageSize = pageSize
        };

        var result = await sender.Send(query, cancellationToken);

        return Ok(new { items = result.Items, page = result.Page, pageSize = result.PageSize, total = result.Total, totalPages = result.TotalPages });
    }
}

public record CreateAdjustmentRequest(
    Guid BranchId,
    Guid WarehouseId,
    Guid ProductId,
    Guid? ProductVariantId,
    decimal TargetPhysicalQuantity,
    string ReasonCode,
    string? Notes
);
