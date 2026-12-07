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
    [RequirePermission(Permissions.Stock.View)]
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
    [RequirePermission(Permissions.Stock.View)]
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
    [RequirePermission(Permissions.Stock.View)]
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
    [RequirePermission(Permissions.Stock.View)]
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
    [RequirePermission(Permissions.Stock.AdjustmentCreate)]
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
    [RequirePermission(Permissions.Stock.AdjustmentCreate)]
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
    [RequirePermission(Permissions.Stock.AdjustmentCreate)]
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
    [RequirePermission(Permissions.Stock.AdjustmentCreate)]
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
    [RequirePermission(Permissions.Stock.TransferCreate)]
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
    [RequirePermission(Permissions.Stock.TransferCreate)]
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
    [RequirePermission(Permissions.Stock.TransferReceive)]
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
    [RequirePermission(Permissions.Stock.View)]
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

    [HttpPost("transfers/classify")]
    [RequirePermission(Permissions.Stock.TransferCreate)]
    public async Task<ActionResult<object>> ClassifyTransfer(
        [FromBody] ClassifyTransferRequest request,
        [FromServices] OticaSaas.Domain.Services.StockOperationClassificationService classificationService,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var originBranch = await _dbContext.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == request.OriginBranchId && b.TenantId == tenantId, cancellationToken);
        var destBranch = await _dbContext.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == request.DestinationBranchId && b.TenantId == tenantId, cancellationToken);
        var originWarehouse = await _dbContext.Warehouses.AsNoTracking().FirstOrDefaultAsync(w => w.Id == request.OriginWarehouseId && w.TenantId == tenantId, cancellationToken);
        var destWarehouse = await _dbContext.Warehouses.AsNoTracking().FirstOrDefaultAsync(w => w.Id == request.DestinationWarehouseId && w.TenantId == tenantId, cancellationToken);

        if (originBranch == null || destBranch == null || originWarehouse == null || destWarehouse == null)
        {
            return BadRequest(new { message = "Origem ou destino não encontrados." });
        }

        var originFiscal = await _dbContext.FiscalCompanySettings.AsNoTracking().FirstOrDefaultAsync(f => f.BranchId == originBranch.Id && f.TenantId == tenantId, cancellationToken);
        var destFiscal = await _dbContext.FiscalCompanySettings.AsNoTracking().FirstOrDefaultAsync(f => f.BranchId == destBranch.Id && f.TenantId == tenantId, cancellationToken);

        var result = classificationService.Classify(tenantId, originBranch, originWarehouse, destBranch, destWarehouse, originFiscal, destFiscal);

        return Ok(result);
    }

    [HttpPost("transfers/{id:guid}/approve")]
    [RequirePermission(Permissions.Stock.TransferCreate)]
    public async Task<ActionResult<object>> ApproveTransfer(
        Guid id,
        [FromBody] Application.Features.Stock.Commands.Transfers.ApproveStockTransferCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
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

    [HttpPost("transfers/{id:guid}/cancel")]
    [RequirePermission(Permissions.Stock.TransferCreate)]
    public async Task<ActionResult<object>> CancelTransfer(
        Guid id,
        [FromBody] Application.Features.Stock.Commands.Transfers.CancelStockTransferCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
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

    [HttpGet("transfers")]
    [RequirePermission(Permissions.Stock.View)]
    public async Task<ActionResult<object>> ListTransfers(
        [FromQuery] string? status,
        [FromQuery] string? legalClassification,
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
            LegalClassification = legalClassification,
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

    // ==========================================
    // FASE 2: CONDICIONAL ÓPTICA
    // ==========================================

    [HttpGet("conditionals")]
    [RequirePermission(Permissions.Stock.View)]
    public async Task<IActionResult> GetConditionals(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? customerId,
        [FromQuery] string? status,
        [FromQuery] string? search,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = new Application.Features.Stock.Queries.Conditional.GetOpticalConditionalsQuery
        {
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            Status = status,
            Search = search
        };
        var result = await sender.Send(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("conditionals/{id:guid}")]
    [RequirePermission(Permissions.Stock.View)]
    public async Task<IActionResult> GetConditionalById(
        [FromRoute] Guid id,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = new Application.Features.Stock.Queries.Conditional.GetOpticalConditionalDetailQuery
        {
            TenantId = tenantId,
            ConditionalId = id
        };
        var result = await sender.Send(query, cancellationToken);
        if (result == null) return NotFound(new { message = "Condicional não encontrada." });
        return Ok(result);
    }

    [HttpPost("conditionals")]
    [RequirePermission(Permissions.Stock.AdjustmentCreate)]
    public async Task<IActionResult> CreateConditional(
        [FromBody] Application.Features.Stock.Commands.Conditional.CreateOpticalConditionalCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        command.TenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var sub = User.FindFirst("sub")?.Value;
        var userId = !string.IsNullOrEmpty(sub) ? Guid.Parse(sub) : Guid.Empty;
        var id = await sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetConditionals), new { id }, new { id });
    }

    [HttpPost("conditionals/{id:guid}/dispatch")]
    [RequirePermission(Permissions.Stock.AdjustmentCreate)]
    public async Task<IActionResult> DispatchConditional(
        [FromRoute] Guid id,
        [FromBody] DispatchConditionalBody body,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        var command = new Application.Features.Stock.Commands.Conditional.DispatchOpticalConditionalCommand
        {
            TenantId = TenantUserResolver.GetTenantId(User, Request.Headers),
            ConditionalId = id,
            UserId = !string.IsNullOrEmpty(User.FindFirst("sub")?.Value) ? Guid.Parse(User.FindFirst("sub")!.Value) : Guid.Empty,
            TermAcceptedHash = body.TermAcceptedHash
        };
        var result = await sender.Send(command, cancellationToken);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpPost("conditionals/{id:guid}/return")]
    [RequirePermission(Permissions.Stock.AdjustmentCreate)]
    public async Task<IActionResult> ReturnConditional(
        [FromRoute] Guid id,
        [FromBody] ReturnConditionalBody body,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        var command = new Application.Features.Stock.Commands.Conditional.ReturnOpticalConditionalCommand
        {
            TenantId = TenantUserResolver.GetTenantId(User, Request.Headers),
            ConditionalId = id,
            UserId = !string.IsNullOrEmpty(User.FindFirst("sub")?.Value) ? Guid.Parse(User.FindFirst("sub")!.Value) : Guid.Empty,
            Items = body.Items
        };
        var result = await sender.Send(command, cancellationToken);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpPost("conditionals/{id:guid}/convert")]
    [RequirePermission(Permissions.Stock.AdjustmentCreate)]
    public async Task<IActionResult> ConvertConditionalToSale(
        [FromRoute] Guid id,
        [FromBody] ConvertConditionalBody body,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        var command = new Application.Features.Stock.Commands.Conditional.ConvertOpticalConditionalToSaleCommand
        {
            TenantId = TenantUserResolver.GetTenantId(User, Request.Headers),
            ConditionalId = id,
            UserId = !string.IsNullOrEmpty(User.FindFirst("sub")?.Value) ? Guid.Parse(User.FindFirst("sub")!.Value) : Guid.Empty,
            Items = body.Items
        };
        var result = await sender.Send(command, cancellationToken);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpPost("conditionals/{id:guid}/cancel")]
    [RequirePermission(Permissions.Stock.AdjustmentCreate)]
    public async Task<IActionResult> CancelConditional(
        [FromRoute] Guid id,
        [FromBody] CancelConditionalBody body,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        var command = new Application.Features.Stock.Commands.Conditional.CancelOpticalConditionalCommand
        {
            TenantId = TenantUserResolver.GetTenantId(User, Request.Headers),
            ConditionalId = id,
            UserId = !string.IsNullOrEmpty(User.FindFirst("sub")?.Value) ? Guid.Parse(User.FindFirst("sub")!.Value) : Guid.Empty,
            Reason = body.Reason
        };
        var result = await sender.Send(command, cancellationToken);
        return Ok(new { success = result });
    }

    // ==========================================
    // FASE 2: CONSIGNAÇÃO MERCANTIL
    // ==========================================

    [HttpGet("consignments")]
    [RequirePermission(Permissions.Stock.View)]
    public async Task<IActionResult> GetConsignments(
        [FromQuery] Guid? branchId,
        [FromQuery] string? modality,
        [FromQuery] string? status,
        [FromQuery] string? search,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = new Application.Features.Stock.Queries.Consignment.GetConsignmentAgreementsQuery
        {
            TenantId = tenantId,
            BranchId = branchId,
            Modality = modality,
            Status = status,
            Search = search
        };
        var result = await sender.Send(query, cancellationToken);
        return Ok(result);
    }

    [HttpPost("consignments")]
    [RequirePermission(Permissions.Stock.AdjustmentCreate)]
    public async Task<IActionResult> CreateConsignment(
        [FromBody] Application.Features.Stock.Commands.Consignment.CreateConsignmentAgreementCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        command.TenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var sub = User.FindFirst("sub")?.Value;
        var userId = !string.IsNullOrEmpty(sub) ? Guid.Parse(sub) : Guid.Empty;
        var id = await sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetConsignments), new { id }, new { id });
    }

    [HttpPost("consignments/{id:guid}/activate")]
    [RequirePermission(Permissions.Stock.AdjustmentCreate)]
    public async Task<IActionResult> ActivateConsignment(
        [FromRoute] Guid id,
        [FromBody] ActivateConsignmentBody body,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        var command = new Application.Features.Stock.Commands.Consignment.ReceiveOrShipConsignmentCommand
        {
            TenantId = TenantUserResolver.GetTenantId(User, Request.Headers),
            AgreementId = id,
            UserId = !string.IsNullOrEmpty(User.FindFirst("sub")?.Value) ? Guid.Parse(User.FindFirst("sub")!.Value) : Guid.Empty,
            FiscalDocumentKey = body.FiscalDocumentKey
        };
        var result = await sender.Send(command, cancellationToken);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpPost("consignments/{id:guid}/sales")]
    [RequirePermission(Permissions.Stock.AdjustmentCreate)]
    public async Task<IActionResult> RecordConsignmentSale(
        [FromRoute] Guid id,
        [FromBody] RecordConsignmentSaleBody body,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        var command = new Application.Features.Stock.Commands.Consignment.RecordConsignmentSaleCommand
        {
            TenantId = TenantUserResolver.GetTenantId(User, Request.Headers),
            AgreementId = id,
            UserId = !string.IsNullOrEmpty(User.FindFirst("sub")?.Value) ? Guid.Parse(User.FindFirst("sub")!.Value) : Guid.Empty,
            Items = body.Items
        };
        var result = await sender.Send(command, cancellationToken);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpPost("consignments/{id:guid}/returns")]
    [RequirePermission(Permissions.Stock.AdjustmentCreate)]
    public async Task<IActionResult> ReturnConsignment(
        [FromRoute] Guid id,
        [FromBody] ReturnConsignmentBody body,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        var command = new Application.Features.Stock.Commands.Consignment.ReturnConsignmentCommand
        {
            TenantId = TenantUserResolver.GetTenantId(User, Request.Headers),
            AgreementId = id,
            UserId = !string.IsNullOrEmpty(User.FindFirst("sub")?.Value) ? Guid.Parse(User.FindFirst("sub")!.Value) : Guid.Empty,
            Items = body.Items
        };
        var result = await sender.Send(command, cancellationToken);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }
    [HttpGet("consignments/{id:guid}")]
    [RequirePermission(Permissions.Stock.View)]
    public async Task<IActionResult> GetConsignmentDetail(
        [FromRoute] Guid id,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = new Application.Features.Stock.Queries.Consignment.GetConsignmentAgreementDetailQuery
        {
            TenantId = tenantId,
            AgreementId = id
        };
        var result = await sender.Send(query, cancellationToken);
        if (result == null) return NotFound(new { message = "Contrato de consignação não encontrado." });
        return Ok(result);
    }

    [HttpPost("consignments/{id:guid}/settle")]
    [RequirePermission(Permissions.Stock.AdjustmentCreate)]
    public async Task<IActionResult> SettleConsignment(
        [FromRoute] Guid id,
        [FromBody] SettleConsignmentBody body,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        var command = new Application.Features.Stock.Commands.Consignment.SettleConsignmentCommand
        {
            TenantId = TenantUserResolver.GetTenantId(User, Request.Headers),
            AgreementId = id,
            UserId = !string.IsNullOrEmpty(User.FindFirst("sub")?.Value) ? Guid.Parse(User.FindFirst("sub")!.Value) : Guid.Empty,
            FiscalDocumentKey = body.FiscalDocumentKey,
            Notes = body.Notes
        };
        var result = await sender.Send(command, cancellationToken);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpPost("consignments/{id:guid}/cancel")]
    [RequirePermission(Permissions.Stock.AdjustmentCreate)]
    public async Task<IActionResult> CancelConsignment(
        [FromRoute] Guid id,
        [FromBody] CancelConsignmentBody body,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        var command = new Application.Features.Stock.Commands.Consignment.CancelConsignmentCommand
        {
            TenantId = TenantUserResolver.GetTenantId(User, Request.Headers),
            AgreementId = id,
            UserId = !string.IsNullOrEmpty(User.FindFirst("sub")?.Value) ? Guid.Parse(User.FindFirst("sub")!.Value) : Guid.Empty,
            Reason = body.Reason ?? "Cancelamento solicitado pelo usuário"
        };
        var result = await sender.Send(command, cancellationToken);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    // ==========================================
    // ETAPA 3.1: ESTOQUE MÍNIMO E REPOSIÇÃO INTELIGENTE
    // ==========================================

    [HttpGet("replenishment")]
    [RequirePermission(Permissions.Stock.View)]
    public async Task<ActionResult<List<Application.DTOs.Inventory.ReplenishmentItemDto>>> GetReplenishment(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? brandId,
        [FromQuery] Guid? categoryId,
        [FromQuery] string? stockStatus,
        [FromQuery] string? search,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = new Application.Features.Stock.Queries.Replenishment.GetReplenishmentItemsQuery
        {
            TenantId = tenantId,
            BranchId = branchId,
            BrandId = brandId,
            CategoryId = categoryId,
            StockStatus = stockStatus,
            Search = search
        };

        var items = await sender.Send(query, cancellationToken);
        return Ok(items);
    }

    [HttpGet("replenishment/kpis")]
    [RequirePermission(Permissions.Stock.View)]
    public async Task<ActionResult<Application.DTOs.Inventory.ReplenishmentKpisDto>> GetReplenishmentKpis(
        [FromQuery] Guid? branchId,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = new Application.Features.Stock.Queries.Replenishment.GetReplenishmentKpisQuery
        {
            TenantId = tenantId,
            BranchId = branchId
        };

        var kpis = await sender.Send(query, cancellationToken);
        return Ok(kpis);
    }

    [HttpPut("replenishment/policies")]
    [RequirePermission(Permissions.Stock.AdjustmentCreate)]
    public async Task<ActionResult<Domain.Entities.ReplenishmentPolicy>> UpsertReplenishmentPolicy(
        [FromBody] Application.DTOs.Inventory.UpsertReplenishmentPolicyDto body,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = !string.IsNullOrEmpty(User.FindFirst("sub")?.Value) ? Guid.Parse(User.FindFirst("sub")!.Value) : Guid.Empty;

        var command = new Application.Features.Stock.Commands.Replenishment.UpsertReplenishmentPolicyCommand
        {
            TenantId = tenantId,
            UserId = userId,
            Dto = body
        };

        var policy = await sender.Send(command, cancellationToken);
        return Ok(policy);
    }

    [HttpPost("replenishment/approve")]
    [RequirePermission(Permissions.Stock.AdjustmentApprove)]
    public async Task<ActionResult<Domain.Entities.ReplenishmentDecision>> ApproveReplenishmentSuggestion(
        [FromBody] Application.DTOs.Inventory.ApproveReplenishmentSuggestionDto body,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = !string.IsNullOrEmpty(User.FindFirst("sub")?.Value) ? Guid.Parse(User.FindFirst("sub")!.Value) : Guid.Empty;

        var command = new Application.Features.Stock.Commands.Replenishment.ApproveReplenishmentSuggestionCommand
        {
            TenantId = tenantId,
            UserId = userId,
            Dto = body
        };

        var decision = await sender.Send(command, cancellationToken);
        return Ok(decision);
    }

    [HttpPost("replenishment/ignore")]
    [RequirePermission(Permissions.Stock.AdjustmentCreate)]
    public async Task<ActionResult<Domain.Entities.ReplenishmentDecision>> IgnoreReplenishmentSuggestion(
        [FromBody] Application.DTOs.Inventory.IgnoreReplenishmentSuggestionDto body,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = !string.IsNullOrEmpty(User.FindFirst("sub")?.Value) ? Guid.Parse(User.FindFirst("sub")!.Value) : Guid.Empty;

        var command = new Application.Features.Stock.Commands.Replenishment.IgnoreReplenishmentSuggestionCommand
        {
            TenantId = tenantId,
            UserId = userId,
            Dto = body
        };

        var decision = await sender.Send(command, cancellationToken);
        return Ok(decision);
    }

    // ==========================================
    // ETAPA 3.2: PRODUTOS PARADOS E REDISTRIBUIÇÃO
    // ==========================================

    [HttpGet("deadstock")]
    [RequirePermission(Permissions.Stock.View)]
    public async Task<ActionResult<List<Application.DTOs.Inventory.DeadStockItemDto>>> GetDeadStock(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? brandId,
        [FromQuery] Guid? categoryId,
        [FromQuery] string? ageRange,
        [FromQuery] string? situation,
        [FromQuery] string? search,
        [FromQuery] bool onlyWithStock = true,
        [FromServices] ISender sender = null!,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var canViewCosts = HasPermission(OticaSaas.Domain.Constants.DeadStockConstants.PermissionViewCosts);

        var query = new Application.Features.Stock.Queries.DeadStock.GetDeadStockItemsQuery
        {
            TenantId = tenantId,
            BranchId = branchId,
            BrandId = brandId,
            CategoryId = categoryId,
            AgeRange = ageRange,
            Situation = situation,
            Search = search,
            OnlyWithStock = onlyWithStock,
            CanViewCosts = canViewCosts
        };

        var items = await sender.Send(query, cancellationToken);
        return Ok(items);
    }

    [HttpGet("deadstock/kpis")]
    [RequirePermission(Permissions.Stock.View)]
    public async Task<ActionResult<Application.DTOs.Inventory.DeadStockKpisDto>> GetDeadStockKpis(
        [FromQuery] Guid? branchId,
        [FromServices] ISender sender = null!,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var canViewCosts = HasPermission(OticaSaas.Domain.Constants.DeadStockConstants.PermissionViewCosts);

        var query = new Application.Features.Stock.Queries.DeadStock.GetDeadStockKpisQuery
        {
            TenantId = tenantId,
            BranchId = branchId,
            CanViewCosts = canViewCosts
        };

        var kpis = await sender.Send(query, cancellationToken);
        return Ok(kpis);
    }

    [HttpPost("deadstock/redistribute")]
    [RequirePermission(Permissions.Stock.AdjustmentCreate)]
    public async Task<ActionResult<Domain.Entities.StockTransfer>> RequestRedistribution(
        [FromBody] Application.DTOs.Inventory.RequestRedistributionDto body,
        [FromServices] ISender sender = null!,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = !string.IsNullOrEmpty(User.FindFirst("sub")?.Value) ? Guid.Parse(User.FindFirst("sub")!.Value) : Guid.Empty;

        var command = new Application.Features.Stock.Commands.DeadStock.RequestRedistributionCommand
        {
            TenantId = tenantId,
            UserId = userId,
            Dto = body
        };

        var transfer = await sender.Send(command, cancellationToken);
        return Ok(transfer);
    }

    [HttpGet("turnover")]
    [RequirePermission(Permissions.Stock.View)]
    public async Task<ActionResult<List<Application.DTOs.Inventory.TurnoverItemDto>>> GetTurnoverItems(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? brandId,
        [FromQuery] Guid? categoryId,
        [FromQuery] string? abcClass,
        [FromQuery] string? abcCriterion,
        [FromQuery] int periodDays = 30,
        [FromQuery] decimal thresholdA = 80m,
        [FromQuery] decimal thresholdB = 95m,
        [FromQuery] string? search = null,
        [FromQuery] bool onlyWithStock = false,
        [FromServices] ISender sender = null!,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var canViewCosts = HasPermission(OticaSaas.Domain.Constants.TurnoverConstants.PermissionViewCosts);

        var query = new Application.Features.Stock.Queries.Turnover.GetTurnoverItemsQuery
        {
            TenantId = tenantId,
            BranchId = branchId,
            BrandId = brandId,
            CategoryId = categoryId,
            AbcClass = abcClass,
            AbcCriterion = abcCriterion,
            PeriodDays = periodDays,
            ThresholdA = thresholdA,
            ThresholdB = thresholdB,
            Search = search,
            OnlyWithStock = onlyWithStock,
            CanViewCosts = canViewCosts
        };

        var items = await sender.Send(query, cancellationToken);
        return Ok(items);
    }

    [HttpGet("turnover/kpis")]
    [RequirePermission(Permissions.Stock.View)]
    public async Task<ActionResult<Application.DTOs.Inventory.TurnoverKpisDto>> GetTurnoverKpis(
        [FromQuery] Guid? branchId,
        [FromQuery] int periodDays = 30,
        [FromQuery] string? abcCriterion = null,
        [FromQuery] decimal thresholdA = 80m,
        [FromQuery] decimal thresholdB = 95m,
        [FromServices] ISender sender = null!,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var canViewCosts = HasPermission(OticaSaas.Domain.Constants.TurnoverConstants.PermissionViewCosts);

        var query = new Application.Features.Stock.Queries.Turnover.GetTurnoverKpisQuery
        {
            TenantId = tenantId,
            BranchId = branchId,
            PeriodDays = periodDays,
            AbcCriterion = abcCriterion,
            ThresholdA = thresholdA,
            ThresholdB = thresholdB,
            CanViewCosts = canViewCosts
        };

        var kpis = await sender.Send(query, cancellationToken);
        return Ok(kpis);
    }

    [HttpGet("turnover/detail/{productId:guid}")]
    [RequirePermission(Permissions.Stock.View)]
    public async Task<ActionResult<Application.DTOs.Inventory.TurnoverDetailDto>> GetTurnoverDetail(
        Guid productId,
        [FromQuery] Guid? branchId,
        [FromQuery] int periodDays = 30,
        [FromQuery] string? abcCriterion = null,
        [FromServices] ISender sender = null!,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var canViewCosts = HasPermission(OticaSaas.Domain.Constants.TurnoverConstants.PermissionViewCosts);

        var query = new Application.Features.Stock.Queries.Turnover.GetTurnoverDetailQuery
        {
            TenantId = tenantId,
            ProductId = productId,
            BranchId = branchId,
            PeriodDays = periodDays,
            AbcCriterion = abcCriterion,
            CanViewCosts = canViewCosts
        };

        var detail = await sender.Send(query, cancellationToken);
        return Ok(detail);
    }
}

public record DispatchConditionalBody(string? TermAcceptedHash);
public record ReturnConditionalBody(List<Application.Features.Stock.Commands.Conditional.ReturnConditionalItemDto> Items);
public record ConvertConditionalBody(List<Application.Features.Stock.Commands.Conditional.ConvertConditionalItemDto> Items);
public record CancelConditionalBody(string? Reason);

public record ActivateConsignmentBody(string? FiscalDocumentKey);
public record RecordConsignmentSaleBody(List<Application.Features.Stock.Commands.Consignment.ConsignmentSaleItemDto> Items);
public record ReturnConsignmentBody(List<Application.Features.Stock.Commands.Consignment.ConsignmentReturnItemDto> Items);
public record SettleConsignmentBody(string? FiscalDocumentKey, string? Notes);
public record CancelConsignmentBody(string? Reason);


public record ClassifyTransferRequest(
    Guid OriginBranchId,
    Guid OriginWarehouseId,
    Guid DestinationBranchId,
    Guid DestinationWarehouseId
);

public record CreateAdjustmentRequest(
    Guid BranchId,
    Guid WarehouseId,
    Guid ProductId,
    Guid? ProductVariantId,
    decimal TargetPhysicalQuantity,
    string ReasonCode,
    string? Notes
);
