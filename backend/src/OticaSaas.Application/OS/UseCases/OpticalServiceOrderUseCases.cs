using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.OS.DTOs;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums.OS;
using OticaSaas.Domain.Services.OS;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Application.Common;

using OticaSaas.Application.Services.Inventory;
using OticaSaas.Domain.Constants;
using OticaSaas.Application.DTOs.Inventory;

namespace OticaSaas.Application.OS.UseCases;

public class OpticalServiceOrderUseCases : IOpticalServiceOrderUseCases
{
    private readonly AppDbContext _dbContext;
    private readonly IOpticalServiceOrderTransitionPolicy _transitionPolicy;
    private readonly IOpticalServiceOrderNumberGenerator _numberGenerator;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IStockMovementService _stockMovementService;

    public OpticalServiceOrderUseCases(
        AppDbContext dbContext,
        IOpticalServiceOrderTransitionPolicy transitionPolicy,
        IOpticalServiceOrderNumberGenerator numberGenerator,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IStockMovementService stockMovementService)
    {
        _dbContext = dbContext;
        _transitionPolicy = transitionPolicy;
        _numberGenerator = numberGenerator;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _stockMovementService = stockMovementService;
    }

    public async Task<OpticalServiceOrderDetailResponse> CreateAsync(Guid branchId, CreateOpticalServiceOrderRequest request, string idempotencyKey, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId ?? Guid.Empty;
        var currentYear = DateTimeOffset.UtcNow.Year;

        // 1. Dupla Idempotência: Chave de requisição + OriginDraftId
        if (!string.IsNullOrEmpty(idempotencyKey))
        {
            var existingRecord = await _dbContext.Set<IdempotencyRecord>()
                .FirstOrDefaultAsync(x => x.IdempotencyKey == idempotencyKey && x.TenantId == tenantId, cancellationToken);
            
            if (existingRecord != null)
            {
                if (existingRecord.ResponsePayload != null)
                {
                    var cachedResponse = System.Text.Json.JsonSerializer.Deserialize<OpticalServiceOrderDetailResponse>(existingRecord.ResponsePayload);
                    if (cachedResponse != null) return cachedResponse;
                }
                throw new InvalidOperationException("Idempotency conflict");
            }
        }

        if (request.OriginDraftId.HasValue && request.OriginDraftId.Value != Guid.Empty)
        {
            var existingOsForDraft = await _dbContext.OpticalServiceOrders
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.BranchId == branchId && x.OriginDraftId == request.OriginDraftId.Value, cancellationToken);

            if (existingOsForDraft != null)
            {
                // Retorna a OS existente se for exatamente o mesmo Draft já convertido
                var existingResponse = await GetByIdAsync(branchId, existingOsForDraft.Id, cancellationToken);
                if (existingResponse != null) return existingResponse;
            }
        }

        // Validate references using tenant isolation (no FindAsync)
        var customerExists = await _dbContext.Customers.AnyAsync(x => x.Id == request.CustomerId && x.TenantId == tenantId, cancellationToken);
        if (!customerExists) throw new InvalidOperationException("Customer not found");

        if (request.SaleId.HasValue && request.SaleId.Value != Guid.Empty)
        {
            var saleValid = await _dbContext.Sales.AnyAsync(s => s.Id == request.SaleId.Value && s.TenantId == tenantId && s.CustomerId == request.CustomerId, cancellationToken);
            if (!saleValid) throw new InvalidOperationException("Invalid SaleId for this Customer and Tenant");
        }

        if (request.SellerProfileId != Guid.Empty)
        {
            var sellerProfileExists = await _dbContext.Set<SellerProfile>().AnyAsync(sp => sp.Id == request.SellerProfileId, cancellationToken);
            if (!sellerProfileExists) throw new System.ComponentModel.DataAnnotations.ValidationException("Invalid SellerProfileId");
        }

        // 2. Iniciar Transação Envolvente para Rollback Total em caso de falha em reservas
        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var orderNumber = await _numberGenerator.GenerateNextNumberAsync(tenantId, branchId, currentYear, cancellationToken);

            var rxSnapshot = new OpticalPrescriptionSnapshot(
                request.Prescription.PrescriptionDate,
                request.Prescription.ExpiryDate,
                request.Prescription.PrescriberName,
                request.Prescription.PrescriberRegistration,
                request.Prescription.Notes,
                request.Prescription.SourcePrescriptionId,
                request.Prescription.RightEye != null ? new OpticalEyePrescription(request.Prescription.RightEye.Sphere, request.Prescription.RightEye.Cylinder, request.Prescription.RightEye.Axis, request.Prescription.RightEye.Addition, request.Prescription.RightEye.PrismHorizontal, request.Prescription.RightEye.PrismHorizontalBase, request.Prescription.RightEye.PrismVertical, request.Prescription.RightEye.PrismVerticalBase) : null!,
                request.Prescription.LeftEye != null ? new OpticalEyePrescription(request.Prescription.LeftEye.Sphere, request.Prescription.LeftEye.Cylinder, request.Prescription.LeftEye.Axis, request.Prescription.LeftEye.Addition, request.Prescription.LeftEye.PrismHorizontal, request.Prescription.LeftEye.PrismHorizontalBase, request.Prescription.LeftEye.PrismVertical, request.Prescription.LeftEye.PrismVerticalBase) : null!
            );

            var measurements = new ServiceOrderMeasurements(
                request.Measurements.DnpRight,
                request.Measurements.DnpLeft,
                request.Measurements.RightHeight,
                request.Measurements.LeftHeight,
                request.Measurements.BinocularPd,
                request.Measurements.NearPd
            );

            var frame = new ServiceOrderFrame(
                request.Frame.Source,
                request.Frame.ProductId,
                request.Frame.ProductVariantId,
                request.Frame.Brand,
                request.Frame.Model,
                request.Frame.Reference,
                request.Frame.Sku,
                request.Frame.Color,
                request.Frame.Material,
                request.Frame.Shape,
                request.Frame.MeasureA,
                request.Frame.MeasureB,
                request.Frame.Dbl,
                request.Frame.Ed,
                request.Frame.TempleLength
            );

            var labTracking = new ServiceOrderLabTracking(null, null, null, null, null);

            var os = new OpticalServiceOrder(
                tenantId,
                branchId,
                orderNumber,
                request.CustomerId,
                request.SellerProfileId,
                request.ExpectedDeliveryAt,
                rxSnapshot,
                measurements,
                frame,
                labTracking,
                request.QuoteId,
                request.SaleId
            );

            if (request.OriginDraftId.HasValue)
            {
                os.SetOriginDraft(request.OriginDraftId.Value);
            }

            os.UpdateCommercialSnapshot(
                grossAmount: request.GrossAmount,
                discountAmount: request.DiscountAmount,
                netAmount: request.NetAmount,
                agreementId: request.AgreementId,
                agreementNameSnapshot: request.AgreementNameSnapshot,
                agreementRuleSnapshot: request.AgreementRuleSnapshot
            );

            if (request.Lenses != null)
            {
                foreach (var lens in request.Lenses)
                {
                    os.Lenses.Add(new ServiceOrderLensSpecification(
                        os.Id,
                        lens.Eye,
                        lens.ProductId,
                        lens.ProductVariantId,
                        string.Empty,
                        lens.Manufacturer ?? string.Empty,
                        lens.Line ?? string.Empty,
                        lens.Design ?? string.Empty,
                        lens.VisionType ?? string.Empty,
                        lens.Material ?? string.Empty,
                        lens.RefractiveIndex ?? string.Empty,
                        lens.Treatment ?? string.Empty,
                        lens.Photochromic,
                        lens.PhotochromicTechnology ?? string.Empty,
                        lens.Polarized,
                        lens.Color ?? string.Empty,
                        lens.Diameter,
                        lens.Notes ?? string.Empty
                    ));
                }
            }

