using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Api.Security;
using OticaSaas.Application.Common;
using OticaSaas.Application.Services.Inventory;
using OticaSaas.Domain.Constants;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryQueryService _queryService;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly StockIntegrityChecker _integrityChecker;

    public InventoryController(
        IInventoryQueryService queryService,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        StockIntegrityChecker integrityChecker)
    {
        _queryService = queryService;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _integrityChecker = integrityChecker;
    }

    [HttpPost("check-integrity")]
    [RequirePermission(Permissions.Stock.InventoryView)]
    public async Task<IActionResult> CheckIntegrity(CancellationToken cancellationToken)
    {
        if (_currentTenant.TenantId == null)
            return BadRequest(new { message = "Tenant context is required." });

        var issues = await _integrityChecker.CheckIntegrityAsync(_currentTenant.TenantId.Value, cancellationToken);
        return Ok(new { issues });
    }

    [HttpGet("fix-migration")]
    [RequirePermission(Permissions.Stock.AdjustmentCreate)]
    public async Task<IActionResult> FixMigration(
        [FromServices] OticaSaas.Infrastructure.Persistence.AppDbContext dbContext,
        [FromServices] Microsoft.AspNetCore.Hosting.IWebHostEnvironment env)
    {
        if (!env.IsDevelopment())
        {
            return NotFound();
        }

        await Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlRawAsync(
            dbContext.Database,
            "UPDATE stock_balances SET physical_quantity = quarantine_quantity, quarantine_quantity = 0;"
        );
        return Ok(new { message = "Estoque corrigido com sucesso! Você pode atualizar a tela." });
    }

    [HttpGet("balances")]
    [RequirePermission(Permissions.Stock.View)]
    public async Task<ActionResult<StockBalancesResponseDto>> GetBalances(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? warehouseId,
        [FromQuery] Guid? productId,
        [FromQuery] string? q,
        [FromQuery] string? category,
        [FromQuery] string? brand,
        [FromQuery] string? status,
        [FromQuery] string? lowStock,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsAuthenticated || !_currentTenant.TenantId.HasValue)
            return Unauthorized();

        var canViewCost = true; // Permissão de custo

        var result = await _queryService.GetBalancesAsync(
            _currentTenant.TenantId.Value,
            branchId,
            warehouseId,
            productId,
            q,
            category,
            brand,
            status,
            lowStock,
            page,
            pageSize,
            canViewCost,
            cancellationToken);

        return Ok(result);
    }
    
    [HttpGet("branches/{branchId:guid}/balances")]
    [RequirePermission(Permissions.Stock.View)]
    public async Task<ActionResult<StockBalancesResponseDto>> GetBalances(
        [FromRoute] Guid branchId,
        [FromQuery] Guid? warehouseId,
        [FromQuery] Guid? productId,
        [FromQuery] string? q,
        [FromQuery] string? category,
        [FromQuery] string? brand,
        [FromQuery] string? status,
        [FromQuery] string? lowStock,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsAuthenticated || !_currentTenant.TenantId.HasValue)
            return Unauthorized();

        var canViewCost = true; // Permissão de custo

        var result = await _queryService.GetBalancesAsync(
            _currentTenant.TenantId.Value,
            branchId, // Force branchId
            warehouseId,
            productId,
            q,
            category,
            brand,
            status,
            lowStock,
            page,
            pageSize,
            canViewCost,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("movements")]
    [RequirePermission(Permissions.Stock.View)]
    public async Task<IActionResult> GetMovements(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? productId,
        [FromQuery] DateTimeOffset? startDate,
        [FromQuery] DateTimeOffset? endDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsAuthenticated || !_currentTenant.TenantId.HasValue)
            return Unauthorized();

        var result = await _queryService.GetMovementsAsync(
            _currentTenant.TenantId.Value,
            branchId,
            productId,
            startDate,
            endDate,
            page,
            pageSize,
            cancellationToken);

        return Ok(result);
    }
}
