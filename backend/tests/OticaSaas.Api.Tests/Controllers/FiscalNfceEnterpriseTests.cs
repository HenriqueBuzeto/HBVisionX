using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Security.Claims;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OticaSaas.Api.Contracts.Fiscal;
using OticaSaas.Api.Controllers;
using OticaSaas.Api.Fiscal;
using OticaSaas.Api.Options;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests.Controllers;

public sealed class FiscalNfceEnterpriseTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly FiscalPreflightValidator _preflight;
    private readonly FiscalNumberingService _numbering;
    private readonly FiscalProviderResolver _providerResolver;
    private readonly FiscalFileEnsurer _fileEnsurer;

    public FiscalNfceEnterpriseTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"fiscal_enterprise_test_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        _db = new TestAppDbContext(options);
        _preflight = new FiscalPreflightValidator(_db);
        _numbering = new FiscalNumberingService(_db, NullLogger<FiscalNumberingService>.Instance);

        var providerOptions = Microsoft.Extensions.Options.Options.Create(new FiscalProviderOptions
        {
            ProviderType = FiscalProviderType.Mock,
            Environment = FiscalEnvironment.Homologation
        });
        var httpClientFactory = new TestHttpClientFactory();
        var loggerFactory = new NullLoggerFactory();

        _providerResolver = new FiscalProviderResolver(_db, providerOptions, httpClientFactory, loggerFactory);
        var focusGateway = new FocusNFeGateway(_db, providerOptions, httpClientFactory);
        _fileEnsurer = new FiscalFileEnsurer(_db, focusGateway, NullLogger<FiscalFileEnsurer>.Instance);
    }

    public void Dispose()
    {
        _db.Dispose();
    }

    private FiscalNfceController CreateNfceController(Guid tenantId, Guid userId, bool workerEnabled = false)
    {
        var jobsOptions = Microsoft.Extensions.Options.Options.Create(new FiscalJobsOptions { Enabled = workerEnabled });
        var controller = new FiscalNfceController(
            _db,
            _preflight,
            _numbering,
            _providerResolver,
            _fileEnsurer,
            jobsOptions,
            NullLogger<FiscalNfceController>.Instance);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new("user_id", userId.ToString()),
            new("tenant_id", tenantId.ToString()),
            new(ClaimTypes.Role, "Admin")
        };

        var identity = new ClaimsIdentity(claims, "TestAuth");
        var principal = new ClaimsPrincipal(identity);

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = principal
            }
        };

        return controller;
    }

    private FiscalFilesController CreateFilesController(Guid tenantId, Guid userId)
    {
        var controller = new FiscalFilesController(_db);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new("user_id", userId.ToString()),
            new("tenant_id", tenantId.ToString()),
            new(ClaimTypes.Role, "Admin")
        };
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")) }
        };
        return controller;
    }

    private FiscalDocumentCancelController CreateCancelController(Guid tenantId, Guid userId)
    {
        var controller = new FiscalDocumentCancelController(_db);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new("user_id", userId.ToString()),
            new("tenant_id", tenantId.ToString()),
            new(ClaimTypes.Role, "Admin")
        };
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")) }
        };
        return controller;
    }

    private async Task<(Guid TenantId, Guid BranchId, Guid SaleId)> SeedValidSaleAsync(bool populateFullFiscal = true)
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var saleId = Guid.NewGuid();
        var prodId = Guid.NewGuid();

        var branch = new Branch
        {
            Id = branchId,
            TenantId = tenantId,
            Name = "Filial Matriz",
            Address = "{\"logradouro\":\"Rua Teste\",\"numero\":\"123\",\"bairro\":\"Centro\",\"cep\":\"01001-000\"}"
        };
        _db.Branches.Add(branch);

        if (populateFullFiscal)
        {
            _db.FiscalCompanySettings.Add(new FiscalCompanySettings
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                Cnpj = "12345678000195",
                Ie = "123456789",
                Crt = "1",
                CscId = "000001",
                CscToken = "ABCDEF123456"
            });

            _db.FiscalSeries.Add(new FiscalSeries
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                Model = "65",
                Environment = "homologation",
                Series = 1,
                NextNumber = 101,
                Status = "active"
            });

            _db.ProductFiscalProfiles.Add(new ProductFiscalProfile
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ProductId = prodId,
                Ncm = "90031100",
                CfopSaidaInterna = "5102"
            });
        }

        var sale = new Sale
        {
            Id = saleId,
            TenantId = tenantId,
            BranchId = branchId,
            Status = "completed",
            TotalAmount = 250m,
            SubtotalAmount = 250m
        };

        sale.Items.Add(new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = saleId,
            ProductId = prodId,
            Description = "Armação RayBan 5228",
            Quantity = 1,
            UnitPrice = 250m,
            LineTotal = 250m
        });

        _db.Sales.Add(sale);

        _db.SalePayments.Add(new SalePayment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleId = saleId,
            Method = "pix",
            Amount = 250m
        });

        await _db.SaveChangesAsync();
        return (tenantId, branchId, saleId);
    }

    [Fact]
    public async Task IssueNfceFromSale_SyncMock_ReturnsAuthorized_AndPersistsFiles()
    {
        MockFiscalProvider.AlwaysAuthorize = true;
        MockFiscalProvider.AlwaysReject = false;
        MockFiscalProvider.ForceContingency = false;

        var (tenantId, branchId, saleId) = await SeedValidSaleAsync(populateFullFiscal: true);
        var controller = CreateNfceController(tenantId, Guid.NewGuid(), workerEnabled: false);

        var result = await controller.FromSale(saleId, CancellationToken.None);

        result.Result.Should().BeOfType<OkObjectResult>();
        var ok = (OkObjectResult)result.Result!;
        var resp = (IssueNfceFromSaleResponse)ok.Value!;

        resp.Status.Should().Be("authorized");
        resp.FiscalDocumentId.Should().NotBeNullOrWhiteSpace();

        var docGuid = Guid.Parse(resp.FiscalDocumentId);
        var doc = await _db.FiscalDocuments.Include(d => d.Files).FirstOrDefaultAsync(d => d.Id == docGuid);
        doc.Should().NotBeNull();
        doc!.Status.Should().Be("authorized");
        doc.Number.Should().Be(101);
        doc.Series.Should().Be(1);
        doc.AccessKey.Should().HaveLength(44);
        doc.Files.Should().HaveCount(2); // XML e PDF
    }

    [Fact]
    public async Task IssueNfceFromSale_PreflightMissingNcm_ReturnsBadRequest_AndRejectsDocument()
    {
        var (tenantId, branchId, saleId) = await SeedValidSaleAsync(populateFullFiscal: false);
        // Sem product fiscal profile
        _db.FiscalCompanySettings.Add(new FiscalCompanySettings
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            Cnpj = "12345678000195",
            Ie = "123456789",
            Crt = "1",
            CscId = "000001",
            CscToken = "ABCDEF123456"
        });
        _db.FiscalSeries.Add(new FiscalSeries
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            Model = "65",
            Environment = "homologation",
            Series = 1,
            NextNumber = 1,
            Status = "active"
        });
        await _db.SaveChangesAsync();

        var controller = CreateNfceController(tenantId, Guid.NewGuid(), workerEnabled: false);

        var result = await controller.FromSale(saleId, CancellationToken.None);

        result.Result.Should().BeOfType<BadRequestObjectResult>();
        var bad = (BadRequestObjectResult)result.Result!;
        bad.Value.ToString().Should().Contain("NCM");
    }

    [Fact]
    public async Task IssueNfceFromSale_Idempotency_ReturnsExistingDocumentWithoutDuplication()
    {
        MockFiscalProvider.AlwaysAuthorize = true;
        MockFiscalProvider.AlwaysReject = false;

        var (tenantId, branchId, saleId) = await SeedValidSaleAsync(populateFullFiscal: true);
        var controller = CreateNfceController(tenantId, Guid.NewGuid(), workerEnabled: false);

        // Primeira chamada
        var res1 = await controller.FromSale(saleId, CancellationToken.None);
        res1.Result.Should().BeOfType<OkObjectResult>();
        var docId1 = ((IssueNfceFromSaleResponse)((OkObjectResult)res1.Result!).Value!).FiscalDocumentId;

        // Segunda chamada para a mesma venda
        var res2 = await controller.FromSale(saleId, CancellationToken.None);
        res2.Result.Should().BeOfType<OkObjectResult>();
        var docId2 = ((IssueNfceFromSaleResponse)((OkObjectResult)res2.Result!).Value!).FiscalDocumentId;

        docId1.Should().Be(docId2);

        var totalDocs = await _db.FiscalDocuments.CountAsync(d => d.SaleId == saleId);
        totalDocs.Should().Be(1);
    }

    [Fact]
    public async Task IssueNfceFromSale_MultiTenantIsolation_BlocksOtherTenantAccess()
    {
        var (tenantId, branchId, saleId) = await SeedValidSaleAsync(populateFullFiscal: true);
        var attackerTenantId = Guid.NewGuid();
        var controller = CreateNfceController(attackerTenantId, Guid.NewGuid(), workerEnabled: false);

        var result = await controller.FromSale(saleId, CancellationToken.None);

        result.Result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact]
    public async Task DownloadFile_ReturnsValidFileResult_WithIntegrity()
    {
        var (tenantId, branchId, saleId) = await SeedValidSaleAsync(populateFullFiscal: true);
        var docId = Guid.NewGuid();
        var fileId = Guid.NewGuid();
        var xmlContent = "<NFe><infNFe Id=\"NFe35260112345678000195650010000001011000001010\"/></NFe>";
        var xmlBytes = Encoding.UTF8.GetBytes(xmlContent);

        _db.FiscalDocuments.Add(new FiscalDocument
        {
            Id = docId,
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = saleId,
            Status = "authorized"
        });

        _db.FiscalFiles.Add(new FiscalFile
        {
            Id = fileId,
            TenantId = tenantId,
            BranchId = branchId,
            FiscalDocumentId = docId,
            FileType = "xml_authorized",
            StorageKey = "path/to/authorized.xml",
            ContentBase64 = Convert.ToBase64String(xmlBytes),
            SizeBytes = xmlBytes.Length
        });
        await _db.SaveChangesAsync();

        var controller = CreateFilesController(tenantId, Guid.NewGuid());
        var actionResult = await controller.Download(fileId, CancellationToken.None);

        actionResult.Should().BeOfType<FileContentResult>();
        var fileResult = (FileContentResult)actionResult;
        fileResult.ContentType.Should().Be("application/xml");
        Encoding.UTF8.GetString(fileResult.FileContents).Should().Be(xmlContent);
    }

    [Fact]
    public async Task CancelDocument_Within30Minutes_SucceedsAndAudits()
    {
        var (tenantId, branchId, saleId) = await SeedValidSaleAsync(populateFullFiscal: true);
        var docId = Guid.NewGuid();

        _db.FiscalDocuments.Add(new FiscalDocument
        {
            Id = docId,
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = saleId,
            Status = "authorized",
            AuthorizedAt = DateTimeOffset.UtcNow.AddMinutes(-5) // 5 minutos atrás (dentro dos 30)
        });
        await _db.SaveChangesAsync();

        var controller = CreateCancelController(tenantId, Guid.NewGuid());
        var result = await controller.Cancel(docId, new OticaSaas.Api.Controllers.CancelFiscalDocumentRequest("Cancelamento por desistência do cliente na loja", null), CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();

        var updatedDoc = await _db.FiscalDocuments.FindAsync(docId);
        updatedDoc!.Status.Should().Be("cancelled");
        updatedDoc.CancelledAt.Should().NotBeNull();
        updatedDoc.CancellationReason.Should().Contain("Cancelamento por desistência");
    }

    private sealed class TestHttpClientFactory : System.Net.Http.IHttpClientFactory
    {
        public System.Net.Http.HttpClient CreateClient(string name) => new();
    }
}