            // 3. Adicionar ServiceOrderItems e Reservas Seletivas
            int reservedCount = 0;
            if (request.Items != null && request.Items.Count > 0)
            {
                foreach (var itemReq in request.Items)
                {
                    // Validação soberana do domínio de estoque: apenas produtos reais do catálogo com flag de reserva geram StockReservation
                    bool isEstocavel = itemReq.RequiresStockReservation && 
                                       itemReq.ProductId.HasValue && 
                                       (itemReq.ItemType == ServiceOrderItemType.FRAME || itemReq.ItemType == ServiceOrderItemType.ADDON);

                    Guid? reservationId = null;
                    if (isEstocavel)
                    {
                        var stockBalance = await _dbContext.StockBalances
                            .FirstOrDefaultAsync(b => b.TenantId == tenantId && b.BranchId == branchId && b.ProductId == itemReq.ProductId!.Value, cancellationToken);

                        if (stockBalance == null || stockBalance.AvailableQuantity < itemReq.Quantity)
                        {
                            throw new InvalidOperationException($"Estoque insuficiente para reservar o item '{itemReq.DescriptionSnapshot}'. Disponível: {(stockBalance != null ? stockBalance.AvailableQuantity : 0)}");
                        }

                        var reservation = new StockReservation
                        {
                            Id = Guid.NewGuid(),
                            TenantId = tenantId,
                            BranchId = branchId,
                            ProductId = itemReq.ProductId!.Value,
                            Quantity = itemReq.Quantity,
                            Status = "ACTIVE",
                            ReferenceType = "OPTICAL_SERVICE_ORDER",
                            CreatedAt = DateTimeOffset.UtcNow,
                            CreatedBy = _currentUser.UserId ?? Guid.Empty
                        };
                        _dbContext.StockReservations.Add(reservation);
                        reservationId = reservation.Id;
                        reservedCount++;
                    }

                    var serviceItem = new ServiceOrderItem(
                        tenantId: tenantId,
                        opticalServiceOrderId: os.Id,
                        itemType: itemReq.ItemType,
                        descriptionSnapshot: itemReq.DescriptionSnapshot,
                        quantity: itemReq.Quantity,
                        grossUnitPrice: itemReq.GrossUnitPrice,
                        itemDiscountAmount: itemReq.ItemDiscountAmount,
                        allocatedOrderDiscountAmount: itemReq.AllocatedOrderDiscountAmount,
                        productId: itemReq.ProductId,
                        variantId: itemReq.VariantId,
                        skuSnapshot: itemReq.SkuSnapshot,
                        brandSnapshot: itemReq.BrandSnapshot,
                        eyeSide: itemReq.EyeSide,
                        agreementId: itemReq.AgreementId,
                        agreementDiscountAmount: itemReq.AgreementDiscountAmount,
                        requiresStockReservation: isEstocavel,
                        stockReservationId: reservationId
                    );

                    os.Items.Add(serviceItem);
                }
            }

