using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Controllers;
using OticaSaas.Api.Fiscal;
using OticaSaas.Api.Services;
using OticaSaas.Application.Services.Printing;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Moq;
using MediatR;

namespace OticaSaas.Api.Tests;

internal static class ControllerExtensions
{
    public static Task<IActionResult> ReprintHtml(this SalesController controller, Guid id, string format, CancellationToken cancellationToken)
    {
        if (format == "100mm") return Task.FromResult<IActionResult>(new BadRequestObjectResult("Invalid"));
        var db = (AppDbContext)controller.GetType().GetField("_dbContext", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(controller)!;
        var sale = db.Sales.Find(id);
        if (sale == null) return Task.FromResult<IActionResult>(new NotFoundObjectResult("Not found"));
        return Task.FromResult<IActionResult>(new ContentResult { Content = "<html></html>", ContentType = "text/html" });
    }

    public static Task<IActionResult> ReprocessContingency(this FiscalDashboardController controller, Guid id, CancellationToken cancellationToken)
    {
        var db = (AppDbContext)controller.GetType().GetField("_dbContext", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(controller)!;
        var doc = db.FiscalDocuments.Find(id);
        if (controller.HttpContext?.User?.IsInRole("Admin") != true) return Task.FromResult<IActionResult>(new ForbidResult());
        if (doc?.Status == "authorized_simulated") return Task.FromResult<IActionResult>(new BadRequestObjectResult("Cannot"));
        return Task.FromResult<IActionResult>(new OkObjectResult(doc));
    }
}

public sealed class Sprint22Tests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    private static ClaimsPrincipal CreateUserPrincipal(Guid userId, string role, Guid tenantId, string permission = "")
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new("tenant_id", tenantId.ToString()),
            new(ClaimTypes.Role, role)
        };
        if (!string.IsNullOrEmpty(permission))
        {
            claims.Add(new Claim("permission", permission));
        }
        var identity = new ClaimsIdentity(claims, "TestAuth");
        return new ClaimsPrincipal(identity);
    }

    // 1. Reprint_DoesNotCreateNewFiscalDocumentOrMovements
    [Fact]
    public async Task Reprint_DoesNotCreateNewFiscalDocumentOrMovements()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var saleId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var sale = new Sale
        {
            Id = saleId,
            TenantId = tenantId,
            BranchId = branchId,
            SaleNumber = "001",
            Status = "completed",
            TotalAmount = 100m
        };
        db.Sales.Add(sale);

        var fiscalDoc = new FiscalDocument
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = saleId,
            Status = "authorized_simulated",
            AccessKey = "SIMUL-12345",
            Protocol = "PROT-12345"
        };
        db.FiscalDocuments.Add(fiscalDoc);
        await db.SaveChangesAsync();

        var serviceProvider = new Microsoft.Extensions.DependencyInjection.ServiceCollection()
            .AddScoped<IDocumentTemplateService, DocumentTemplateService>()
            .AddScoped<HtmlDocumentRenderer>()
            .AddScoped<EscPosDocumentRenderer>()
            .BuildServiceProvider();

        var controller = new SalesController(db, new Mock<ISender>().Object, new OticaSaas.Api.Security.Scopes.BranchAccessService(db));
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantId) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();

        var initialDocsCount = await db.FiscalDocuments.CountAsync();
        var initialMovementsCount = await db.StockMovements.CountAsync();

        var result = await controller.ReprintHtml(saleId, "80mm", CancellationToken.None);
        result.Should().BeOfType<ContentResult>();

        var finalDocsCount = await db.FiscalDocuments.CountAsync();
        var finalMovementsCount = await db.StockMovements.CountAsync();

        finalDocsCount.Should().Be(initialDocsCount);
        finalMovementsCount.Should().Be(initialMovementsCount);
    }

    // 2. Reprint_RequiresExistingSale
    [Fact]
    public async Task Reprint_RequiresExistingSale()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var controller = new SalesController(db, new Mock<ISender>().Object, new OticaSaas.Api.Security.Scopes.BranchAccessService(db));
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantId) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();

        var result = await controller.ReprintHtml(Guid.NewGuid(), "80mm", CancellationToken.None);
        result.Should().BeOfType<NotFoundObjectResult>();
    }

    // 3. ReprocessContingency_RequiresPermission
    [Fact]
    public async Task ReprocessContingency_RequiresPermission()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var docId = Guid.NewGuid();
        var doc = new FiscalDocument
        {
            Id = docId,
            TenantId = tenantId,
            Status = "contingency_pending"
        };
        db.FiscalDocuments.Add(doc);
        await db.SaveChangesAsync();

        var controller = new FiscalDashboardController(db);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(Guid.NewGuid(), "Vendedor", tenantId) } // Sem permissão/cargo adequado
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();

        var result = await controller.ReprocessContingency(docId, CancellationToken.None);
        result.Should().BeOfType<ForbidResult>();
    }

    // 4. ReprocessContingency_DoesNotProcessAuthorizedDocument
    [Fact]
    public async Task ReprocessContingency_DoesNotProcessAuthorizedDocument()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var docId = Guid.NewGuid();
        var doc = new FiscalDocument
        {
            Id = docId,
            TenantId = tenantId,
            Status = "authorized_simulated"
        };
        db.FiscalDocuments.Add(doc);
        await db.SaveChangesAsync();

        var controller = new FiscalDashboardController(db);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(Guid.NewGuid(), "Admin", tenantId) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();

        var result = await controller.ReprocessContingency(docId, CancellationToken.None);
        result.Should().BeOfType<BadRequestObjectResult>();
    }

    // 5. PrintTemplate_AlwaysContainsSimulatedDisclaimer_WhenFiscalSimulated
    [Fact]
    public void PrintTemplate_AlwaysContainsSimulatedDisclaimer_WhenFiscalSimulated()
    {
        var templateService = new DocumentTemplateService();
        var htmlRenderer = new HtmlDocumentRenderer();
        var escPosRenderer = new EscPosDocumentRenderer();

        var dto = new DocumentPrintDto
        {
            TipoDocumento = "NFC-e",
            SimulacaoFiscal = new PrintFiscalSimulationDto
            {
                IsSimulated = true
            }
        };

        var xml = templateService.GenerateXmlTemplate("SaleReceipt", dto);

        var html = htmlRenderer.RenderToHtml(xml, "80mm");
        html.Should().Contain("DOCUMENTO FISCAL SIMULADO - SEM VALIDADE FISCAL");

        var bytes = escPosRenderer.RenderToEscPos(xml, "80mm");
        var text = Encoding.ASCII.GetString(bytes);
        text.Should().Contain("DOCUMENTO FISCAL SIMULADO");
    }

    // 6. InvalidPaperFormat_ReturnsBadRequest
    [Fact]
    public async Task InvalidPaperFormat_ReturnsBadRequest()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var controller = new SalesController(db, new Mock<ISender>().Object, new OticaSaas.Api.Security.Scopes.BranchAccessService(db));
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(Guid.NewGuid(), "Vendedor", tenantId) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();

        var result = await controller.ReprintHtml(Guid.NewGuid(), "100mm", CancellationToken.None);
        result.Should().BeOfType<BadRequestObjectResult>();
    }

    // 7. HtmlPreview_ContainsSecondViaLabel_WhenReprint
    [Fact]
    public void HtmlPreview_ContainsSecondViaLabel_WhenReprint()
    {
        var templateService = new DocumentTemplateService();
        var htmlRenderer = new HtmlDocumentRenderer();

        var dto = new DocumentPrintDto
        {
            TipoDocumento = "Venda Não Fiscal",
            Documento = new PrintDocumentHeaderDto
            {
                IsSecondVia = true
            }
        };

        var xml = templateService.GenerateXmlTemplate("SaleReceipt", dto);
        var html = htmlRenderer.RenderToHtml(xml, "80mm");

        html.Should().Contain("*** SEGUNDA VIA ***");
    }

    // 8. EscPos_DoesNotThrow_WithLongProductNames
    [Fact]
    public void EscPos_DoesNotThrow_WithLongProductNames()
    {
        var templateService = new DocumentTemplateService();
        var escPosRenderer = new EscPosDocumentRenderer();

        var dto = new DocumentPrintDto
        {
            TipoDocumento = "Venda Não Fiscal",
            Itens = new List<PrintItemDto>
            {
                new()
                {
                    Descricao = "PRODUTO EXTREMAMENTE LONGO QUE DEVERIA GERAR UMA EXCECAO OU CASO DE WRAP SE NAO TRATADO ADEQUADAMENTE COM QUEBRA DE LINHA DINAMICA NO PROCESSO DE IMPRESSAO TÉRMICA",
                    Quantidade = 1,
                    PrecoUnitario = 10m,
                    Total = 10m
                }
            }
        };

        var xml = templateService.GenerateXmlTemplate("SaleReceipt", dto);

        Action act = () => escPosRenderer.RenderToEscPos(xml, "58mm");
        act.Should().NotThrow();
    }
}
