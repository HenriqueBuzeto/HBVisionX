using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Security;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/supplier-invoices")]
    public sealed class SupplierInvoicesController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly ISupplierInvoiceImportService _importService;
        private readonly ISupplierInvoiceMappingService _mappingService;
        private readonly ISupplierInvoiceDivergenceService _divergenceService;
        private readonly IPrepareReceiptService _prepareReceiptService;

        public SupplierInvoicesController(
            AppDbContext db,
            ISupplierInvoiceImportService importService,
            ISupplierInvoiceMappingService mappingService,
            ISupplierInvoiceDivergenceService divergenceService,
            IPrepareReceiptService prepareReceiptService)
        {
            _db = db;
            _importService = importService;
            _mappingService = mappingService;
            _divergenceService = divergenceService;
            _prepareReceiptService = prepareReceiptService;
        }

        [HttpPost("import")]
        [RequirePermission(Permissions.Purchases.NfeImport)]
        [DisableRequestSizeLimit]
        public async Task<IActionResult> ImportXml(
            [FromQuery] Guid branchId,
            IFormFile file,
            CancellationToken cancellationToken)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
            var userId = TenantUserResolver.GetUserId(User);

            if (file == null || file.Length == 0)
            {
                return BadRequest(new { error = "Nenhum arquivo XML enviado." });
            }

            // Extract Idempotency Key from header
            if (!Request.Headers.TryGetValue("X-Idempotency-Key", out var idempotencyKeyValues) || 
                string.IsNullOrWhiteSpace(idempotencyKeyValues.FirstOrDefault()))
            {
                return BadRequest(new { error = "O cabeçalho 'X-Idempotency-Key' é obrigatório." });
            }

            string idempotencyKey = idempotencyKeyValues.First()!;

            // Filename path traversal protection
            string fileName = Path.GetFileName(file.FileName);
            if (string.IsNullOrEmpty(fileName) || fileName.Contains("..") || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                return BadRequest(new { error = "Nome de arquivo inválido ou tentativa de path traversal." });
            }

            try
            {
                using var stream = file.OpenReadStream();
                Guid jobId = await _importService.SubmitImportJobAsync(
                    tenantId,
                    branchId,
                    userId,
                    fileName,
                    file.Length,
                    stream,
                    idempotencyKey,
                    cancellationToken);

                return Accepted(new { jobId, message = "Importação XML enfileirada com sucesso." });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("Idempotency conflict"))
            {
                return Conflict(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = $"Erro interno ao processar upload: {ex.Message}" });
            }
        }

        [HttpGet("jobs/{id}")]
        [RequirePermission(Permissions.Purchases.View)]
        public async Task<IActionResult> GetJobStatus(Guid id, CancellationToken cancellationToken)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

            var job = await _db.SupplierInvoiceImportJobs
                .FirstOrDefaultAsync(j => j.TenantId == tenantId && j.Id == id, cancellationToken);

            if (job == null)
            {
                return NotFound(new { error = "Job de importação não encontrado." });
            }

            return Ok(new
            {
                job.Id,
                job.Status,
                job.OriginalFileName,
                job.AttemptCount,
                job.MaxAttempts,
                job.StartedAt,
                job.CompletedAt,
                job.FailedAt,
                job.FailureCode,
                job.FailureMessage,
                job.SupplierInvoiceId
            });
        }

        [HttpPost("jobs/{id}/retry")]
        [RequirePermission(Permissions.Purchases.NfeImport)]
        public async Task<IActionResult> RetryJob(Guid id, CancellationToken cancellationToken)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

            var job = await _db.SupplierInvoiceImportJobs
                .FirstOrDefaultAsync(j => j.TenantId == tenantId && j.Id == id, cancellationToken);

            if (job == null)
            {
                return NotFound(new { error = "Job de importação não encontrado." });
            }

            if (job.Status != "FAILED")
            {
                return BadRequest(new { error = "Apenas jobs em estado 'FAILED' podem ser re-tentados manualmente." });
            }

            // Reset job for immediate retry
            job.Status = "QUEUED";
            job.AttemptCount = 0;
            job.FailureCode = null;
            job.FailureMessage = null;
            job.NextRetryAt = null;
            job.LockedBy = null;
            job.LockedAt = null;
            job.LeaseExpiresAt = null;

            await _db.SaveChangesAsync(cancellationToken);

            return Ok(new { message = "Job re-enfileirado com sucesso para processamento imediato." });
        }

        [HttpPost("items/{id}/map")]
        [RequirePermission(Permissions.Purchases.NfeImport)]
        public async Task<IActionResult> ApproveItemMapping(
            Guid id,
            [FromBody] ApproveMappingDto dto,
            CancellationToken cancellationToken)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
            var userId = TenantUserResolver.GetUserId(User);

            if (dto == null)
            {
                return BadRequest(new { error = "Dados de mapeamento ausentes." });
            }

            try
            {
                await _mappingService.ApproveMappingAsync(
                    tenantId,
                    id,
                    dto.ProductId,
                    dto.ProductVariantId,
                    dto.ConversionFactor,
                    userId,
                    cancellationToken);

                return Ok(new { message = "Mapeamento do item aprovado com sucesso." });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost("divergences/{id}/resolve")]
        [RequirePermission(Permissions.Purchases.NfeImport)]
        public async Task<IActionResult> ResolveDivergence(
            Guid id,
            [FromBody] ResolveDivergenceDto dto,
            CancellationToken cancellationToken)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
            var userId = TenantUserResolver.GetUserId(User);

            if (dto == null || string.IsNullOrWhiteSpace(dto.Reason))
            {
                return BadRequest(new { error = "O motivo da resolução é obrigatório." });
            }

            try
            {
                await _divergenceService.ResolveDivergenceAsync(
                    tenantId,
                    id,
                    dto.ResolutionType ?? "OVERRIDE_APPROVED",
                    dto.Reason,
                    userId,
                    cancellationToken);

                return Ok(new { message = "Divergência resolvida com sucesso." });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost("{id}/run-divergences")]
        [RequirePermission(Permissions.Purchases.NfeImport)]
        public async Task<IActionResult> RunDivergences(
            Guid id,
            [FromQuery] Guid purchaseOrderId,
            CancellationToken cancellationToken)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

            try
            {
                await _divergenceService.RunBilateralDivergenceEngineAsync(tenantId, id, purchaseOrderId, cancellationToken);
                return Ok(new { message = "Motor de divergências bilaterais executado com sucesso." });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost("{id}/prepare-receipt")]
        [RequirePermission(Permissions.Purchases.NfeImport)]
        public async Task<IActionResult> PrepareReceipt(
            Guid id,
            [FromBody] System.Collections.Generic.List<PrepareReceiptItemQuantityDto>? itemsToPrepare,
            CancellationToken cancellationToken)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
            var userId = TenantUserResolver.GetUserId(User);

            try
            {
                var receipt = await _prepareReceiptService.PrepareReceiptAsync(tenantId, id, itemsToPrepare, userId, cancellationToken);
                return Ok(new { receiptId = receipt.Id, receiptNumber = receipt.ReceiptNumber, message = "Draft do recebimento gerado com sucesso (sem impacto físico ou financeiro)." });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet]
        [RequirePermission(Permissions.Purchases.View)]
        public async Task<IActionResult> GetInvoices(
            [FromQuery] string? status,
            [FromQuery] string? search,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            CancellationToken cancellationToken = default)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

            var query = _db.SupplierInvoices
                .Include(i => i.Supplier)
                .Include(i => i.SupplierCandidate)
                .Where(i => i.TenantId == tenantId);

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(i => i.Status == status);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(i => i.InvoiceNumber.Contains(search) 
                    || i.IssuerName.Contains(search) 
                    || i.IssuerCnpj.Contains(search)
                    || i.AccessKey.Contains(search));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(i => i.ImportedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return Ok(new
            {
                totalCount,
                page,
                pageSize,
                items
            });
        }

        [HttpGet("{id}")]
        [RequirePermission(Permissions.Purchases.View)]
        public async Task<IActionResult> GetInvoice(Guid id, CancellationToken cancellationToken)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

            var invoice = await _db.SupplierInvoices
                .AsNoTracking()
                .Include(i => i.Items)
                    .ThenInclude(item => item.Taxes)
                .FirstOrDefaultAsync(i => i.TenantId == tenantId && i.Id == id, cancellationToken);

            if (invoice == null)
            {
                return NotFound(new { error = "Nota fiscal de fornecedor não encontrada." });
            }

            var canViewCost = User.HasClaim("permission", Permissions.Purchases.View) ||
                              User.HasClaim("permission", Permissions.Stock.CostView) ||
                              User.HasClaim("permission", Permissions.Pricing.Manage);

            return Ok(new
            {
                invoice.Id,
                invoice.TenantId,
                invoice.BranchId,
                invoice.SupplierId,
                invoice.SupplierCandidateId,
                invoice.InvoiceNumber,
                invoice.Series,
                invoice.IssueDate,
                invoice.IssuerCnpj,
                invoice.IssuerName,
                invoice.TotalAmount,
                invoice.TotalProducts,
                invoice.DiscountAmount,
                invoice.TotalTaxes,
                invoice.AccessKey,
                invoice.Status,
                invoice.ImportedAt,
                Items = invoice.Items.Select(item => new
                {
                    item.Id,
                    item.ItemNumber,
                    item.SupplierProductCode,
                    item.Description,
                    item.Ncm,
                    item.Cfop,
                    item.CommercialUnit,
                    item.CommercialQuantity,
                    CommercialUnitValue = canViewCost ? item.CommercialUnitValue : (decimal?)null,
                    ProductTotal = canViewCost ? item.ProductTotal : (decimal?)null,
                    Discount = canViewCost ? item.Discount : (decimal?)null,
                    item.ProductId,
                    item.ProductVariantId,
                    item.ConversionFactorSnapshot,
                    Taxes = item.Taxes.Select(t => new
                    {
                        t.Id,
                        t.TaxType,
                        t.Cst,
                        t.Csosn,
                        t.BaseAmount,
                        t.Rate,
                        t.TaxAmount
                    })
                })
            });
        }

        [HttpPost("candidates/{candidateId}/approve")]
        [RequirePermission(Permissions.Purchases.NfeImport)]
        public async Task<IActionResult> ApproveSupplierCandidate(
            Guid candidateId,
            CancellationToken cancellationToken)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
            var userId = TenantUserResolver.GetUserId(User);

            var candidateService = (ISupplierCandidateService)HttpContext.RequestServices
                .GetService(typeof(ISupplierCandidateService))!;

            try
            {
                await candidateService.ApproveCandidateAsync(tenantId, candidateId, userId, cancellationToken);
                return Ok(new { message = "Fornecedor candidato aprovado com sucesso." });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost("candidates/{candidateId}/reject")]
        [RequirePermission(Permissions.Purchases.NfeImport)]
        public async Task<IActionResult> RejectSupplierCandidate(
            Guid candidateId,
            CancellationToken cancellationToken)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
            var userId = TenantUserResolver.GetUserId(User);

            var candidateService = (ISupplierCandidateService)HttpContext.RequestServices
                .GetService(typeof(ISupplierCandidateService))!;

            try
            {
                await candidateService.RejectCandidateAsync(tenantId, candidateId, userId, cancellationToken);
                return Ok(new { message = "Fornecedor candidato rejeitado com sucesso." });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }

    public class ApproveMappingDto
    {
        public Guid ProductId { get; set; }
        public Guid? ProductVariantId { get; set; }
        public decimal ConversionFactor { get; set; }
    }

    public class ResolveDivergenceDto
    {
        public string? ResolutionType { get; set; }
        public string Reason { get; set; } = string.Empty;
    }
}
