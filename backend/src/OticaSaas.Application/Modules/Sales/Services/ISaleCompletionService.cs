using System;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.Modules.Sales.DTOs;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Application.Modules.Sales.Services;

public interface ISaleCompletionService
{
    Task<Sale> CompleteAsync(Guid tenantId, Guid userId, Guid saleId, CompleteSaleDto request, CancellationToken cancellationToken);
    Task<OpticalServiceOrder> AttachPrescriptionAndGenerateOSAsync(Guid tenantId, Guid userId, Guid saleId, Guid prescriptionId, CancellationToken cancellationToken);
}
