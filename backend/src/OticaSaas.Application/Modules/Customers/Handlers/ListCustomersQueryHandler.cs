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

public class ListCustomersQueryHandler : IQueryHandler<ListCustomersQuery, Result<PagedResult<CustomerDto>>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IEncryptionService _encryptionService;
    private readonly CustomerRepository _repository;
    private readonly AppDbContext _dbContext;
    private readonly ILogger<ListCustomersQueryHandler> _logger;

    public ListCustomersQueryHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IEncryptionService encryptionService,
        CustomerRepository repository,
        AppDbContext dbContext,
        ILogger<ListCustomersQueryHandler> logger)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _encryptionService = encryptionService;
        _repository = repository;
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Result<PagedResult<CustomerDto>>> Handle(ListCustomersQuery query, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result<PagedResult<CustomerDto>>.Failure("Tenant não autenticado");
        }

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 ? 20 : query.PageSize;
        pageSize = pageSize > 100 ? 100 : pageSize;

        var customers = await _repository.ListAsync(
            _currentTenant.TenantId!.Value,
            query.Search,
            page,
            pageSize,
            cancellationToken);

        var total = await _repository.CountAsync(
            _currentTenant.TenantId.Value,
            query.Search,
            cancellationToken);

        var customerIds = customers.Select(c => c.Id.ToString()).ToList();
        var legacyCodes = await _dbContext.MigrationImportedEntities
            .Where(x => x.TenantId == _currentTenant.TenantId.Value && x.EntityType == "Customer" && customerIds.Contains(x.TargetRecordId))
            .ToDictionaryAsync(x => x.TargetRecordId, x => x.SourcePrimaryKey, cancellationToken);

        var hasSensitiveRead = _currentUser.HasPermission("customers.sensitive.read");

        var items = customers.Select(c => new CustomerDto
        {
            Id = c.Id,
            TenantId = c.TenantId,
            OriginBranchId = c.OriginBranchId,
            Name = c.Name,
            Cpf = hasSensitiveRead ? c.Cpf : _encryptionService.MaskCpf(c.Cpf),
            Rg = c.Rg,
            BirthDate = c.BirthDate,
            Gender = c.Gender,
            Email = hasSensitiveRead ? c.Email : _encryptionService.MaskEmail(c.Email),
            Phone = hasSensitiveRead ? c.Phone : _encryptionService.MaskPhone(c.Phone),
            Whatsapp = c.Whatsapp,
            Address = c.Address,
            Tags = c.Tags,
            Notes = hasSensitiveRead ? c.Notes : "***",
            InsuranceId = c.InsuranceId,
            CustomerType = c.CustomerType,
            Code = legacyCodes.TryGetValue(c.Id.ToString(), out var legCode) ? legCode : c.Id.ToString().Substring(0, 8),
            CreatedAt = c.CreatedAt,
            UpdatedAt = c.UpdatedAt
        }).ToList();

        _logger.LogInformation("Listagem de clientes - TenantId: {TenantId} - Page: {Page} - PageSize: {PageSize} - Total: {Total} - SensitiveRead: {SensitiveRead}",
            _currentTenant.TenantId, page, pageSize, total, hasSensitiveRead);

        var pagedResult = new PagedResult<CustomerDto>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };

        return Result<PagedResult<CustomerDto>>.Success(pagedResult);
    }
}
