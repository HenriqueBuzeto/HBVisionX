using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.OS.DTOs;

namespace OticaSaas.Application.OS.UseCases;

public interface IOpticalServiceOrderUseCases
{
    Task<OpticalServiceOrderDetailResponse> CreateAsync(Guid branchId, CreateOpticalServiceOrderRequest request, string idempotencyKey, CancellationToken cancellationToken);
    Task<OpticalServiceOrderDetailResponse> UpdateAsync(Guid branchId, Guid id, UpdateOpticalServiceOrderRequest request, CancellationToken cancellationToken);
    Task<OpticalServiceOrderDetailResponse?> GetByIdAsync(Guid branchId, Guid id, CancellationToken cancellationToken);
    Task<OpticalServiceOrderSummaryResponse> GetSummaryAsync(Guid branchId, CancellationToken cancellationToken);
    Task<IReadOnlyList<EventLogDto>> GetTimelineAsync(Guid branchId, Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<InspectionDto>> GetInspectionsAsync(Guid branchId, Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<RemakeDto>> GetRemakesAsync(Guid branchId, Guid id, CancellationToken cancellationToken);
    
    Task<List<OpticalServiceOrderDetailResponse>> ListAsync(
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
        CancellationToken cancellationToken);
    
    Task TransitionToAwaitFrameAsync(Guid branchId, Guid id, long version, CancellationToken cancellationToken);
    Task TransitionToReadyForLabAsync(Guid branchId, Guid id, long version, CancellationToken cancellationToken);
    Task TransitionToSendToLabAsync(Guid branchId, Guid id, long version, Guid? labSupplierId, string? externalOrderNumber, CancellationToken cancellationToken);
    Task TransitionToConfirmLabStartAsync(Guid branchId, Guid id, long version, CancellationToken cancellationToken);
    Task TransitionToReceiveFromLabAsync(Guid branchId, Guid id, long version, CancellationToken cancellationToken);
    Task TransitionToInspectionAsync(Guid branchId, Guid id, long version, CancellationToken cancellationToken);
    Task TransitionToReadyForDeliveryAsync(Guid branchId, Guid id, long version, CancellationToken cancellationToken);
    Task TransitionToDeliverAsync(Guid branchId, Guid id, long version, CancellationToken cancellationToken);
    
    Task AddInspectionAsync(Guid branchId, Guid id, AddInspectionRequest request, CancellationToken cancellationToken);
    Task AddRemakeAsync(Guid branchId, Guid id, AddRemakeRequest request, CancellationToken cancellationToken);
    
    Task HoldAsync(Guid branchId, Guid id, long version, string reason, CancellationToken cancellationToken);
    Task ResumeAsync(Guid branchId, Guid id, long version, CancellationToken cancellationToken);
    Task CancelAsync(Guid branchId, Guid id, long version, string reason, CancellationToken cancellationToken);

    Task<IReadOnlyList<ReadyForCheckoutResponse>> GetReadyForCheckoutAsync(Guid branchId, string? search, CancellationToken cancellationToken);
    Task<CheckoutPreviewResponse> GetCheckoutPreviewAsync(Guid branchId, Guid id, CancellationToken cancellationToken);
    Task<CheckoutOpticalServiceOrderResponse> CheckoutAsync(Guid branchId, Guid id, CheckoutOpticalServiceOrderRequest request, string idempotencyKey, CancellationToken cancellationToken);
}