            // 4. Calcular o SHA-256 canônico do draft se não fornecido
            string canonicalDraftHash = request.SourceDraftHash ?? string.Empty;
            if (string.IsNullOrEmpty(canonicalDraftHash))
            {
                var canonicalPayload = $"{request.CustomerId}|{request.SellerProfileId}|{request.GrossAmount}|{request.DiscountAmount}|{request.NetAmount}|{request.OriginDraftId}";
                using var sha256 = System.Security.Cryptography.SHA256.Create();
                var hashBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(canonicalPayload));
                canonicalDraftHash = BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
            }

            // 5. Registrar EventLog com metadados auditáveis da origem
            var metadata = new
            {
                OriginDraftId = request.OriginDraftId,
                SourceDraftHash = canonicalDraftHash,
                CommercialSnapshotVersion = os.CommercialSnapshotVersion,
                ItemCount = os.Items.Count,
                ReservedItemCount = reservedCount,
                GrossAmount = os.GrossAmount,
                DiscountAmount = os.DiscountAmount,
                NetAmount = os.NetAmount,
                SellerId = os.SellerProfileId,
                AgreementId = os.AgreementId
            };
            var metadataJson = System.Text.Json.JsonSerializer.Serialize(metadata);

            os.AddEventLog(ServiceOrderStatus.DRAFT, ServiceOrderStatus.DRAFT, _currentUser.UserId ?? Guid.Empty, "OS_CREATED_FROM_COUNTER", metadataJson);

            _dbContext.OpticalServiceOrders.Add(os);
            await _dbContext.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            var finalResponse = await GetByIdAsync(branchId, os.Id, cancellationToken) ?? throw new InvalidOperationException("Failed to reload created OS");

            if (!string.IsNullOrEmpty(idempotencyKey))
            {
                var record = new IdempotencyRecord
                {
                    IdempotencyKey = idempotencyKey,
                    TenantId = tenantId,
                    UserId = _currentUser.UserId ?? Guid.Empty,
                    ResponsePayload = System.Text.Json.JsonSerializer.Serialize(finalResponse),
                    ResponseStatusCode = 201
                };
                _dbContext.Set<IdempotencyRecord>().Add(record);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            return finalResponse;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<List<OpticalServiceOrderDetailResponse>> ListAsync(
        Guid branchId,
        Guid? sellerId, 
        string? status, 
        string? operationalGroup,
        Guid? customerId,
        Guid? labSupplierId,
        bool? overdue,
        DateTimeOffset? expectedFrom,
        DateTimeOffset? expectedTo,
        int page, 
        int pageSize, 
        string? sortKey, 
        string? sortOrder,
        CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId ?? Guid.Empty;
        var query = _dbContext.OpticalServiceOrders
            .Include(x => x.Customer)
            .Include(x => x.SellerProfile).ThenInclude(s => s!.User)
            .Include(x => x.Lenses)
            .Include(x => x.Inspections)
            .Include(x => x.Remakes)
            .Include(x => x.EventLogs)
            .Include(x => x.LabTracking)
            .Where(x => x.TenantId == tenantId && (branchId == Guid.Empty || x.BranchId == branchId));

        // Filters
        if (sellerId.HasValue) query = query.Where(x => x.SellerProfileId == sellerId.Value);
        if (customerId.HasValue) query = query.Where(x => x.CustomerId == customerId.Value);
        if (labSupplierId.HasValue) query = query.Where(x => x.LabTracking != null && x.LabTracking.LabSupplierId == labSupplierId.Value);
        if (expectedFrom.HasValue) query = query.Where(x => x.ExpectedDeliveryAt >= expectedFrom.Value);
        if (expectedTo.HasValue) query = query.Where(x => x.ExpectedDeliveryAt <= expectedTo.Value);

        if (!string.IsNullOrEmpty(status) && Enum.TryParse<ServiceOrderStatus>(status, true, out var parsedStatus))
        {
            query = query.Where(x => x.Status == parsedStatus);
        }

        if (overdue.HasValue && overdue.Value)
        {
            var now = DateTimeOffset.UtcNow;
            query = query.Where(x => x.ExpectedDeliveryAt.HasValue && x.ExpectedDeliveryAt.Value < now && x.Status != ServiceOrderStatus.DELIVERED && x.Status != ServiceOrderStatus.CANCELED);
        }

        // Sorting
        var validSortKeys = new[] { "OrderNumber", "ExpectedDeliveryAt", "CreatedAt", "Status" };
        var actualSortKey = validSortKeys.Contains(sortKey, StringComparer.OrdinalIgnoreCase) ? sortKey : "CreatedAt";
        var isDescending = string.Equals(sortOrder, "desc", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(sortOrder);

        query = actualSortKey?.ToLower() switch
        {
            "ordernumber" => isDescending ? query.OrderByDescending(x => x.OrderNumber).ThenByDescending(x => x.CreatedAt) : query.OrderBy(x => x.OrderNumber).ThenByDescending(x => x.CreatedAt),
            "expecteddeliveryat" => isDescending ? query.OrderByDescending(x => x.ExpectedDeliveryAt).ThenByDescending(x => x.CreatedAt) : query.OrderBy(x => x.ExpectedDeliveryAt).ThenByDescending(x => x.CreatedAt),
            "status" => isDescending ? query.OrderByDescending(x => x.Status).ThenByDescending(x => x.CreatedAt) : query.OrderBy(x => x.Status).ThenByDescending(x => x.CreatedAt),
            _ => isDescending ? query.OrderByDescending(x => x.CreatedAt) : query.OrderBy(x => x.CreatedAt),
        };

        // Pagination
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        
        var list = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);

        // Operational Group Filter (done in memory because it's a presentation logic mapping)
        var responseList = list.Select(MapToDetailResponse);
        if (!string.IsNullOrEmpty(operationalGroup))
        {
            responseList = responseList.Where(x => string.Equals(x.OperationalGroup, operationalGroup, StringComparison.OrdinalIgnoreCase));
        }

        return responseList.ToList();
    }

    public async Task<OpticalServiceOrderDetailResponse?> GetByIdAsync(Guid branchId, Guid id, CancellationToken cancellationToken)
    {
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<OpticalServiceOrderDetailResponse> UpdateAsync(Guid branchId, Guid id, UpdateOpticalServiceOrderRequest request, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId ?? Guid.Empty;
        var os = await _dbContext.OpticalServiceOrders
            .Include(x => x.Lenses)
            .Include(x => x.EventLogs)
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId && (branchId == Guid.Empty || x.BranchId == branchId), cancellationToken);

        if (os == null) throw new InvalidOperationException("OS not found");

        if (os.Version != request.Version) throw new DbUpdateConcurrencyException("Stale version");

        // Regra do negócio: 11 status
        switch (os.Status)
        {
            case ServiceOrderStatus.DRAFT:
                // Edição completa permitida
                break;
            case ServiceOrderStatus.AWAITING_FRAME:
            case ServiceOrderStatus.READY_FOR_LAB:
                // Edição técnica permitida (simplificaremos mantendo a lógica de atualização normal)
                break;
            case ServiceOrderStatus.SENT_TO_LAB:
                // Bloquear receita/frame/lentes
                if (request.Lenses != null || request.Frame != null || request.Prescription != null)
                    throw new InvalidOperationException("Cannot update lenses, frame, or prescription when OS is SENT_TO_LAB");
                break;
            case ServiceOrderStatus.RECEIVED_FROM_LAB:
            case ServiceOrderStatus.IN_INSPECTION:
                if (request.Lenses != null || request.Frame != null || request.Prescription != null || request.Measurements != null)
                    throw new InvalidOperationException("Cannot silently update technical data while in inspection or received from lab");
                break;
            case ServiceOrderStatus.READY_FOR_DELIVERY:
                // Praticamente read-only operacional (exceto delivery info)
                if (request.Lenses != null || request.Frame != null || request.Prescription != null || request.CustomerId != Guid.Empty)
                    throw new InvalidOperationException("OS is ready for delivery and is read-only");
                break;
            case ServiceOrderStatus.ON_HOLD:
                // Edição conforme HoldPreviousStatus. Por simplicidade, assume read-only até resumir, ou permite edição mínima.
                throw new InvalidOperationException("Cannot update OS while ON_HOLD. Resume first.");
            case ServiceOrderStatus.REMAKE:
                // Apenas campos específicos permitidos
                break;
            case ServiceOrderStatus.DELIVERED:
            case ServiceOrderStatus.CANCELED:
                throw new InvalidOperationException($"Cannot update OS in terminal status {os.Status}");
        }

        os.UpdateCustomer(request.CustomerId);
        os.UpdateSellerProfile(request.SellerProfileId);
        os.UpdateExpectedDeliveryAt(request.ExpectedDeliveryAt);

        var rxSnapshot = new OpticalPrescriptionSnapshot(
            request.Prescription.PrescriptionDate,
            request.Prescription.ExpiryDate,
            request.Prescription.PrescriberName,
            request.Prescription.PrescriberRegistration,
            request.Prescription.Notes,
            request.Prescription.SourcePrescriptionId,
            request.Prescription.RightEye != null ? new OpticalEyePrescription(request.Prescription.RightEye.Sphere, request.Prescription.RightEye.Cylinder, request.Prescription.RightEye.Axis, request.Prescription.RightEye.Addition, request.Prescription.RightEye.PrismHorizontal, request.Prescription.RightEye.PrismHorizontalBase, request.Prescription.RightEye.PrismVertical, request.Prescription.RightEye.PrismVerticalBase) : null!,
            request.Prescription.LeftEye != null ? new OpticalEyePrescription(request.Prescription.LeftEye.Sphere, request.Prescription.LeftEye.Cylinder, request.Prescription.LeftEye.Axis, request.Prescription.LeftEye.Addition, request.Prescription.LeftEye.PrismHorizontal, request.Prescription.LeftEye.PrismHorizontalBase, request.Prescription.LeftEye.PrismVertical, request.Prescription.LeftEye.PrismVerticalBase) : null!
        );
        os.UpdatePrescription(rxSnapshot);

        var measurements = new ServiceOrderMeasurements(
            request.Measurements.DnpRight,
            request.Measurements.DnpLeft,
            request.Measurements.RightHeight,
            request.Measurements.LeftHeight,
            request.Measurements.BinocularPd,
            request.Measurements.NearPd
        );
        os.UpdateMeasurements(measurements);

        var frame = new ServiceOrderFrame(
            request.Frame.Source,
            request.Frame.ProductId,
            request.Frame.ProductVariantId,
            request.Frame.Brand,
            request.Frame.Model,
            request.Frame.Reference,
            request.Frame.Sku,
            request.Frame.Color,
            request.Frame.Material,
            request.Frame.Shape,
            request.Frame.MeasureA,
            request.Frame.MeasureB,
            request.Frame.Dbl,
            request.Frame.Ed,
            request.Frame.TempleLength
        );
        os.UpdateFrame(frame);

        os.Lenses.Clear();
        foreach (var lens in request.Lenses)
        {
            os.Lenses.Add(new ServiceOrderLensSpecification(
                os.Id,
                lens.Eye,
                lens.ProductId,
                lens.ProductVariantId,
                string.Empty,
                lens.Manufacturer ?? string.Empty,
                lens.Line ?? string.Empty,
                lens.Design ?? string.Empty,
                lens.VisionType ?? string.Empty,
                lens.Material ?? string.Empty,
                lens.RefractiveIndex ?? string.Empty,
                lens.Treatment ?? string.Empty,
                lens.Photochromic,
                lens.PhotochromicTechnology ?? string.Empty,
                lens.Polarized,
                lens.Color ?? string.Empty,
                lens.Diameter,
                lens.Notes ?? string.Empty
            ));
        }

        os.AddEventLog(os.Status, os.Status, _currentUser.UserId ?? Guid.Empty, "Order updated", "{}");

        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(os.Id, cancellationToken) ?? throw new InvalidOperationException("Failed to reload updated OS");
    }

    public async Task<OpticalServiceOrderDetailResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId ?? Guid.Empty;

        var os = await _dbContext.OpticalServiceOrders
            .Include(x => x.Customer)
            .Include(x => x.SellerProfile).ThenInclude(s => s!.User)
            .Include(x => x.Lenses)
            .Include(x => x.Items)
            .Include(x => x.Inspections)
            .Include(x => x.Remakes)
            .Include(x => x.EventLogs)
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId, cancellationToken);

        if (os == null) return null;
        return MapToDetailResponse(os);
    }

    private OpticalServiceOrderDetailResponse MapToDetailResponse(OpticalServiceOrder os)
    {
        string operationalGroup = os.Status switch {
            ServiceOrderStatus.DRAFT => "PREPARATION",
            ServiceOrderStatus.AWAITING_FRAME => "PREPARATION",
            ServiceOrderStatus.READY_FOR_LAB => "PREPARATION",
            ServiceOrderStatus.SENT_TO_LAB => "IN_LAB",
            ServiceOrderStatus.RECEIVED_FROM_LAB => "INSPECTION",
            ServiceOrderStatus.IN_INSPECTION => "INSPECTION",
            ServiceOrderStatus.REMAKE => "REMAKE",
            ServiceOrderStatus.READY_FOR_DELIVERY => "READY",
            ServiceOrderStatus.DELIVERED => "DELIVERED",
            ServiceOrderStatus.ON_HOLD => "ON_HOLD",
            ServiceOrderStatus.CANCELED => "CANCELED",
            _ => "UNKNOWN"
        };

        var rx = os.PrescriptionSnapshot;
        PrescriptionDto rxDto = rx != null ? new PrescriptionDto(
            rx.PrescriptionDate,
            rx.ExpiryDate,
            rx.PrescriberName,
            rx.PrescriberRegistration,
            rx.Notes,
            rx.SourcePrescriptionId,
            rx.RightEye != null ? new EyePrescriptionDto(rx.RightEye.Sphere, rx.RightEye.Cylinder, rx.RightEye.Axis, rx.RightEye.Addition, rx.RightEye.PrismHorizontal, rx.RightEye.PrismHorizontalBase, rx.RightEye.PrismVertical, rx.RightEye.PrismVerticalBase) : null,
            rx.LeftEye != null ? new EyePrescriptionDto(rx.LeftEye.Sphere, rx.LeftEye.Cylinder, rx.LeftEye.Axis, rx.LeftEye.Addition, rx.LeftEye.PrismHorizontal, rx.LeftEye.PrismHorizontalBase, rx.LeftEye.PrismVertical, rx.LeftEye.PrismVerticalBase) : null
        ) : new PrescriptionDto(DateOnly.FromDateTime(DateTime.UtcNow), null, null, null, null, null, null, null);

        var m = os.Measurements;
        MeasurementsDto mDto = m != null ? new MeasurementsDto(m.DnpRight, m.DnpLeft, m.RightHeight, m.LeftHeight, m.PrescriptionBinocularPd, m.NearPd)
            : new MeasurementsDto(null, null, null, null, null, null);

        var f = os.Frame;
        FrameDto fDto = f != null ? new FrameDto(f.Source, f.ProductId, f.ProductVariantId, f.Brand, f.Model, f.Reference, f.Sku, f.Color, f.Material, f.Shape, f.MeasureA, f.MeasureB, f.Dbl, f.Ed, f.TempleLength)
            : new FrameDto(OticaSaas.Domain.Entities.Enums.OS.FrameSource.CUSTOMER_OWNED, null, null, null, null, null, null, null, null, null, null, null, null, null, null);

        return new OpticalServiceOrderDetailResponse(
            os.Id,
            os.BranchId,
            os.OrderNumber,
            os.Status.ToString(),
            operationalGroup,
            os.IsOverdue(DateTimeOffset.UtcNow),
            os.HasOpenIssue(),
            os.Customer != null ? new CustomerDto(os.Customer.Id, os.Customer.Name, os.Customer.Cpf) : new CustomerDto(os.CustomerId, "Cliente Migrado", null),
            os.SellerProfile != null ? new SellerDto(os.SellerProfile.Id, os.SellerProfile.User?.Name ?? "Vendedor") : new SellerDto(os.SellerProfileId, "Vendedor"),
            os.QuoteId,
            os.SaleId,
            os.OriginDraftId,
            os.GrossAmount,
            os.DiscountAmount,
            os.NetAmount,
            os.AgreementId,
            os.AgreementNameSnapshot,
            os.CommercialSnapshotVersion,
            os.CommercialFrozenAt,
            rxDto,
            mDto,
            fDto,
            (os.Lenses ?? Enumerable.Empty<ServiceOrderLensSpecification>()).Select(l => new LensDto(l.Eye, l.ProductId, l.ProductVariantId, l.Manufacturer, l.Line, l.Design, l.VisionType, l.Material, l.RefractiveIndex, l.Treatment, l.Photochromic, l.PhotochromicTechnology, l.Polarized, l.Color, l.Diameter, l.Notes)).ToList(),
            (os.Items ?? Enumerable.Empty<ServiceOrderItem>()).Select(i => new ServiceOrderItemDto(i.Id, i.ItemType, i.DescriptionSnapshot, i.SkuSnapshot, i.BrandSnapshot, i.EyeSide, i.Quantity, i.GrossUnitPrice, i.ItemDiscountAmount, i.AllocatedOrderDiscountAmount, i.NetUnitPrice, i.NetLineTotal, i.AgreementId, i.AgreementDiscountAmount, i.RequiresStockReservation, i.StockReservationId)).ToList(),
            os.LabTracking != null ? new LabTrackingDto(os.LabTracking.LabSupplierId, os.LabTracking.ExternalOrderNumber, os.LabTracking.ExpectedAt) : null,
            (os.Inspections ?? Enumerable.Empty<ServiceOrderInspection>()).Select(i => new InspectionDto(i.Id, i.AttemptNumber, i.Outcome, i.Notes, i.InspectedAt)).ToList(),
            (os.Remakes ?? Enumerable.Empty<ServiceOrderRemake>()).Select(r => new RemakeDto(r.Id, r.Sequence, r.InspectionId, r.ReasonCode, r.ResponsibleParty, r.CostAssignedTo, r.AdditionalCost, r.Notes, r.CreatedAt)).ToList(),
            (os.EventLogs ?? Enumerable.Empty<ServiceOrderEventLog>()).OrderBy(e => e.OccurredAt).Select(e => new EventLogDto(e.Id, e.EventType, e.FromStatus, e.ToStatus, e.OccurredAt, e.UserId, e.Reason, e.MetadataJson)).ToList(),
            os.Version,
            _transitionPolicy.GetAvailableTransitions(os.Status, os.HoldPreviousStatus).Select(s => s.ToString()).ToList()
        );
    }

    private async Task<OpticalServiceOrder> GetAndValidateVersionAsync(Guid id, long version, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId ?? Guid.Empty;
        var os = await _dbContext.OpticalServiceOrders
            .Include(x => x.EventLogs)
            .Include(x => x.LabTracking)
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId, cancellationToken)
            ?? throw new ArgumentException("Service order not found");

        if (os.Version != version)
            throw new DbUpdateConcurrencyException("Stale version");

        return os;
    }

    private void AddStatusChangeEventLog(OpticalServiceOrder os, ServiceOrderStatus fromStatus)
    {
        os.AddEventLog(fromStatus, os.Status, _currentUser.UserId ?? Guid.Empty, $"Transição para {os.Status}", "{}");
    }

    public async Task TransitionToAwaitFrameAsync(Guid branchId, Guid id, long version, CancellationToken cancellationToken)
    {
        var os = await GetAndValidateVersionAsync(id, version, cancellationToken);
        var old = os.Status;
        os.TransitionTo(ServiceOrderStatus.AWAITING_FRAME, _transitionPolicy);
        AddStatusChangeEventLog(os, old);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task TransitionToReadyForLabAsync(Guid branchId, Guid id, long version, CancellationToken cancellationToken)
    {
        var os = await GetAndValidateVersionAsync(id, version, cancellationToken);
        var old = os.Status;
        os.TransitionTo(ServiceOrderStatus.READY_FOR_LAB, _transitionPolicy);
        AddStatusChangeEventLog(os, old);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task TransitionToSendToLabAsync(Guid branchId, Guid id, long version, Guid? labSupplierId, string? externalOrderNumber, CancellationToken cancellationToken)
    {
        var os = await GetAndValidateVersionAsync(id, version, cancellationToken);
        
        if (!os.ExpectedDeliveryAt.HasValue && (os.LabTracking == null || !os.LabTracking.ExpectedAt.HasValue))
        {
            throw new InvalidOperationException("Cannot send to lab without ExpectedDeliveryAt or LabTracking.ExpectedAt");
        }

        var old = os.Status;
        os.TransitionTo(ServiceOrderStatus.SENT_TO_LAB, _transitionPolicy);
        
        os.LabTracking?.Update(labSupplierId, externalOrderNumber, DateTimeOffset.UtcNow, os.LabTracking.ExpectedAt, os.LabTracking.ReturnedAt);
        
        AddStatusChangeEventLog(os, old);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task TransitionToReceiveFromLabAsync(Guid branchId, Guid id, long version, CancellationToken cancellationToken)
    {
        var os = await GetAndValidateVersionAsync(id, version, cancellationToken);
        var old = os.Status;
        os.TransitionTo(ServiceOrderStatus.RECEIVED_FROM_LAB, _transitionPolicy);
        
        os.LabTracking?.Update(os.LabTracking.LabSupplierId, os.LabTracking.ExternalOrderNumber, os.LabTracking.SentAt, os.LabTracking.ExpectedAt, DateTimeOffset.UtcNow);
        
        AddStatusChangeEventLog(os, old);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task TransitionToInspectionAsync(Guid branchId, Guid id, long version, CancellationToken cancellationToken)
    {
        var os = await GetAndValidateVersionAsync(id, version, cancellationToken);
        var old = os.Status;
        os.TransitionTo(ServiceOrderStatus.IN_INSPECTION, _transitionPolicy);
        AddStatusChangeEventLog(os, old);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task TransitionToReadyForDeliveryAsync(Guid branchId, Guid id, long version, CancellationToken cancellationToken)
    {
        var os = await GetAndValidateVersionAsync(id, version, cancellationToken);
        var old = os.Status;
        os.TransitionTo(ServiceOrderStatus.READY_FOR_DELIVERY, _transitionPolicy);
        AddStatusChangeEventLog(os, old);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task TransitionToDeliverAsync(Guid branchId, Guid id, long version, CancellationToken cancellationToken)
    {
        var os = await GetAndValidateVersionAsync(id, version, cancellationToken);
        
        if (!os.SaleId.HasValue)
        {
            throw new InvalidOperationException("Cannot deliver Service Order without a linked Sale (SaleId is null). Checkout required prior to delivery.");
        }

        if (os.Status == ServiceOrderStatus.DELIVERED)
        {
            // Idempotent delivery return
            return;
        }

        var old = os.Status;
        os.TransitionTo(ServiceOrderStatus.DELIVERED, _transitionPolicy);
        
        var userId = _currentUser.UserId ?? Guid.Empty;
        var metadata = System.Text.Json.JsonSerializer.Serialize(new 
        { 
            DeliveredAt = DateTimeOffset.UtcNow, 
            DeliveredBy = userId,
            os.SaleId 
        });

        os.AddEventLog(old, os.Status, userId, "OS entregue ao cliente com sucesso", metadata);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AddInspectionAsync(Guid branchId, Guid id, AddInspectionRequest request, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId ?? Guid.Empty;
        var os = await _dbContext.OpticalServiceOrders
            .Include(x => x.Inspections)
            .Include(x => x.EventLogs)
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId && (branchId == Guid.Empty || x.BranchId == branchId), cancellationToken)
            ?? throw new ArgumentException("Service order not found");

        if (os.Version != request.Version) throw new DbUpdateConcurrencyException("Stale version");

        var attempt = os.Inspections.Count + 1;
        var inspection = new ServiceOrderInspection(
            os.Id,
            DateTimeOffset.UtcNow,
            _currentUser.UserId ?? Guid.Empty,
            attempt,
            request.Outcome,
            null, null, null, null, null, null, null
        );

        os.Inspections.Add(inspection);
        var old = os.Status;
        
        if (request.Outcome == InspectionOutcome.APPROVED)
        {
            os.TransitionTo(ServiceOrderStatus.READY_FOR_DELIVERY, _transitionPolicy);
            AddStatusChangeEventLog(os, old);
        }
        else
        {
            os.IncrementVersion();
        }

        os.AddEventLog(old, os.Status, _currentUser.UserId ?? Guid.Empty, $"Inspection {attempt} resulted in {request.Outcome}", "{}");
        
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AddRemakeAsync(Guid branchId, Guid id, AddRemakeRequest request, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId ?? Guid.Empty;
        var os = await _dbContext.OpticalServiceOrders
            .Include(x => x.Remakes)
            .Include(x => x.EventLogs)
            .Include(x => x.Inspections)
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId && (branchId == Guid.Empty || x.BranchId == branchId), cancellationToken)
            ?? throw new ArgumentException("Service order not found");

        if (os.Version != request.Version) throw new DbUpdateConcurrencyException("Stale version");

        var effectiveBranchId = branchId != Guid.Empty ? branchId : os.BranchId;

        // 1. Obter Warehouse da filial caso haja consumo de materiais da loja
        Warehouse? warehouse = null;
        if (request.MaterialsToConsume != null && request.MaterialsToConsume.Any(m => m.MaterialSource == "STORE"))
        {
            var firstProduct = request.MaterialsToConsume.FirstOrDefault(m => m.MaterialSource == "STORE");
            if (firstProduct != null)
            {
                // Tenta encontrar o warehouse que já possui o saldo desse produto na filial
                var balanceWarehouseId = await _dbContext.StockBalances
                    .Where(b => b.TenantId == tenantId && b.BranchId == effectiveBranchId && b.ProductId == firstProduct.ProductId && b.WarehouseId != Guid.Empty)
                    .Select(b => b.WarehouseId)
                    .FirstOrDefaultAsync(cancellationToken);

                if (balanceWarehouseId != Guid.Empty)
                {
                    warehouse = await _dbContext.Warehouses
                        .FirstOrDefaultAsync(w => w.Id == balanceWarehouseId && w.IsActive, cancellationToken);
                }
            }

            if (warehouse == null)
            {
                warehouse = await _dbContext.Warehouses
                    .FirstOrDefaultAsync(w => w.TenantId == tenantId && w.BranchId == effectiveBranchId && w.Id != Guid.Empty && w.IsActive, cancellationToken);
            }

            if (warehouse == null)
            {
                warehouse = new Warehouse
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = effectiveBranchId,
                    Name = "Almoxarifado Principal",
                    Type = "STANDARD",
                    IsActive = true
                };
                _dbContext.Warehouses.Add(warehouse);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        // 2. Consumir materiais do estoque da ótica via Kardex oficial (RemakeOut) ANTES de mutar o agregado OS
        // Isso evita que SaveChangesAsync intermediário do StockMovementService tente persistir a OS em estado transitório
        var consumedItemsLog = new List<object>();
        var remakeCorrelationId = $"REMAKE-{Guid.NewGuid()}";
        if (request.MaterialsToConsume != null && warehouse != null)
        {
            foreach (var mat in request.MaterialsToConsume)
            {
                if (mat.MaterialSource == "STORE" && mat.Quantity > 0)
                {
                    var movementRequest = new StockMovementRequestDto
                    {
                        TenantId = tenantId,
                        BranchId = effectiveBranchId,
                        WarehouseId = warehouse.Id,
                        ProductId = mat.ProductId,
                        ProductVariantId = mat.ProductVariantId,
                        PhysicalDelta = -mat.Quantity,
                        ReservedDelta = 0,
                        BlockedDelta = 0,
                        QuarantineDelta = 0,
                        MovementType = StockMovementTypes.RemakeOut,
                        ReferenceType = "REMAKE",
                        ReferenceId = os.Id, // Vínculo com o agregado da Ordem de Serviço
                        SourceModule = "LABORATORY_REMAKE",
                        Reason = $"Refação da OS #{os.OrderNumber} ({request.ReasonCode})",
                        Notes = request.Notes,
                        PostingId = $"REMAKE-{os.Id}-{os.Remakes.Count + 1}-{mat.ProductId}",
                        CorrelationId = remakeCorrelationId, // Identidade estável e inequívoca do evento de refação
                        UserId = _currentUser.UserId
                    };

                    var movementResult = await _stockMovementService.RecordMovementAsync(movementRequest, cancellationToken);
                    if (!movementResult.Success)
                    {
                        throw new InvalidOperationException($"Falha ao baixar estoque para refação da OS: {movementResult.ErrorMessage ?? movementResult.ErrorCode}");
                    }

                    consumedItemsLog.Add(new
                    {
                        correlationId = remakeCorrelationId,
                        sequence = os.Remakes.Count + 1,
                        productId = mat.ProductId,
                        variantId = mat.ProductVariantId,
                        quantity = mat.Quantity,
                        type = mat.ItemType,
                        source = mat.MaterialSource,
                        movementId = movementResult.MovementId
                    });
                }
            }
        }

        // 3. Mutar e persistir o agregado da OS
        var lastInspectionId = os.Inspections.LastOrDefault()?.Id ?? Guid.Empty;
        var sequence = os.Remakes.Count + 1;
        Guid? remakeGuid = null;
        if (Guid.TryParse(remakeCorrelationId.Substring("REMAKE-".Length), out var parsedGuid))
        {
            remakeGuid = parsedGuid;
        }

        var remake = os.AddRemake(sequence, lastInspectionId, request.ReasonCode ?? string.Empty, request.ResponsibleParty, request.AdditionalCost, request.CostAssignedTo ?? "Loja", request.LabSupplierId, request.Notes, remakeGuid);
        _dbContext.Entry(remake).State = EntityState.Added;

        var old = os.Status;
        os.TransitionTo(ServiceOrderStatus.REMAKE, _transitionPolicy);

        // 4. Atualizar armação se foi fornecida nova armação na refação
        if (!string.IsNullOrWhiteSpace(request.NewFrameModel))
        {
            var updatedFrame = new ServiceOrderFrame(
                os.Frame.Source,
                os.Frame.ProductId,
                os.Frame.ProductVariantId,
                request.NewFrameBrand ?? os.Frame.Brand,
                request.NewFrameModel,
                os.Frame.Reference,
                os.Frame.Sku,
                request.NewFrameColor ?? os.Frame.Color,
                os.Frame.Material,
                os.Frame.Shape,
                os.Frame.MeasureA,
                os.Frame.MeasureB,
                os.Frame.Dbl,
                os.Frame.Ed,
                os.Frame.TempleLength
            );
            os.UpdateFrame(updatedFrame);
        }

        var metadataJson = System.Text.Json.JsonSerializer.Serialize(new
        {
            reasonCode = request.ReasonCode,
            responsibleParty = request.ResponsibleParty.ToString(),
            additionalCost = request.AdditionalCost,
            costAssignedTo = request.CostAssignedTo,
            consumedMaterials = consumedItemsLog
        });

        os.AddEventLog(old, ServiceOrderStatus.REMAKE, _currentUser.UserId ?? Guid.Empty, $"Remake #{sequence} required due to {request.ReasonCode}", metadataJson);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task HoldAsync(Guid branchId, Guid id, long version, string reason, CancellationToken cancellationToken)
    {
        var os = await GetAndValidateVersionAsync(id, version, cancellationToken);
        var old = os.Status;
        os.TransitionTo(ServiceOrderStatus.ON_HOLD, _transitionPolicy);
        os.AddEventLog(old, ServiceOrderStatus.ON_HOLD, _currentUser.UserId ?? Guid.Empty, $"Put on hold: {reason}", "{}");
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ResumeAsync(Guid branchId, Guid id, long version, CancellationToken cancellationToken)
    {
        var os = await GetAndValidateVersionAsync(id, version, cancellationToken);
        var previous = os.HoldPreviousStatus ?? throw new InvalidOperationException("No previous status to resume to");
        var old = os.Status;
        os.TransitionTo(previous, _transitionPolicy);
        os.AddEventLog(old, previous, _currentUser.UserId ?? Guid.Empty, $"Resumed to {previous}", "{}");
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task CancelAsync(Guid branchId, Guid id, long version, string reason, CancellationToken cancellationToken)
    {
        var os = await GetAndValidateVersionAsync(id, version, cancellationToken);
        var old = os.Status;
        os.TransitionTo(ServiceOrderStatus.CANCELED, _transitionPolicy);
        os.AddEventLog(old, ServiceOrderStatus.CANCELED, _currentUser.UserId ?? Guid.Empty, $"Canceled: {reason}", "{}");
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task TransitionToConfirmLabStartAsync(Guid branchId, Guid id, long version, CancellationToken cancellationToken)
    {
        var os = await GetAndValidateVersionAsync(id, version, cancellationToken);
        var old = os.Status;
        os.TransitionTo(ServiceOrderStatus.IN_PRODUCTION, _transitionPolicy);
        os.AddEventLog(old, ServiceOrderStatus.IN_PRODUCTION, _currentUser.UserId ?? Guid.Empty, "Lab confirmed start of production", "{}");
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<OpticalServiceOrderSummaryResponse> GetSummaryAsync(Guid branchId, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId ?? Guid.Empty;
        var query = _dbContext.OpticalServiceOrders.Where(x => x.TenantId == tenantId && (branchId == Guid.Empty || x.BranchId == branchId));

        var orders = await query.Select(x => new { x.Status, x.ExpectedDeliveryAt }).ToListAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;

        return new OpticalServiceOrderSummaryResponse(
            TotalOpen: orders.Count(x => x.Status != ServiceOrderStatus.DELIVERED && x.Status != ServiceOrderStatus.CANCELED),
            Draft: orders.Count(x => x.Status == ServiceOrderStatus.DRAFT),
            AwaitingFrame: orders.Count(x => x.Status == ServiceOrderStatus.AWAITING_FRAME),
            ReadyForLab: orders.Count(x => x.Status == ServiceOrderStatus.READY_FOR_LAB),
            SentToLab: orders.Count(x => x.Status == ServiceOrderStatus.SENT_TO_LAB),
            InProduction: orders.Count(x => x.Status == ServiceOrderStatus.IN_PRODUCTION),
            ReceivedFromLab: orders.Count(x => x.Status == ServiceOrderStatus.RECEIVED_FROM_LAB),
            InInspection: orders.Count(x => x.Status == ServiceOrderStatus.IN_INSPECTION),
            ReadyForDelivery: orders.Count(x => x.Status == ServiceOrderStatus.READY_FOR_DELIVERY),
            Overdue: orders.Count(x => x.Status != ServiceOrderStatus.DELIVERED && x.Status != ServiceOrderStatus.CANCELED && x.ExpectedDeliveryAt.HasValue && x.ExpectedDeliveryAt.Value < now),
            Delivered: orders.Count(x => x.Status == ServiceOrderStatus.DELIVERED),
            Canceled: orders.Count(x => x.Status == ServiceOrderStatus.CANCELED)
        );
    }

    public async Task<IReadOnlyList<EventLogDto>> GetTimelineAsync(Guid branchId, Guid id, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId ?? Guid.Empty;
        var os = await _dbContext.OpticalServiceOrders
            .Include(x => x.EventLogs)
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId && (branchId == Guid.Empty || x.BranchId == branchId), cancellationToken)
            ?? throw new ArgumentException("Service order not found");

        return os.EventLogs.Select(x => new EventLogDto(x.Id, x.EventType, x.FromStatus, x.ToStatus, x.OccurredAt, x.UserId, x.Reason, x.MetadataJson)).ToList();
    }

    public async Task<IReadOnlyList<InspectionDto>> GetInspectionsAsync(Guid branchId, Guid id, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId ?? Guid.Empty;
        var os = await _dbContext.OpticalServiceOrders
            .Include(x => x.Inspections)
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId && (branchId == Guid.Empty || x.BranchId == branchId), cancellationToken)
            ?? throw new ArgumentException("Service order not found");

        return os.Inspections.Select(x => new InspectionDto(x.Id, x.AttemptNumber, x.Outcome, x.Notes, x.InspectedAt)).ToList();
    }

    public async Task<IReadOnlyList<RemakeDto>> GetRemakesAsync(Guid branchId, Guid id, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId ?? Guid.Empty;
        var os = await _dbContext.OpticalServiceOrders
            .Include(x => x.Remakes)
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId && (branchId == Guid.Empty || x.BranchId == branchId), cancellationToken)
            ?? throw new ArgumentException("Service order not found");

        return os.Remakes.Select(x => new RemakeDto(x.Id, x.Sequence, x.InspectionId, x.ReasonCode, x.ResponsibleParty, x.CostAssignedTo, x.AdditionalCost, x.Notes, x.CreatedAt)).ToList();
    }

    public async Task<IReadOnlyList<ReadyForCheckoutResponse>> GetReadyForCheckoutAsync(Guid branchId, string? search, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId ?? Guid.Empty;
        var query = _dbContext.OpticalServiceOrders
            .Include(x => x.Customer)
            .Include(x => x.SellerProfile)
            .Where(x => x.TenantId == tenantId && (branchId == Guid.Empty || x.BranchId == branchId))
            .Where(x => !x.SaleId.HasValue) // Não faturada
            .Where(x => x.Status == ServiceOrderStatus.READY_FOR_DELIVERY || x.Status == ServiceOrderStatus.RECEIVED_FROM_LAB || x.Status == ServiceOrderStatus.IN_INSPECTION)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchClean = search.Trim().ToLower();
            query = query.Where(x => x.OrderNumber.ToLower().Contains(searchClean) ||
                                     x.Customer!.Name.ToLower().Contains(searchClean) ||
                                     (x.Customer.Cpf != null && x.Customer.Cpf.Contains(searchClean)) ||
                                     (x.Customer.Phone != null && x.Customer.Phone.Contains(searchClean)));
        }

        var list = await query
            .OrderByDescending(x => x.CreatedAt)
            .Take(50)
            .ToListAsync(cancellationToken);

        return list.Select(x => new ReadyForCheckoutResponse(
            ServiceOrderId: x.Id,
            OrderNumber: x.OrderNumber,
            CustomerId: x.CustomerId,
            CustomerName: x.Customer?.Name ?? "Cliente não informado",
            Phone: x.Customer?.Phone,
            SellerId: x.SellerProfileId,
            SellerName: x.SellerProfile?.User?.Name ?? "Vendedor não informado",
            CreatedAt: x.CreatedAt,
            ExpectedDeliveryAt: x.ExpectedDeliveryAt,
            NetAmount: x.NetAmount,
            Status: x.Status.ToString(),
            HasSale: x.SaleId.HasValue,
            SaleId: x.SaleId,
            CommercialSnapshotVersion: x.CommercialSnapshotVersion
        )).ToList();
    }

    public async Task<CheckoutPreviewResponse> GetCheckoutPreviewAsync(Guid branchId, Guid id, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId ?? Guid.Empty;
        var os = await _dbContext.OpticalServiceOrders
            .Include(x => x.Customer)
            .Include(x => x.SellerProfile)
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId && (branchId == Guid.Empty || x.BranchId == branchId), cancellationToken)
            ?? throw new ArgumentException("Ordem de Serviço não encontrada");

        if (os.SaleId.HasValue)
        {
            throw new InvalidOperationException($"A OS #{os.OrderNumber} já foi faturada na Venda '{os.SaleId.Value}'.");
        }

        var itemsDto = os.Items.Select(item => new ServiceOrderItemDto(
            Id: item.Id,
            ItemType: item.ItemType,
            DescriptionSnapshot: item.DescriptionSnapshot,
            SkuSnapshot: item.SkuSnapshot,
            BrandSnapshot: item.BrandSnapshot,
            EyeSide: item.EyeSide,
            Quantity: item.Quantity,
            GrossUnitPrice: item.GrossUnitPrice,
            ItemDiscountAmount: item.ItemDiscountAmount,
            AllocatedOrderDiscountAmount: item.AllocatedOrderDiscountAmount,
            NetUnitPrice: item.NetUnitPrice,
            NetLineTotal: item.NetLineTotal,
            AgreementId: item.AgreementId,
            AgreementDiscountAmount: item.AgreementDiscountAmount,
            RequiresStockReservation: item.RequiresStockReservation,
            StockReservationId: item.StockReservationId
        )).ToList();

        return new CheckoutPreviewResponse(
            ServiceOrderId: os.Id,
            OrderNumber: os.OrderNumber,
            CustomerId: os.CustomerId,
            CustomerName: os.Customer?.Name ?? "Cliente",
            SellerId: os.SellerProfileId,
            SellerName: os.SellerProfile?.User?.Name ?? "Vendedor",
            GrossAmount: os.GrossAmount,
            DiscountAmount: os.DiscountAmount,
            NetAmount: os.NetAmount,
            AgreementId: os.AgreementId,
            AgreementNameSnapshot: os.AgreementNameSnapshot,
            AgreementRuleSnapshot: os.AgreementRuleSnapshot,
            PricingDecisionSnapshotId: os.PricingDecisionSnapshotId,
            IsPricingStale: false, // Pode ser reavaliado pelo PricingGuard no frontend
            CommercialSnapshotVersion: os.CommercialSnapshotVersion,
            CommercialFrozenAt: os.CommercialFrozenAt,
            Items: itemsDto
        );
    }

    public async Task<CheckoutOpticalServiceOrderResponse> CheckoutAsync(
        Guid branchId,
        Guid id,
        CheckoutOpticalServiceOrderRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId ?? Guid.Empty;

        // 1. Idempotência por chave HTTP
        if (!string.IsNullOrEmpty(idempotencyKey))
        {
            var existingRecord = await _dbContext.Set<IdempotencyRecord>()
                .FirstOrDefaultAsync(x => x.IdempotencyKey == idempotencyKey && x.TenantId == tenantId, cancellationToken);

            if (existingRecord != null && existingRecord.ResponsePayload != null)
            {
                var cached = System.Text.Json.JsonSerializer.Deserialize<CheckoutOpticalServiceOrderResponse>(existingRecord.ResponsePayload);
                if (cached != null) return cached;
            }
        }

        // 2. Transação atômica
        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var os = await _dbContext.OpticalServiceOrders
                .Include(x => x.Items)
                .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId && (branchId == Guid.Empty || x.BranchId == branchId), cancellationToken)
                ?? throw new ArgumentException("Ordem de Serviço não encontrada");

            // 3. Trava de elegibilidade e OCC
            if (os.SaleId.HasValue)
            {
                throw new InvalidOperationException($"A Ordem de Serviço #{os.OrderNumber} já foi faturada na Venda '{os.SaleId.Value}'. Operação duplicada impedida.");
            }

            if (os.Version != request.Version)
            {
                throw new DbUpdateConcurrencyException($"Conflito de concorrência (409). A OS #{os.OrderNumber} foi modificada por outro operador.");
            }

            if (os.CommercialSnapshotVersion != request.CommercialSnapshotVersion)
            {
                throw new InvalidOperationException($"Condição comercial stale. A versão comercial da OS mudou.");
            }

            // 4. Validar Sessão de Caixa
            var cashSession = await _dbContext.CashSessions
                .FirstOrDefaultAsync(cs => cs.Id == request.CashSessionId && cs.TenantId == tenantId && cs.Status == "OPEN", cancellationToken);
            if (cashSession == null)
            {
                throw new InvalidOperationException("Caixa fechado ou inexistente para concluir a venda.");
            }

            // 5. Validar Pagamentos
            decimal totalPaid = request.PaymentLines.Sum(p => p.Amount);
            if (totalPaid < os.NetAmount)
            {
                throw new InvalidOperationException($"Valor pago ({totalPaid:C2}) é menor do que o total líquido da OS ({os.NetAmount:C2}).");
            }

            // 6. Criar Venda Definitiva (Sale)
            var saleNumber = $"VEN-{DateTime.UtcNow:yyyyMMdd}-{new Random().Next(1000, 9999)}";
            var sale = new Sale
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = os.BranchId,
                SaleNumber = saleNumber,
                CustomerId = os.CustomerId,
                SellerProfileId = os.SellerProfileId,
                TotalAmount = os.NetAmount,
                SubtotalAmount = os.GrossAmount,
                DiscountAmount = os.DiscountAmount,
                Status = "completed",
                CashSessionId = cashSession.Id,
                SoldAt = DateTimeOffset.UtcNow,
                CreatedAt = DateTimeOffset.UtcNow
            };

            _dbContext.Sales.Add(sale);
            await _dbContext.SaveChangesAsync(cancellationToken);

            // 7. Criar SaleItems a partir dos ServiceOrderItems congelados (não recriar do catálogo)
            foreach (var item in os.Items)
            {
                var saleItem = new SaleItem
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = os.BranchId,
                    SaleId = sale.Id,
                    ProductId = item.ProductId,
                    ProductVariantId = item.VariantId,
                    Description = item.DescriptionSnapshot,
                    Quantity = item.Quantity,
                    UnitPrice = item.GrossUnitPrice,
                    DiscountValue = item.ItemDiscountAmount + item.AllocatedOrderDiscountAmount,
                    LineTotal = item.NetLineTotal,
                    CreatedAt = DateTimeOffset.UtcNow
                };
                _dbContext.SaleItems.Add(saleItem);

                // 8. Consumir StockReservations e gerar StockMovement definitivo para itens estocáveis
                if (item.RequiresStockReservation && item.StockReservationId.HasValue)
                {
                    var reservation = await _dbContext.StockReservations
                        .FirstOrDefaultAsync(r => r.Id == item.StockReservationId.Value && r.TenantId == tenantId, cancellationToken);
                    if (reservation != null)
                    {
                        reservation.Status = "CONSUMED";
                        reservation.ConsumedQuantity = reservation.Quantity;
                    }

                    var stockMovement = new StockMovement
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        BranchId = os.BranchId,
                        ProductId = item.ProductId!.Value,
                        PhysicalDelta = -item.Quantity,
                        MovementType = "OUT",
                        Reason = "OS_CHECKOUT_OUT",
                        Notes = $"Baixa definitiva venda OS #{os.OrderNumber}",
                        ReferenceId = sale.Id,
                        CreatedAt = DateTimeOffset.UtcNow
                    };
                    _dbContext.StockMovements.Add(stockMovement);
                }
            }

            // 9. Registrar SalePayments e Movimentações de Caixa
            foreach (var p in request.PaymentLines)
            {
                var salePayment = new SalePayment
                {
                    TenantId = tenantId,
                    BranchId = os.BranchId,
                    CashSessionId = cashSession.Id,
                    SaleId = sale.Id,
                    Method = p.Method,
                    Amount = p.Amount,
                    PaidAt = DateTimeOffset.UtcNow,
                    CreatedAt = DateTimeOffset.UtcNow
                };
                _dbContext.SalePayments.Add(salePayment);

                if (p.Method.Equals("cash", StringComparison.OrdinalIgnoreCase) || p.Method.Equals("pix", StringComparison.OrdinalIgnoreCase))
                {
                    var cashMovement = new CashMovement
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        CashSessionId = cashSession.Id,
                        Type = "IN",
                        Amount = p.Amount,
                        Description = $"Recebimento Venda OS #{os.OrderNumber} ({p.Method.ToUpper()})",
                        CreatedAt = DateTimeOffset.UtcNow
                    };
                    _dbContext.CashMovements.Add(cashMovement);
                }
            }

            // 10. Vincular SaleId na OS (Link Bilateral) mantendo Status de Produção intacto (sem virar DELIVERED automaticamente)
            os.LinkSale(sale.Id);

            var checkoutLog = new
            {
                SaleId = sale.Id,
                SaleNumber = sale.SaleNumber,
                TotalAmount = sale.TotalAmount,
                PaymentsCount = request.PaymentLines.Count,
                CheckoutBy = _currentUser.UserId
            };
            os.AddEventLog(os.Status, os.Status, _currentUser.UserId ?? Guid.Empty, "CHECKOUT_COMPLETED", System.Text.Json.JsonSerializer.Serialize(checkoutLog));

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            var response = new CheckoutOpticalServiceOrderResponse(
                SaleId: sale.Id,
                SaleNumber: sale.SaleNumber,
                ServiceOrderId: os.Id,
                OrderNumber: os.OrderNumber,
                TotalAmount: sale.TotalAmount,
                CheckoutCompletedAt: DateTimeOffset.UtcNow,
                FiscalEnabled: false
            );

            if (!string.IsNullOrEmpty(idempotencyKey))
            {
                var record = new IdempotencyRecord
                {
                    IdempotencyKey = idempotencyKey,
                    TenantId = tenantId,
                    UserId = _currentUser.UserId ?? Guid.Empty,
                    ResponsePayload = System.Text.Json.JsonSerializer.Serialize(response),
                    ResponseStatusCode = 200
                };
                _dbContext.Set<IdempotencyRecord>().Add(record);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            return response;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
