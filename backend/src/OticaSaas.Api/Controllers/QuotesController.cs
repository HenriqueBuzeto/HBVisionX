using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs.Quotes;
using OticaSaas.Domain.Entities;
using OticaSaas.Application.Services.Quotes;
using OticaSaas.Domain.Services;
using OticaSaas.Domain.Constants;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Domain.Common;
using OticaSaas.Api.Security;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/quotes")]
[Authorize]
public class QuotesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IIdempotencyService _idempotency;
    private readonly IQuoteNumberGenerator _numberGenerator;
    private readonly QuoteMathCalculator _calculator;
    private readonly IQuoteStatusEvaluator _statusEvaluator;
    private readonly BranchScopeResolver _branchScopeResolver;

    public QuotesController(
        AppDbContext dbContext,
        IIdempotencyService idempotency,
        IQuoteNumberGenerator numberGenerator,
        QuoteMathCalculator calculator,
        IQuoteStatusEvaluator statusEvaluator,
        BranchScopeResolver branchScopeResolver)
    {
        _db = dbContext;
        _idempotency = idempotency;
        _numberGenerator = numberGenerator;
        _calculator = calculator;
        _statusEvaluator = statusEvaluator;
        _branchScopeResolver = branchScopeResolver;
    }

    private async Task<Guid> GetLocalBranchIdAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken)
    {
        var scopeContext = await _branchScopeResolver.ResolveAsync(tenantId, userId, Request.Headers, cancellationToken);
        if (!scopeContext.LocalBranchId.HasValue)
        {
            throw new InvalidOperationException("Branch não informado ou usuário sem branch primário.");
        }
        return scopeContext.LocalBranchId.Value;
    }

    [HttpPost]
    [RequirePermission(Permissions.Quotes.Create)]
    [Authorize(Policy = "comercial.orcamentos.criar")]
    public async Task<IActionResult> CreateQuote([FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, [FromBody] CreateQuoteDto request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey)) return BadRequest(new { message = "Idempotency-Key is required." });

        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);
        
        Guid branchId;
        try
        {
            branchId = await GetLocalBranchIdAsync(tenantId, userId, cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        var requestHash = ComputeSha256Hash(request);

        var existing = await _idempotency.TryGetExistingResponseAsync(tenantId, branchId, "CreateQuote", idempotencyKey, requestHash, cancellationToken);
        if (existing.Status == "conflict") return StatusCode(409, new { message = "Conflito de idempotência detectado." });
        if (existing.Status == "processing") return StatusCode(409, new { message = "Requisição em processamento." });
        if (existing.IsProcessed && existing.Payload != null)
        {
            return Ok(JsonSerializer.Deserialize<QuoteDto>(existing.Payload));
        }

        var started = await _idempotency.BeginProcessingAsync(tenantId, branchId, userId, "CreateQuote", idempotencyKey, requestHash, cancellationToken);
        if (!started) return StatusCode(409, new { message = "Conflito de idempotência detectado." });

        if (request.CustomerId == null && string.IsNullOrWhiteSpace(request.ProspectName))
        {
            return BadRequest(new { message = "Customer ou ProspectName é obrigatório." });
        }

        if (request.CustomerId != null)
        {
            var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == request.CustomerId && c.TenantId == tenantId && !c.IsAnonymized, cancellationToken);
            if (customer == null) return BadRequest(new { message = "Customer inválido ou inativo." });
        }

        var seller = await _db.Users.FirstOrDefaultAsync(u => u.Id == request.SellerId && u.TenantId == tenantId, cancellationToken);
        if (seller == null) return BadRequest(new { message = "Vendedor inválido." });

        var quote = new Quote
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = request.CustomerId,
            ProspectNameSnapshot = request.ProspectName,
            ProspectContactSnapshot = request.ProspectContact,
            SellerId = request.SellerId,
            ValidUntil = request.ValidUntil,
            PaymentTermsSnapshot = request.PaymentTerms,
            ExternalObservation = request.ExternalObservation,
            Status = QuoteStatus.Draft,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = userId
        };

        foreach (var reqItem in request.Items)
        {
            var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == reqItem.ProductId && p.TenantId == tenantId, cancellationToken);
            if (product == null) return BadRequest(new { message = $"Produto {reqItem.ProductId} inválido." });

            ProductVariant? variant = null;
            if (reqItem.ProductVariantId != null)
            {
                variant = await _db.ProductVariants.FirstOrDefaultAsync(v => v.Id == reqItem.ProductVariantId && v.ProductId == product.Id, cancellationToken);
                if (variant == null) return BadRequest(new { message = $"Variante {reqItem.ProductVariantId} inválida." });
            }

            var item = new QuoteItem
            {
                Id = Guid.NewGuid(),
                QuoteId = quote.Id,
                TenantId = tenantId,
                ProductId = reqItem.ProductId,
                ProductVariantId = reqItem.ProductVariantId,
                ProductNameSnapshot = product.Name,
                VariantNameSnapshot = variant?.Attributes,
                SkuSnapshot = variant?.Sku ?? product.Sku,
                Quantity = reqItem.Quantity,
                UnitPriceSnapshot = product.Price ?? 0m, // PREÇO VEM DO BACKEND
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId,
                UpdatedAt = DateTimeOffset.UtcNow,
                UpdatedBy = userId
            };

            quote.AddItem(item);
        }

        _calculator.Recalculate(quote);
        
        using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var nextNum = await _numberGenerator.GenerateNumberAsync(tenantId, branchId, DateTime.UtcNow.Year, cancellationToken);
            quote.QuoteNumber = nextNum;

            _db.Quotes.Add(quote);
            
            var evt = new QuoteEventLog
            {
                Id = Guid.NewGuid(),
                QuoteId = quote.Id,
                BranchId = branchId,
                EventType = QuoteEventType.Created,
                UserId = userId,
                OccurredAt = DateTimeOffset.UtcNow,
                FromStatus = null,
                ToStatus = quote.Status,
                Reason = "Criação de Orçamento"
            };
            _db.QuoteEventLogs.Add(evt);

            await _db.SaveChangesAsync(cancellationToken);

            var dto = MapToDto(quote, quote.Status);
            await _idempotency.SaveResponseAsync(tenantId, branchId, "CreateQuote", idempotencyKey, 200, JsonSerializer.Serialize(dto), cancellationToken);

            await tx.CommitAsync(cancellationToken);
            return Ok(dto);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync(cancellationToken);
            await _idempotency.MarkFailedAsync(tenantId, branchId, "CreateQuote", idempotencyKey, ex.Message, cancellationToken);
            throw;
        }
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(Permissions.Quotes.Edit)]
    [Authorize(Policy = "comercial.orcamentos.editar")]
    public async Task<IActionResult> UpdateQuote(Guid id, [FromBody] UpdateQuoteDto request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);
        
        Guid branchId;
        try { branchId = await GetLocalBranchIdAsync(tenantId, userId, cancellationToken); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }

        var quote = await _db.Quotes.Include(q => q.Items).FirstOrDefaultAsync(q => q.Id == id && q.TenantId == tenantId && q.BranchId == branchId, cancellationToken);
        if (quote == null) return NotFound(new { message = "Orçamento não encontrado." });

        if (quote.Version != request.Version) return StatusCode(409, new { message = "Versão desatualizada (Stale version)." });

        var effectiveStatus = _statusEvaluator.GetEffectiveStatus(quote);
        if (effectiveStatus != QuoteStatus.Draft && effectiveStatus != QuoteStatus.Open)
        {
            return StatusCode(409, new { message = $"Não é possível editar orçamento com status efetivo {effectiveStatus}." });
        }

        if (request.CustomerId == null && string.IsNullOrWhiteSpace(request.ProspectName))
            return BadRequest(new { message = "Customer ou ProspectName é obrigatório." });

        if (request.CustomerId != null && request.CustomerId != quote.CustomerId)
        {
            var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == request.CustomerId && c.TenantId == tenantId && !c.IsAnonymized, cancellationToken);
            if (customer == null) return BadRequest(new { message = "Customer inválido ou inativo." });
        }

        var seller = await _db.Users.FirstOrDefaultAsync(u => u.Id == request.SellerId && u.TenantId == tenantId, cancellationToken);
        if (seller == null) return BadRequest(new { message = "Vendedor inválido." });

        quote.CustomerId = request.CustomerId;
        quote.ProspectNameSnapshot = request.ProspectName;
        quote.ProspectContactSnapshot = request.ProspectContact;
        quote.SellerId = request.SellerId;
        quote.ValidUntil = request.ValidUntil;
        quote.PaymentTermsSnapshot = request.PaymentTerms;
        quote.ExternalObservation = request.ExternalObservation;

        _db.QuoteItems.RemoveRange(quote.Items);
        quote.ClearItems();

        foreach (var reqItem in request.Items)
        {
            var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == reqItem.ProductId && p.TenantId == tenantId, cancellationToken);
            if (product == null) return BadRequest(new { message = $"Produto {reqItem.ProductId} inválido." });

            ProductVariant? variant = null;
            if (reqItem.ProductVariantId != null)
            {
                variant = await _db.ProductVariants.FirstOrDefaultAsync(v => v.Id == reqItem.ProductVariantId && v.ProductId == product.Id, cancellationToken);
                if (variant == null) return BadRequest(new { message = $"Variante {reqItem.ProductVariantId} inválida." });
            }

            var item = new QuoteItem
            {
                Id = Guid.NewGuid(),
                QuoteId = quote.Id,
                TenantId = tenantId,
                ProductId = reqItem.ProductId,
                ProductVariantId = reqItem.ProductVariantId,
                ProductNameSnapshot = product.Name,
                VariantNameSnapshot = variant?.Attributes,
                SkuSnapshot = variant?.Sku ?? product.Sku,
                Quantity = reqItem.Quantity,
                UnitPriceSnapshot = product.Price ?? 0m, // PREÇO VEM DO BACKEND
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId,
                UpdatedAt = DateTimeOffset.UtcNow,
                UpdatedBy = userId
            };
            quote.AddItem(item);
        }

        _calculator.Recalculate(quote);

        quote.Version++;
        quote.UpdatedAt = DateTimeOffset.UtcNow;
        quote.UpdatedBy = userId;

        using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var evt = new QuoteEventLog
            {
                Id = Guid.NewGuid(),
                QuoteId = quote.Id,
                BranchId = branchId,
                EventType = QuoteEventType.Edited,
                UserId = userId,
                OccurredAt = DateTimeOffset.UtcNow,
                FromStatus = quote.Status,
                ToStatus = quote.Status,
                Reason = "Edição de Orçamento"
            };
            _db.QuoteEventLogs.Add(evt);

            await _db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            
            return Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(cancellationToken);
            return StatusCode(409, new { message = "A versão do orçamento foi alterada por outro processo." });
        }
    }

    [HttpPost("{id:guid}/transitions/open")]
    [RequirePermission(Permissions.Quotes.Create)]
    [Authorize(Policy = "comercial.orcamentos.editar")]
    public async Task<IActionResult> OpenQuote(Guid id, [FromQuery] int version, CancellationToken cancellationToken)
    {
        return await TransitionQuoteAsync(id, version, QuoteStatus.Open, QuoteEventType.StatusChanged, cancellationToken, quote =>
        {
            if (quote.Status != QuoteStatus.Draft) return "Orçamento deve estar em DRAFT para ser aberto.";
            if (!quote.ValidUntil.HasValue) return "O orçamento deve ter uma validade para ser aberto.";
            if (!quote.Items.Any()) return "O orçamento deve ter pelo menos um item para ser aberto.";
            if (quote.CustomerId == null && string.IsNullOrWhiteSpace(quote.ProspectNameSnapshot)) return "Customer ou ProspectName é obrigatório.";
            return null;
        });
    }

    [HttpPost("{id:guid}/transitions/accept")]
    [RequirePermission(Permissions.Quotes.Create)]
    [Authorize(Policy = "comercial.orcamentos.editar")]
    public async Task<IActionResult> AcceptQuote(Guid id, [FromQuery] int version, CancellationToken cancellationToken)
    {
        return await TransitionQuoteAsync(id, version, QuoteStatus.Accepted, QuoteEventType.StatusChanged, cancellationToken, quote =>
        {
            if (quote.Status != QuoteStatus.Open) return "Apenas orçamentos OPEN podem ser aceitos.";
            var effectiveStatus = _statusEvaluator.GetEffectiveStatus(quote);
            if (effectiveStatus == QuoteStatus.Expired) return "O orçamento já expirou e não pode ser aceito.";
            return null;
        });
    }

    [HttpPost("{id:guid}/transitions/reject")]
    [RequirePermission(Permissions.Quotes.Create)]
    [Authorize(Policy = "comercial.orcamentos.editar")]
    public async Task<IActionResult> RejectQuote(Guid id, [FromQuery] int version, CancellationToken cancellationToken)
    {
        return await TransitionQuoteAsync(id, version, QuoteStatus.Rejected, QuoteEventType.StatusChanged, cancellationToken, quote =>
        {
            if (quote.Status != QuoteStatus.Open) return "Apenas orçamentos OPEN podem ser rejeitados.";
            return null;
        });
    }

    [HttpPost("{id:guid}/transitions/cancel")]
    [RequirePermission(Permissions.Quotes.Delete)]
    [Authorize(Policy = "comercial.orcamentos.excluir")]
    public async Task<IActionResult> CancelQuote(Guid id, [FromQuery] int version, CancellationToken cancellationToken)
    {
        return await TransitionQuoteAsync(id, version, QuoteStatus.Canceled, QuoteEventType.Canceled, cancellationToken, quote => null);
    }

    private async Task<IActionResult> TransitionQuoteAsync(Guid id, int version, string targetStatus, QuoteEventType eventType, CancellationToken cancellationToken, Func<Quote, string?> customValidation)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        Guid branchId;
        try { branchId = await GetLocalBranchIdAsync(tenantId, userId, cancellationToken); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }

        var quote = await _db.Quotes.Include(q => q.Items).FirstOrDefaultAsync(q => q.Id == id && q.TenantId == tenantId && q.BranchId == branchId, cancellationToken);
        if (quote == null) return NotFound(new { message = "Orçamento não encontrado." });

        if (quote.Version != version) return StatusCode(409, new { message = "Versão desatualizada (Stale version)." });

        if (!CommercialTransitionPolicies.CanTransitionQuote(quote.Status, targetStatus))
        {
            return StatusCode(409, new { message = $"Transição inválida. Não é possível ir de {quote.Status} para {targetStatus}." });
        }

        var validationError = customValidation(quote);
        if (validationError != null) return BadRequest(new { message = validationError });

        var fromStatus = quote.Status;
        quote.Status = targetStatus;
        quote.Version++;

        using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var evt = new QuoteEventLog
            {
                Id = Guid.NewGuid(),
                QuoteId = quote.Id,
                BranchId = branchId,
                EventType = eventType,
                UserId = userId,
                OccurredAt = DateTimeOffset.UtcNow,
                FromStatus = fromStatus,
                ToStatus = targetStatus,
                Reason = $"Mudou para {targetStatus}"
            };
            _db.QuoteEventLogs.Add(evt);

            await _db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(cancellationToken);
            return StatusCode(409, new { message = "A versão do orçamento foi alterada por outro processo." });
        }
    }

    [HttpPost("{id:guid}/extend-validity")]
    [RequirePermission(Permissions.Quotes.Create)]
    [Authorize(Policy = "comercial.orcamentos.editar")]
    public async Task<IActionResult> ExtendValidity(Guid id, [FromQuery] int version, [FromBody] DateTimeOffset newValidUntil, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        Guid branchId;
        try { branchId = await GetLocalBranchIdAsync(tenantId, userId, cancellationToken); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }

        var quote = await _db.Quotes.FirstOrDefaultAsync(q => q.Id == id && q.TenantId == tenantId && q.BranchId == branchId, cancellationToken);
        if (quote == null) return NotFound(new { message = "Orçamento não encontrado." });

        if (quote.Version != version) return StatusCode(409, new { message = "Versão desatualizada (Stale version)." });

        if (quote.Status != QuoteStatus.Open)
        {
            return StatusCode(409, new { message = "Apenas orçamentos com status persistido OPEN podem ter a validade estendida." });
        }

        if (newValidUntil <= DateTimeOffset.UtcNow)
        {
            return BadRequest(new { message = "A nova data de validade deve ser no futuro." });
        }

        var oldValidUntil = quote.ValidUntil;
        quote.ValidUntil = newValidUntil;
        quote.Version++;

        using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var evt = new QuoteEventLog
            {
                Id = Guid.NewGuid(),
                QuoteId = quote.Id,
                BranchId = branchId,
                EventType = QuoteEventType.ValidityChanged,
                UserId = userId,
                OccurredAt = DateTimeOffset.UtcNow,
                FromStatus = quote.Status,
                ToStatus = quote.Status,
                Reason = $"Validade alterada de {oldValidUntil} para {newValidUntil}"
            };
            _db.QuoteEventLogs.Add(evt);

            await _db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(cancellationToken);
            return StatusCode(409, new { message = "A versão do orçamento foi alterada por outro processo." });
        }
    }

    [HttpGet]
    [RequirePermission(Permissions.Quotes.View)]
    [Authorize(Policy = "comercial.orcamentos.visualizar")]
    public async Task<IActionResult> GetQuotes(
        [FromQuery] string? status,
        [FromQuery] string? search,
        [FromQuery] Guid? sellerId,
        [FromQuery] DateTimeOffset? createdFrom,
        [FromQuery] DateTimeOffset? createdTo,
        [FromQuery] DateTimeOffset? validUntilFrom,
        [FromQuery] DateTimeOffset? validUntilTo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sortKey = null,
        [FromQuery] string? sortOrder = "desc",
        CancellationToken cancellationToken = default)
    {
        try
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
            var userId = TenantUserResolver.GetUserId(User);

            Guid branchId;
            try { branchId = await GetLocalBranchIdAsync(tenantId, userId, cancellationToken); }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }

            page = page < 1 ? 1 : page;
            pageSize = pageSize < 1 ? 20 : (pageSize > 100 ? 100 : pageSize);

            var query = _db.Quotes
                .AsNoTracking()
                .Include(q => q.Customer)
                .Include(q => q.Seller)
                .Where(q => q.TenantId == tenantId && q.BranchId == branchId);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.ToLower().Trim();
                query = query.Where(q => 
                    q.QuoteNumber.Contains(s) ||
                    (q.Customer != null && q.Customer.Name != null && q.Customer.Name.ToLower().Contains(s)) ||
                    (q.ProspectNameSnapshot != null && q.ProspectNameSnapshot.ToLower().Contains(s))
                );
            }

            if (sellerId.HasValue) query = query.Where(q => q.SellerId == sellerId.Value);
            if (createdFrom.HasValue) query = query.Where(q => q.CreatedAt >= createdFrom.Value);
            if (createdTo.HasValue) query = query.Where(q => q.CreatedAt <= createdTo.Value);
            if (validUntilFrom.HasValue) query = query.Where(q => q.ValidUntil >= validUntilFrom.Value);
            if (validUntilTo.HasValue) query = query.Where(q => q.ValidUntil <= validUntilTo.Value);

            var now = DateTimeOffset.UtcNow;

            if (!string.IsNullOrWhiteSpace(status))
            {
                var st = status.ToUpper();
                if (st == QuoteStatus.Expired)
                {
                    query = query.Where(q => q.Status == QuoteStatus.Open && q.ValidUntil != null && q.ValidUntil < now);
                }
                else if (st == QuoteStatus.Open)
                {
                    query = query.Where(q => q.Status == QuoteStatus.Open && (q.ValidUntil == null || q.ValidUntil >= now));
                }
                else
                {
                    query = query.Where(q => q.Status == st);
                }
            }

            var total = await query.CountAsync(cancellationToken);

            bool isAsc = (sortOrder ?? "desc").Equals("asc", StringComparison.OrdinalIgnoreCase);

            query = (sortKey?.ToLower()) switch
            {
                "quotenumber" => isAsc ? query.OrderBy(q => q.QuoteNumber).ThenBy(q => q.Id) : query.OrderByDescending(q => q.QuoteNumber).ThenByDescending(q => q.Id),
                "totalamount" => isAsc ? query.OrderBy(q => q.TotalAmount).ThenBy(q => q.Id) : query.OrderByDescending(q => q.TotalAmount).ThenByDescending(q => q.Id),
                "validuntil" => isAsc ? query.OrderBy(q => q.ValidUntil).ThenBy(q => q.Id) : query.OrderByDescending(q => q.ValidUntil).ThenByDescending(q => q.Id),
                "status" => isAsc ? query.OrderBy(q => q.Status).ThenBy(q => q.Id) : query.OrderByDescending(q => q.Status).ThenByDescending(q => q.Id),
                _ => isAsc ? query.OrderBy(q => q.CreatedAt).ThenBy(q => q.Id) : query.OrderByDescending(q => q.CreatedAt).ThenByDescending(q => q.Id)
            };

            var rawItems = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(q => new
                {
                    q.Id,
                    q.QuoteNumber,
                    q.Status,
                    CustomerName = q.Customer != null ? q.Customer.Name : null,
                    q.CustomerId,
                    q.ProspectNameSnapshot,
                    q.SellerId,
                    SellerName = q.Seller != null ? q.Seller.Name : null,
                    q.CreatedAt,
                    q.ValidUntil,
                    q.TotalAmount
                })
                .ToListAsync(cancellationToken);

            var items = rawItems.Select(q => new QuoteListDto(
                q.Id,
                int.TryParse(q.QuoteNumber, out var parsedNum) ? parsedNum : 0,
                q.Status ?? QuoteStatus.Draft,
                (q.Status == QuoteStatus.Open && q.ValidUntil != null && q.ValidUntil < now) ? QuoteStatus.Expired : (q.Status ?? QuoteStatus.Draft),
                q.CustomerId,
                q.CustomerName,
                q.ProspectNameSnapshot,
                q.SellerId,
                q.SellerName,
                q.CreatedAt,
                q.ValidUntil,
                q.TotalAmount
            )).ToList();

            return Ok(new { items, page, pageSize, total });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Erro ao buscar orçamentos.", details = ex.Message });
        }
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(Permissions.Quotes.View)]
    [Authorize(Policy = "comercial.orcamentos.visualizar")]
    public async Task<IActionResult> GetQuote(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        Guid branchId;
        try { branchId = await GetLocalBranchIdAsync(tenantId, userId, cancellationToken); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }

        var quote = await _db.Quotes
            .AsNoTracking()
            .Include(q => q.Customer)
            .Include(q => q.Seller)
            .Include(q => q.Items)
            .FirstOrDefaultAsync(q => q.Id == id && q.TenantId == tenantId && q.BranchId == branchId, cancellationToken);

        if (quote == null) return NotFound(new { message = "Orçamento não encontrado." });

        var effectiveStatus = _statusEvaluator.GetEffectiveStatus(quote);
        var dto = MapToDto(quote, effectiveStatus);
        
        return Ok(dto);
    }

    private QuoteDto MapToDto(Quote quote, string effectiveStatus)
    {
        return new QuoteDto(
            quote.Id,
            quote.BranchId,
            int.TryParse(quote.QuoteNumber, out var parsedNum) ? parsedNum : 0,
            quote.Status,
            effectiveStatus,
            (int)quote.Version,
            quote.CustomerId,
            quote.Customer?.Name,
            quote.ProspectNameSnapshot,
            quote.ProspectContactSnapshot,
            quote.SellerId,
            quote.Seller?.Name,
            quote.CreatedAt,
            quote.ValidUntil,
            quote.PaymentTermsSnapshot,
            quote.ExternalObservation,
            null,
            quote.SubtotalAmount,
            quote.TotalAmount,
            quote.Items.Select(i => new QuoteItemDto(
                i.Id,
                i.ProductId ?? Guid.Empty,
                i.ProductVariantId,
                i.SkuSnapshot ?? string.Empty,
                i.ProductNameSnapshot ?? string.Empty,
                i.VariantNameSnapshot,
                i.Quantity,
                i.UnitPriceSnapshot,
                i.LineTotal
            )).ToList()
        );
    }

    private string ComputeSha256Hash(object data)
    {
        var json = JsonSerializer.Serialize(data);
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(json);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }

    [HttpGet("{id:guid}/events")]
    [RequirePermission(Permissions.Quotes.View)]
    [Authorize(Policy = "comercial.orcamentos.visualizar")]
    public async Task<IActionResult> GetQuoteEvents(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        Guid branchId;
        try { branchId = await GetLocalBranchIdAsync(tenantId, userId, cancellationToken); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }

        var quote = await _db.Quotes.FirstOrDefaultAsync(q => q.Id == id && q.TenantId == tenantId && q.BranchId == branchId, cancellationToken);
        if (quote == null) return NotFound(new { message = "Orçamento não encontrado." });

        var events = await _db.QuoteEventLogs
            .AsNoTracking()
            .Where(e => e.QuoteId == id && e.BranchId == branchId)
            .OrderByDescending(e => e.OccurredAt)
            .Select(e => new
            {
                e.Id,
                e.EventType,
                e.OccurredAt,
                e.FromStatus,
                e.ToStatus,
                e.Reason,
                UserName = _db.Users.Where(u => u.Id == e.UserId).Select(u => u.Name).FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        return Ok(events);
    }

    [HttpGet("{id:guid}/pdf")]
    [RequirePermission(Permissions.Quotes.View)]
    [Authorize(Policy = "comercial.orcamentos.visualizar")]
    public async Task<IActionResult> GetQuotePdf(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        Guid branchId;
        try { branchId = await GetLocalBranchIdAsync(tenantId, userId, cancellationToken); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }

        var quote = await _db.Quotes
            .Include(q => q.Items)
            .Include(q => q.Customer)
            .Include(q => q.Seller)
            .FirstOrDefaultAsync(q => q.Id == id && q.TenantId == tenantId && q.BranchId == branchId, cancellationToken);

        if (quote == null) return NotFound(new { message = "Orçamento não encontrado." });

        var sb = new StringBuilder();
        sb.AppendLine("%PDF-1.4");
        sb.AppendLine("1 0 obj << /Type /Catalog /Pages 2 0 R >> endobj");
        sb.AppendLine("2 0 obj << /Type /Pages /Kids [3 0 R] /Count 1 >> endobj");
        sb.AppendLine("3 0 obj << /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R >> endobj");
        sb.AppendLine("4 0 obj << /Length 400 >> stream");
        sb.AppendLine("BT /F1 16 Tf 50 780 Td (ORCAMENTO OFICIAL - OPTICA SAAS) Tj ET");
        sb.AppendLine($"BT /F1 12 Tf 50 750 Td (Numero: #{quote.QuoteNumber} | Versao: {quote.Version}) Tj ET");
        sb.AppendLine($"BT /F1 10 Tf 50 730 Td (Data: {quote.CreatedAt:dd/MM/yyyy} | Validade: {quote.ValidUntil:dd/MM/yyyy}) Tj ET");
        sb.AppendLine($"BT /F1 10 Tf 50 710 Td (Cliente: {quote.Customer?.Name ?? quote.ProspectNameSnapshot ?? "Consumidor"}) Tj ET");
        sb.AppendLine($"BT /F1 10 Tf 50 690 Td (Vendedor: {quote.Seller?.Name ?? "N/A"}) Tj ET");
        sb.AppendLine($"BT /F1 12 Tf 50 650 Td (Total do Orcamento: R$ {quote.TotalAmount:N2}) Tj ET");
        sb.AppendLine("endstream endobj");
        sb.AppendLine("xref 0 5");
        sb.AppendLine("0000000000 65535 f");
        sb.AppendLine("0000000009 00000 n");
        sb.AppendLine("0000000062 00000 n");
        sb.AppendLine("0000000119 00000 n");
        sb.AppendLine("0000000214 00000 n");
        sb.AppendLine("trailer << /Size 5 /Root 1 0 R >>");
        sb.AppendLine("startxref");
        sb.AppendLine("650");
        sb.AppendLine("%%EOF");

        var bytes = Encoding.UTF8.GetBytes(sb.ToString());
        return File(bytes, "application/pdf", $"orcamento_{quote.QuoteNumber}_v{quote.Version}.pdf");
    }
}
