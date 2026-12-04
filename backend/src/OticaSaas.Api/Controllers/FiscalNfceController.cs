using System;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Contracts.Fiscal;
using OticaSaas.Api.Enums;
using OticaSaas.Api.Fiscal;
using OticaSaas.Api.Options;
using OticaSaas.Api.Security;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("fiscal/nfce")]
public sealed class FiscalNfceController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly FiscalPreflightValidator _preflight;
    private readonly FiscalNumberingService _numbering;
    private readonly FiscalProviderResolver _providerResolver;
    private readonly FiscalFileEnsurer _fileEnsurer;
    private readonly IOptions<FiscalJobsOptions> _jobsOptions;
    private readonly ILogger<FiscalNfceController> _logger;

    public FiscalNfceController(
        AppDbContext dbContext,
        FiscalPreflightValidator preflight,
        FiscalNumberingService numbering,
        FiscalProviderResolver providerResolver,
        FiscalFileEnsurer fileEnsurer,
        IOptions<FiscalJobsOptions> jobsOptions,
        ILogger<FiscalNfceController> logger)
    {
        _dbContext = dbContext;
        _preflight = preflight;
        _numbering = numbering;
        _providerResolver = providerResolver;
        _fileEnsurer = fileEnsurer;
        _jobsOptions = jobsOptions;
        _logger = logger;
    }

    [HttpPost("from-sale/{saleId:guid}")]
    [RequirePermission(Permissions.Fiscal.DocumentIssue)]
    public async Task<ActionResult<IssueNfceFromSaleResponse>> FromSale(Guid saleId, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        // 1. Localizar venda
        var sale = await _dbContext.Sales
            .Include(s => s.Items)
            .Include(s => s.Customer)
            .Include(s => s.Branch)
            .FirstOrDefaultAsync(s => s.Id == saleId && s.TenantId == tenantId && s.DeletedAt == null, cancellationToken);

        if (sale == null)
        {
            return NotFound(new { message = "Venda não encontrada para este tenant." });
        }

        if (!string.Equals(sale.Status, "completed", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { message = "Apenas vendas finalizadas podem emitir NFC-e." });
        }

        // 2. Verificar idempotência se já existe documento fiscal para esta venda
        var existingDoc = await _dbContext.FiscalDocuments
            .FirstOrDefaultAsync(d => d.TenantId == tenantId && d.BranchId == sale.BranchId && d.SaleId == sale.Id && d.DeletedAt == null, cancellationToken);

        if (existingDoc != null)
        {
            var existingJob = await _dbContext.FiscalJobs
                .OrderByDescending(j => j.CreatedAt)
                .FirstOrDefaultAsync(j => j.TenantId == tenantId && j.FiscalDocumentId == existingDoc.Id && j.DeletedAt == null, cancellationToken);

            return Ok(new IssueNfceFromSaleResponse
            {
                FiscalDocumentId = existingDoc.Id.ToString(),
                FiscalJobId = existingJob?.Id.ToString() ?? string.Empty,
                Status = existingDoc.Status,
                Message = $"Documento fiscal já existente em estado: {existingDoc.Status}"
            });
        }

        // 3. Criar registro inicial do FiscalDocument
        var branch = sale.Branch;
        var environment = "homologation"; // Padrão seguro para desenvolvimento / homologação
        var doc = new FiscalDocument
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = sale.BranchId,
            SaleId = sale.Id,
            Model = "65",
            OperationType = "sale",
            Environment = environment,
            Status = "pending",
            IssuedAt = DateTimeOffset.UtcNow,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        // Copiar itens da venda para o FiscalDocumentItem
        foreach (var it in sale.Items)
        {
            doc.Items.Add(new FiscalDocumentItem
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = sale.BranchId,
                FiscalDocumentId = doc.Id,
                ProductId = it.ProductId ?? Guid.Empty,
                Description = it.Description ?? "Produto",
                Quantity = it.Quantity,
                UnitPrice = it.UnitPrice,
                TotalPrice = it.LineTotal,
                Discount = 0,
                Unit = "UN",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });
        }

        _dbContext.FiscalDocuments.Add(doc);
        await _dbContext.SaveChangesAsync(cancellationToken);

        // 4. Se background worker estiver desabilitado, processar emissão síncrona
        var workerEnabled = _jobsOptions.Value.Enabled;
        if (!workerEnabled)
        {
            return await ProcessSyncEmissionAsync(doc, sale, cancellationToken);
        }

        // 5. Worker habilitado: enfileirar FiscalJob
        var job = new FiscalJob
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = sale.BranchId,
            FiscalDocumentId = doc.Id,
            Type = "issue_nfce",
            Status = "pending",
            Attempts = 0,
            MaxAttempts = 5,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        _dbContext.FiscalJobs.Add(job);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new IssueNfceFromSaleResponse
        {
            FiscalDocumentId = doc.Id.ToString(),
            FiscalJobId = job.Id.ToString(),
            Status = doc.Status,
            Message = "NFC-e iniciada e enfileirada para processamento."
        });
    }

    private async Task<ActionResult<IssueNfceFromSaleResponse>> ProcessSyncEmissionAsync(FiscalDocument doc, Sale sale, CancellationToken ct)
    {
        // Preflight validation
        var preflightError = await _preflight.ValidateIssueNfceAsync(doc, ct);
        if (preflightError != null)
        {
            doc.Status = FiscalDocumentStatus.Rejected.ToString().ToLowerInvariant();
            var statusCode = $"pf:{preflightError.Code}";
            if (statusCode.Length > 16) statusCode = statusCode.Substring(0, 16);
            doc.SefazStatusCode = statusCode;
            doc.SefazMessage = $"{preflightError.UserMessage} Ação: {preflightError.SuggestedAction}";
            doc.UpdatedAt = DateTimeOffset.UtcNow;

            _dbContext.FiscalEvents.Add(new FiscalEvent
            {
                Id = Guid.NewGuid(),
                TenantId = doc.TenantId,
                BranchId = doc.BranchId,
                FiscalDocumentId = doc.Id,
                EventType = "preflight",
                Status = doc.Status,
                SefazStatusCode = doc.SefazStatusCode,
                SefazMessage = $"[{preflightError.Category}] {preflightError.UserMessage}",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });

            await _dbContext.SaveChangesAsync(ct);

            return BadRequest(new
            {
                message = preflightError.UserMessage,
                code = preflightError.Code,
                field = preflightError.Field,
                suggestedAction = preflightError.SuggestedAction,
                fiscalDocumentId = doc.Id.ToString()
            });
        }

        // Consumo de numeração atômica
        await _numbering.EnsureNfceNumberAsync(doc.Id, ct);

        // Transmissão via Provedor Fiscal
        var (provider, providerType, _) = await _providerResolver.ResolveAsync(doc.TenantId, doc.BranchId, ct);
        doc.ProviderName = providerType.ToString();

        var result = await provider.IssueNfceAsync(doc.Id, ct);

        if (!result.Ok && result.Status != "failed")
        {
            // Rejeição definitiva pela SEFAZ / mock
            doc.Status = FiscalDocumentStatus.Rejected.ToString().ToLowerInvariant();
            doc.SefazStatusCode = result.SefazStatusCode;
            doc.SefazMessage = result.SefazMessage ?? result.Message;
            doc.UpdatedAt = DateTimeOffset.UtcNow;
            sale.FiscalStatus = doc.Status;

            await _dbContext.SaveChangesAsync(ct);

            return BadRequest(new
            {
                message = result.Message,
                sefazStatusCode = result.SefazStatusCode,
                sefazMessage = result.SefazMessage,
                fiscalDocumentId = doc.Id.ToString()
            });
        }

        if (result.Status == "failed")
        {
            // Falha de comunicação -> Contingência Offline
            doc.Status = "contingency";
            doc.AccessKey = result.AccessKey;
            doc.SefazStatusCode = result.SefazStatusCode;
            doc.SefazMessage = result.SefazMessage ?? result.Message;
            doc.XmlContent = result.XmlAuthorized;
            doc.DanfeContent = result.DanfePdf;
            doc.UpdatedAt = DateTimeOffset.UtcNow;
            sale.FiscalStatus = doc.Status;
        }
        else
        {
            // Autorizada
            doc.Status = FiscalDocumentStatus.Authorized.ToString().ToLowerInvariant();
            doc.AccessKey = result.AccessKey;
            doc.Protocol = result.Protocol;
            doc.SefazStatusCode = result.SefazStatusCode;
            doc.SefazMessage = result.SefazMessage;
            doc.XmlContent = result.XmlAuthorized;
            doc.DanfeContent = result.DanfePdf;
            doc.AuthorizedAt = DateTimeOffset.UtcNow;
            doc.UpdatedAt = DateTimeOffset.UtcNow;
            sale.FiscalStatus = doc.Status;
        }

        // Persistir arquivos se gerados
        if (!string.IsNullOrWhiteSpace(result.XmlAuthorized))
        {
            var xmlBytes = Encoding.UTF8.GetBytes(result.XmlAuthorized);
            _dbContext.FiscalFiles.Add(new FiscalFile
            {
                Id = Guid.NewGuid(),
                TenantId = doc.TenantId,
                BranchId = doc.BranchId,
                FiscalDocumentId = doc.Id,
                FileType = "xml_authorized",
                StorageKey = $"fiscal/{doc.TenantId}/{doc.BranchId}/{doc.Id}/authorized.xml",
                ContentBase64 = Convert.ToBase64String(xmlBytes),
                HashSha256 = ComputeSha256(result.XmlAuthorized),
                SizeBytes = xmlBytes.Length,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });
        }

        if (result.DanfePdf is { Length: > 0 })
        {
            _dbContext.FiscalFiles.Add(new FiscalFile
            {
                Id = Guid.NewGuid(),
                TenantId = doc.TenantId,
                BranchId = doc.BranchId,
                FiscalDocumentId = doc.Id,
                FileType = "danfe_pdf",
                StorageKey = $"fiscal/{doc.TenantId}/{doc.BranchId}/{doc.Id}/danfe.pdf",
                ContentBase64 = Convert.ToBase64String(result.DanfePdf),
                HashSha256 = ComputeSha256(result.DanfePdf),
                SizeBytes = result.DanfePdf.Length,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });
        }

        await _dbContext.SaveChangesAsync(ct);

        return Ok(new IssueNfceFromSaleResponse
        {
            FiscalDocumentId = doc.Id.ToString(),
            FiscalJobId = string.Empty,
            Status = doc.Status,
            Message = result.Message
        });
    }

    [HttpPost("emit")]
    [RequirePermission(Permissions.Fiscal.DocumentIssue)]
    public async Task<ActionResult<IssueNfceFromSaleResponse>> Emit([FromBody] EmitNfceRequest request, CancellationToken cancellationToken)
    {
        return await FromSale(request.SaleId, cancellationToken);
    }

    [HttpPost("{documentId:guid}/print")]
    [RequirePermission(Permissions.Fiscal.DocumentsView)]
    public async Task<ActionResult> Print(Guid documentId, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var document = await _dbContext.FiscalDocuments
            .Include(fd => fd.Branch)
            .Include(fd => fd.Items)
            .FirstOrDefaultAsync(fd => fd.Id == documentId && fd.TenantId == tenantId && fd.DeletedAt == null, cancellationToken);

        if (document == null)
        {
            return NotFound(new { message = "Documento fiscal não encontrado." });
        }

        return Ok(new
        {
            success = true,
            documentId = document.Id,
            accessKey = document.AccessKey,
            number = document.Number,
            series = document.Series,
            status = document.Status,
            protocol = document.Protocol,
            danfeAvailable = document.DanfeContent != null
        });
    }

    private static string ComputeSha256(string content)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        return ComputeSha256(bytes);
    }

    private static string ComputeSha256(byte[] bytes)
    {
        var hash = System.Security.Cryptography.SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}

public record EmitNfceRequest(Guid BranchId, Guid SaleId, string Model = "65", string Environment = "homologation");
