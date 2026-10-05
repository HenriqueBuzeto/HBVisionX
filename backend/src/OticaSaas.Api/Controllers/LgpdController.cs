using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common;
using OticaSaas.Domain.Common;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Api.Security;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/lgpd")]
public sealed class LgpdController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly IEncryptionService _encryptionService;
    private readonly ICurrentUser _currentUser;
    private readonly ICurrentTenant _currentTenant;
    private readonly AuditWriter _auditWriter;
    private readonly ILogger<LgpdController> _logger;

    public LgpdController(
        AppDbContext dbContext,
        IEncryptionService encryptionService,
        ICurrentUser currentUser,
        ICurrentTenant currentTenant,
        AuditWriter auditWriter,
        ILogger<LgpdController> logger)
    {
        _dbContext = dbContext;
        _encryptionService = encryptionService;
        _currentUser = currentUser;
        _currentTenant = currentTenant;
        _auditWriter = auditWriter;
        _logger = logger;
    }

    [HttpGet("export/{customerId}")]
    public async Task<IActionResult> Export(Guid customerId, CancellationToken cancellationToken)
    {
        var correlationId = HttpContext.Request.Headers["X-Correlation-ID"].ToString();
        if (string.IsNullOrEmpty(correlationId)) correlationId = Guid.NewGuid().ToString();

        var tenantId = _currentTenant.TenantId;
        if (tenantId == null)
        {
            return Unauthorized("Tenant não autenticado");
        }

        // Verify permissions
        if (!_currentUser.HasPermission("lgpd.export") || !_currentUser.HasPermission("customers.sensitive.export"))
        {
            await LogAuditAsync(tenantId.Value, customerId, "lgpd.export.denied", "Acesso negado: falta de permissão lgpd.export ou customers.sensitive.export", correlationId, "Failure", cancellationToken);
            return Forbid();
        }

        // Fetch customer (with tenant isolation)
        var customer = await _dbContext.Customers
            .FirstOrDefaultAsync(c => c.Id == customerId && c.TenantId == tenantId && c.DeletedAt == null, cancellationToken);

        if (customer == null)
        {
            return NotFound("Cliente não encontrado");
        }

        // Fetch related data
        var consents = await _dbContext.CustomerConsents
            .Where(cc => cc.CustomerId == customerId && cc.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        var sales = await _dbContext.Sales
            .Where(s => s.CustomerId == customerId && s.DeletedAt == null)
            .ToListAsync(cancellationToken);

        var receivables = await _dbContext.FinancialReceivables
            .Where(r => r.CustomerId == customerId && r.DeletedAt == null)
            .ToListAsync(cancellationToken);

        // Build data structure (decrypting sensitive data since user has sensitive export permission)
        var exportData = new
        {
            Customer = new
            {
                customer.Id,
                customer.TenantId,
                customer.OriginBranchId,
                customer.Name,
                Cpf = _encryptionService.Decrypt(customer.Cpf),
                customer.Rg,
                customer.BirthDate,
                customer.Gender,
                Email = _encryptionService.Decrypt(customer.Email),
                Phone = _encryptionService.Decrypt(customer.Phone),
                customer.Whatsapp,
                customer.Address,
                customer.Tags,
                Notes = _encryptionService.Decrypt(customer.Notes),
                customer.CustomerType,
                customer.IsAnonymized,
                customer.AnonymizedAt
            },
            Consents = consents.Select(c => new
            {
                c.Id,
                c.AcceptsWhatsapp,
                c.AcceptsEmail,
                c.AcceptsSms,
                c.AcceptsMarketing,
                c.AcceptsPostSaleTransactional,
                c.OptOutGeneral,
                c.ConsentSource,
                c.ConsentIpAddress,
                c.ConsentUserAgent
            }),
            Sales = sales.Select(s => new
            {
                s.Id,
                s.BranchId,
                s.SaleNumber,
                s.Status,
                s.TotalAmount,
                s.SoldAt
            }),
            Receivables = receivables.Select(r => new
            {
                r.Id,
                r.BranchId,
                r.Amount,
                r.DueDate,
                r.PaidDate,
                r.Status
            })
        };

        var jsonData = JsonSerializer.Serialize(exportData, new JsonSerializerOptions { WriteIndented = true });

        // Generate minimal structurally valid PDF report
        var pdfContent = new StringBuilder();
        pdfContent.AppendLine("%PDF-1.4");
        pdfContent.AppendLine("1 0 obj");
        pdfContent.AppendLine("<< /Type /Catalog /Pages 2 0 R >>");
        pdfContent.AppendLine("endobj");
        pdfContent.AppendLine("2 0 obj");
        pdfContent.AppendLine("<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
        pdfContent.AppendLine("endobj");
        pdfContent.AppendLine("3 0 obj");
        pdfContent.AppendLine("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R >>");
        pdfContent.AppendLine("endobj");
        pdfContent.AppendLine("4 0 obj");
        pdfContent.AppendLine("<< /Length 200 >>");
        pdfContent.AppendLine("stream");
        pdfContent.AppendLine("BT");
        pdfContent.AppendLine("/F1 24 Tf");
        pdfContent.AppendLine("100 750 Td");
        pdfContent.AppendLine($"(Relatorio de Exportacao de Dados - LGPD) Tj");
        pdfContent.AppendLine("100 -50 Td");
        pdfContent.AppendLine($"(Nome: {customer.Name}) Tj");
        pdfContent.AppendLine("100 -30 Td");
        pdfContent.AppendLine($"(Tenant ID: {customer.TenantId}) Tj");
        pdfContent.AppendLine("ET");
        pdfContent.AppendLine("endstream");
        pdfContent.AppendLine("endobj");
        pdfContent.AppendLine("xref");
        pdfContent.AppendLine("0 5");
        pdfContent.AppendLine("0000000000 65535 f");
        pdfContent.AppendLine("0000000009 00000 n");
        pdfContent.AppendLine("0000000058 00000 n");
        pdfContent.AppendLine("0000000115 00000 n");
        pdfContent.AppendLine("0000000210 00000 n");
        pdfContent.AppendLine("trailer");
        pdfContent.AppendLine("<< /Size 5 /Root 1 0 R >>");
        pdfContent.AppendLine("startxref");
        pdfContent.AppendLine("310");
        pdfContent.AppendLine("%%EOF");

        var pdfBytes = Encoding.UTF8.GetBytes(pdfContent.ToString());

        using var memoryStream = new MemoryStream();
        using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
        {
            var jsonEntry = archive.CreateEntry("customer-data.json");
            using (var writer = new StreamWriter(jsonEntry.Open()))
            {
                writer.Write(jsonData);
            }

            var pdfEntry = archive.CreateEntry("customer-report.pdf");
            using (var stream = pdfEntry.Open())
            {
                stream.Write(pdfBytes, 0, pdfBytes.Length);
            }
        }

        memoryStream.Position = 0;

        await LogAuditAsync(tenantId.Value, customerId, "lgpd.export.success", "Exportação LGPD efetuada com sucesso", correlationId, "Success", cancellationToken);

        return File(memoryStream.ToArray(), "application/zip", $"customer-export-{customerId}.zip");
    }

    [HttpPost("anonymize/{customerId}")]
    public async Task<IActionResult> Anonymize(Guid customerId, CancellationToken cancellationToken)
    {
        var correlationId = HttpContext.Request.Headers["X-Correlation-ID"].ToString();
        if (string.IsNullOrEmpty(correlationId)) correlationId = Guid.NewGuid().ToString();

        var tenantId = _currentTenant.TenantId;
        if (tenantId == null)
        {
            return Unauthorized("Tenant não autenticado");
        }

        if (!_currentUser.HasPermission("lgpd.anonymize"))
        {
            await LogAuditAsync(tenantId.Value, customerId, "lgpd.anonymize.denied", "Acesso negado: falta de permissão lgpd.anonymize", correlationId, "Failure", cancellationToken);
            return Forbid();
        }

        var customer = await _dbContext.Customers
            .Include(c => c.CustomerTags)
            .FirstOrDefaultAsync(c => c.Id == customerId && c.TenantId == tenantId && c.DeletedAt == null, cancellationToken);

        if (customer == null)
        {
            return NotFound("Cliente não encontrado");
        }

        // Perform anonymization
        customer.Name = "Cliente Anonimizado LGPD";
        customer.Cpf = null;
        customer.Email = $"anon-{customerId}@lgpd.local";
        customer.Phone = null;
        customer.Whatsapp = null;
        customer.Address = null;
        customer.Tags = null;
        customer.Notes = "Dados anonimizados por solicitacao LGPD";
        customer.IsAnonymized = true;
        customer.AnonymizedAt = DateTimeOffset.UtcNow;
        customer.AnonymizedBy = _currentUser.UserId;

        // Clear tags links
        customer.CustomerTags.Clear();

        await _dbContext.SaveChangesAsync(cancellationToken);

        await LogAuditAsync(tenantId.Value, customerId, "lgpd.anonymize.success", "Cliente anonimizado com sucesso", correlationId, "Success", cancellationToken);

        return Ok(new { message = "Cliente anonimizado com sucesso", customerId });
    }

    [HttpGet("can-forget/{customerId}")]
    public async Task<IActionResult> CanForget(Guid customerId, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId;
        if (tenantId == null)
        {
            return Unauthorized("Tenant não autenticado");
        }

        var result = await CanForgetCustomerInternal(customerId, tenantId.Value, cancellationToken);
        return Ok(result);
    }

    [HttpDelete("forget/{customerId}")]
    public async Task<IActionResult> Forget(Guid customerId, CancellationToken cancellationToken)
    {
        var correlationId = HttpContext.Request.Headers["X-Correlation-ID"].ToString();
        if (string.IsNullOrEmpty(correlationId)) correlationId = Guid.NewGuid().ToString();

        var tenantId = _currentTenant.TenantId;
        if (tenantId == null)
        {
            return Unauthorized("Tenant não autenticado");
        }

        if (!_currentUser.HasPermission("lgpd.forget"))
        {
            await LogAuditAsync(tenantId.Value, customerId, "lgpd.forget.denied", "Acesso negado: falta de permissão lgpd.forget", correlationId, "Failure", cancellationToken);
            return Forbid();
        }

        var customer = await _dbContext.Customers
            .FirstOrDefaultAsync(c => c.Id == customerId && c.TenantId == tenantId && c.DeletedAt == null, cancellationToken);

        if (customer == null)
        {
            return NotFound("Cliente não encontrado");
        }

        var checkResult = await CanForgetCustomerInternal(customerId, tenantId.Value, cancellationToken);
        if (!checkResult.CanForget)
        {
            await LogAuditAsync(tenantId.Value, customerId, "lgpd.forget.rejected", $"Exclusão definitiva negada: {string.Join(", ", checkResult.BlockingReasons)}", correlationId, "Failure", cancellationToken);

            return BadRequest(new
            {
                canDelete = false,
                recommendedAction = "anonymize",
                reasons = checkResult.BlockingReasons
            });
        }

        // Delete physically
        _dbContext.Customers.Remove(customer);

        // Delete consents physically
        var consents = await _dbContext.CustomerConsents.Where(cc => cc.CustomerId == customerId).ToListAsync(cancellationToken);
        _dbContext.CustomerConsents.RemoveRange(consents);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await LogAuditAsync(tenantId.Value, customerId, "lgpd.forget.success", "Cliente excluído definitivamente", correlationId, "Success", cancellationToken);

        return Ok(new { message = "Cliente excluido com sucesso" });
    }

    private async Task<CanForgetResponse> CanForgetCustomerInternal(Guid customerId, Guid tenantId, CancellationToken cancellationToken)
    {
        var reasons = new List<string>();

        // 1. Sales check (within 5 years)
        var fiveYearsAgo = DateTimeOffset.UtcNow.AddYears(-5);
        var hasRecentSales = await _dbContext.Sales
            .AnyAsync(s => s.CustomerId == customerId && s.DeletedAt == null && s.SoldAt >= fiveYearsAgo, cancellationToken);

        if (hasRecentSales)
        {
            reasons.Add("Cliente possui historico de venda recente nos ultimos 5 anos (prazo de retencao fiscal)");
        }

        // 2. Open accounts check
        var hasOpenReceivables = await _dbContext.FinancialReceivables
            .AnyAsync(r => r.CustomerId == customerId && r.DeletedAt == null && r.Status != "paid", cancellationToken);

        if (hasOpenReceivables)
        {
            reasons.Add("Cliente possui titulos financeiros em aberto");
        }

        // 3. Fiscal documents check
        var hasFiscalDocuments = await _dbContext.FiscalDocuments
            .AnyAsync(fd => fd.DeletedAt == null && _dbContext.Sales.Any(s => s.CustomerId == customerId && s.Id == fd.SaleId), cancellationToken);

        if (hasFiscalDocuments)
        {
            reasons.Add("Cliente possui documentos fiscais (NFe/NFce) emitidos e vinculados a vendas");
        }

        var canForget = reasons.Count == 0;
        var legalRetentionUntil = canForget ? (DateTimeOffset?)null : DateTimeOffset.UtcNow.AddYears(5);

        return new CanForgetResponse
        {
            CanForget = canForget,
            CanAnonymize = true,
            LegalRetentionUntil = legalRetentionUntil?.ToString("yyyy-MM-dd"),
            BlockingReasons = reasons
        };
    }

    private async Task LogAuditAsync(Guid tenantId, Guid customerId, string action, string message, string correlationId, string result, CancellationToken cancellationToken)
    {
        var metadata = new { CustomerId = customerId, CorrelationId = correlationId, Message = message, Result = result };
        var auditEvent = _auditWriter.Create(
            tenantId: tenantId,
            actorUserId: _currentUser.UserId,
            action: action,
            entityType: "Customer",
            entityId: customerId,
            metadata: metadata
        );
        await _auditWriter.WriteAsync(auditEvent, cancellationToken);
    }

    private class CanForgetResponse
    {
        public bool CanForget { get; set; }
        public bool CanAnonymize { get; set; }
        public string? LegalRetentionUntil { get; set; }
        public List<string> BlockingReasons { get; set; } = [];
    }
}
