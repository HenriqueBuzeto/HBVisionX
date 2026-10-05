using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Controllers;
using OticaSaas.Api.Services;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class Sprint30BTests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_30b_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    private static ClaimsPrincipal CreateUserPrincipal(Guid userId, string role, Guid tenantId)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new("sub", userId.ToString()),
            new("tenant_id", tenantId.ToString()),
            new(ClaimTypes.Role, role)
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        return new ClaimsPrincipal(identity);
    }

    private string GetSimulatedXml(string accessKey, string docSupplier, string itemCode, string itemEan, decimal qty = 10, decimal unitCost = 150)
    {
        var qtyStr = qty.ToString("F4", System.Globalization.CultureInfo.InvariantCulture);
        var unitCostStr = unitCost.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);

        return $@"<nfeProc>
  <NFe>
    <infNFe>
      <ide>
        <nNF>123456</nNF>
        <dhEmi>2026-06-26T12:00:00-03:00</dhEmi>
      </ide>
      <emit>
        <CNPJ>{docSupplier}</CNPJ>
        <xNome>Distribuidora Otica de Teste</xNome>
        <IE>1122334455</IE>
        <enderEmit>
          <xLgr>Rua das Flores, 500</xLgr>
        </enderEmit>
      </emit>
      <det nItem=""1"">
        <prod>
          <cProd>{itemCode}</cProd>
          <cEAN>{itemEan}</cEAN>
          <xProd>Lente Monofocal Hoya 1.67</xProd>
          <qCom>{qtyStr}</qCom>
          <vUnCom>{unitCostStr}</vUnCom>
        </prod>
      </det>
    </infNFe>
    <protNFe>
      <infProt>
        <chNFe>{accessKey}</chNFe>
      </infProt>
    </protNFe>
  </NFe>
