using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common;
using OticaSaas.Domain.Common;
using OticaSaas.Application.Modules.Customers.DTOs;
using OticaSaas.Application.Modules.Customers.Queries;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Customers.Handlers;

public class GetCustomerByIdQueryHandler : IQueryHandler<GetCustomerByIdQuery, Result<CustomerDto>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IEncryptionService _encryptionService;
    private readonly CustomerRepository _repository;
    private readonly AppDbContext _dbContext;
    private readonly ILogger<GetCustomerByIdQueryHandler> _logger;

    public GetCustomerByIdQueryHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IEncryptionService encryptionService,
        CustomerRepository repository,
        AppDbContext dbContext,
        ILogger<GetCustomerByIdQueryHandler> logger)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _encryptionService = encryptionService;
        _repository = repository;
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Result<CustomerDto>> Handle(GetCustomerByIdQuery query, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result<CustomerDto>.Failure("Tenant não autenticado");
        }

        var customer = await _repository.GetByIdAsync(query.Id, _currentTenant.TenantId!.Value, cancellationToken);
        if (customer == null)
        {
            return Result<CustomerDto>.Failure("Cliente não encontrado");
        }

        var legacyCode = await _dbContext.MigrationImportedEntities
            .Where(x => x.TenantId == customer.TenantId && x.EntityType == "Customer" && x.TargetRecordId == customer.Id.ToString())
            .Select(x => x.SourcePrimaryKey)
            .FirstOrDefaultAsync(cancellationToken);

        var hasSensitiveRead = _currentUser.HasPermission("customers.sensitive.read");

        var dto = new CustomerDto
        {
            Id = customer.Id,
            TenantId = customer.TenantId,
            OriginBranchId = customer.OriginBranchId,
            Name = customer.Name,
            Cpf = hasSensitiveRead ? customer.Cpf : _encryptionService.MaskCpf(customer.Cpf),
            Rg = customer.Rg,
            BirthDate = customer.BirthDate,
            Gender = customer.Gender,
            Email = hasSensitiveRead ? customer.Email : _encryptionService.MaskEmail(customer.Email),
            Phone = hasSensitiveRead ? customer.Phone : _encryptionService.MaskPhone(customer.Phone),
            Whatsapp = customer.Whatsapp,
            Address = customer.Address,
            Tags = customer.Tags,
            Notes = hasSensitiveRead ? customer.Notes : "***",
            InsuranceId = customer.InsuranceId,
            CustomerType = customer.CustomerType,
            Code = legacyCode ?? customer.Id.ToString().Substring(0, 8),
            CreatedAt = customer.CreatedAt,
            UpdatedAt = customer.UpdatedAt
        };

        _logger.LogInformation("Cliente obtido por ID: {CustomerId} - {CustomerName} - TenantId: {TenantId} - SensitiveRead: {SensitiveRead}",
            customer.Id, customer.Name, customer.TenantId, hasSensitiveRead);

        return Result<CustomerDto>.Success(dto);
    }
}