</nfeProc>";
    }

    [Fact]
    public async Task ImportXml_DuplicateAccessKey_ReturnsConflict()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var accessKey = "35260612345678000199550010001234561001234567";

        // Insert duplicate key
        db.SupplierInvoices.Add(new SupplierInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SupplierId = Guid.NewGuid(),
            InvoiceNumber = "123456",
            AccessKey = accessKey,
            XmlContent = "raw",
            IssueDate = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var audit = new AuditLogService(db);
        var controller = new StockImportController(db, audit);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantId) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();

        var dto = new ImportXmlDto
        {
            XmlContent = GetSimulatedXml(accessKey, "12345678000199", "CODE-1", "7891234567890"),
            BranchId = branchId
        };

        var result = await controller.PreviewImport(dto, CancellationToken.None);
        var conflictResult = result.Should().BeOfType<ObjectResult>().Subject;
        conflictResult.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task ImportXmlPreview_DoesNotChangeStock()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var accessKey = "35260612345678000199550010001234561001234567";

        var audit = new AuditLogService(db);
        var controller = new StockImportController(db, audit);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantId) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();

        var dto = new ImportXmlDto
        {
            XmlContent = GetSimulatedXml(accessKey, "12345678000199", "CODE-1", "7891234567890"),
            BranchId = branchId
        };

        var result = await controller.PreviewImport(dto, CancellationToken.None);
        if (result is BadRequestObjectResult br)
        {
            throw new Exception("BadRequest preview error: " + System.Text.Json.JsonSerializer.Serialize(br.Value));
        }
        result.Should().BeOfType<OkObjectResult>();

        // Confirm database remains unchanged
        var stockBalances = await db.StockBalances.CountAsync();
        stockBalances.Should().Be(0);

        var movements = await db.StockMovements.CountAsync();
        movements.Should().Be(0);

        var invoices = await db.SupplierInvoices.CountAsync();
        invoices.Should().Be(0);
    }

    [Fact]
    public async Task ConfirmImport_CreatesInvoiceMovementsBalances()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var accessKey = "35260612345678000199550010001234561001234567";

        var audit = new AuditLogService(db);
        var controller = new StockImportController(db, audit);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantId) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();

        var dto = new ImportXmlDto
        {
            XmlContent = GetSimulatedXml(accessKey, "12345678000199", "CODE-1", "7891234567890", qty: 10, unitCost: 150),
            BranchId = branchId
        };

        var result = await controller.ConfirmImport(dto, CancellationToken.None);
        result.Should().BeOfType<OkObjectResult>();

        // Verify balance
        var balance = await db.StockBalances.Include(b => b.Product).FirstOrDefaultAsync();
        balance.Should().NotBeNull();
        balance!.PhysicalQuantity.Should().Be(10);
        balance.Product!.ProductType.Should().Be("accessory");

        // Verify movement
        var movement = await db.StockMovements.FirstOrDefaultAsync();
        movement.Should().NotBeNull();
        movement!.MovementType.Should().Be("purchase_in");
        movement.PhysicalDelta.Should().Be(10);

        // Verify invoice
        var invoice = await db.SupplierInvoices.FirstOrDefaultAsync();
        invoice.Should().NotBeNull();
        invoice!.AccessKey.Should().Be(accessKey);
    }

    [Fact]
    public async Task ManualStockMovement_RequiresReason_ForLossDamageAdjustment()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var stockMovementService = new OticaSaas.Application.Services.Inventory.StockMovementService(db);
        var handler = new OticaSaas.Application.Features.Stock.Commands.Adjustments.CreateStockAdjustmentCommandHandler(stockMovementService);

        // Add initial stock to avoid NEGATIVE_STOCK error
        db.StockBalances.Add(new OticaSaas.Domain.Entities.StockBalance
        {
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ProductId = productId,
            PhysicalQuantity = 10,
            ReservedQuantity = 0
        });
        await db.SaveChangesAsync();

        // 1. Send manual loss without reason -> should fail
        var commandNoReason = new OticaSaas.Application.Features.Stock.Commands.Adjustments.CreateStockAdjustmentCommand
        {
            TenantId = tenantId,
            UserId = userId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ProductId = productId,
            ProductVariantId = null,
            TargetPhysicalQuantity = 9,
            ReasonCode = "",
            Notes = null
        };
        var res1 = await handler.Handle(commandNoReason, CancellationToken.None);
        res1.Success.Should().BeFalse();
        res1.ErrorCode.Should().Be("REASON_REQUIRED");

        // 2. Send manual loss with reason -> should succeed
        var commandWithReason = new OticaSaas.Application.Features.Stock.Commands.Adjustments.CreateStockAdjustmentCommand
        {
            TenantId = tenantId,
            UserId = userId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ProductId = productId,
            ProductVariantId = null,
            TargetPhysicalQuantity = 9,
            ReasonCode = "loss",
            Notes = "Lente trincada no estoque"
        };
        var res2 = await handler.Handle(commandWithReason, CancellationToken.None);
        if (!res2.Success) throw new Exception($"Failed with code: {res2.ErrorCode}, message: {res2.ErrorMessage}");
        res2.Success.Should().BeTrue();

        var balance = await db.StockBalances.FirstOrDefaultAsync();
        balance.Should().NotBeNull();
        balance!.PhysicalQuantity.Should().Be(9);
    }

    [Fact]
    public async Task PurchaseOrder_BecomesPartiallyReceived_WhenOnlySomeItemsArrive()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var supplierId = Guid.NewGuid();

        // Setup Supplier
        var supplier = new Supplier { Id = supplierId, TenantId = tenantId, Name = "Supplier" };
        db.Suppliers.Add(supplier);

        // Setup Product
        var product = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Sku = "SKU-TEST-1", ProductType = "accessory" };
        db.Products.Add(product);
        db.ProductBarcodes.Add(new ProductBarcode { Id = Guid.NewGuid(), TenantId = tenantId, ProductId = product.Id, Barcode = "7891234567890" });

        // Setup Purchase Order
        var po = new PurchaseOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SupplierId = supplierId,
            Status = PurchaseOrderStatus.Approved,
            TotalAmount = 3000,
            Items = new List<PurchaseOrderItem>
            {
                new() { Id = Guid.NewGuid(), TenantId = tenantId, ProductId = product.Id, Description = "Lente Monofocal Hoya 1.67", QuantityOrdered = 20, QuantityReceived = 0, UnitCost = 150 }
            }
        };
        db.PurchaseOrders.Add(po);
        await db.SaveChangesAsync();

        var audit = new AuditLogService(db);
        var controller = new StockImportController(db, audit);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantId) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();

        // XML arrives with only 10 quantities (partial receipt)
        var accessKey = "35260612345678000199550010001234561001234567";
        var dto = new ImportXmlDto
        {
            XmlContent = GetSimulatedXml(accessKey, "12345678000199", "CODE-1", "7891234567890", qty: 10),
            PurchaseOrderId = po.Id,
            BranchId = branchId
        };

        var result = await controller.ConfirmImport(dto, CancellationToken.None);
        result.Should().BeOfType<OkObjectResult>();

        // Verify status transitions to partially_received
        var updatedPo = await db.PurchaseOrders.Include(p => p.Items).FirstOrDefaultAsync(p => p.Id == po.Id);
        updatedPo!.Status.Should().Be(PurchaseOrderStatus.PartiallyReceived);
        updatedPo.Items.First().QuantityReceived.Should().Be(10);
    }

    [Fact]
    public async Task CostDifference_CreatesDiscrepancy_WithoutAutoUpdatingCost()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        // Product cost = 100
        var product = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Sku = "SKU-TEST-1", ProductType = "accessory", Cost = 100 };
        db.Products.Add(product);
        db.ProductBarcodes.Add(new ProductBarcode { Id = Guid.NewGuid(), TenantId = tenantId, ProductId = product.Id, Barcode = "7891234567890" });
        await db.SaveChangesAsync();

        var audit = new AuditLogService(db);
        var controller = new StockImportController(db, audit);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantId) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();

        // XML cost = 150
        var accessKey = "35260612345678000199550010001234561001234567";
        var dto = new ImportXmlDto
        {
            XmlContent = GetSimulatedXml(accessKey, "12345678000199", "CODE-1", "7891234567890", qty: 10, unitCost: 150),
            BranchId = branchId
        };

        var result = await controller.ConfirmImport(dto, CancellationToken.None);
        result.Should().BeOfType<OkObjectResult>();

        // Product Cost must not be updated automatically
        var updatedProduct = await db.Products.FindAsync(product.Id);
        updatedProduct!.Cost.Should().Be(100);

        // Verification of discrepancy creation
        var discrepancy = await db.StockImportDiscrepancies.FirstOrDefaultAsync();
        discrepancy.Should().NotBeNull();
        discrepancy!.Type.Should().Be("cost");
        discrepancy.ExpectedValue.Should().Be("100.00");
        discrepancy.ReceivedValue.Should().Be("150.00");
    }
}
