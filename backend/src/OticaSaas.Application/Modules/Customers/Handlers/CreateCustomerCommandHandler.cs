using FluentValidation;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Customers.Commands;
using OticaSaas.Application.Modules.Customers.DTOs;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Customers.Handlers;

public class CreateCustomerCommandHandler : ICommandHandler<CreateCustomerCommand, Result<Guid>>
{
    private readonly IValidator<CreateCustomerCommand> _validator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly CustomerRepository _repository;
    private readonly ILogger<CreateCustomerCommandHandler> _logger;

    public CreateCustomerCommandHandler(
        IValidator<CreateCustomerCommand> validator,
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        CustomerRepository repository,
        ILogger<CreateCustomerCommandHandler> logger)
    {
        _validator = validator;
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<Guid>> Handle(CreateCustomerCommand command, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result<Guid>.Failure("Tenant não autenticado");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result<Guid>.Failure("Usuário não autenticado");
        }

        var validationResult = await _validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return Result<Guid>.Failure(validationResult.Errors.Select(e => e.ErrorMessage).ToList());
        }

        // Normalizar CPF
        var normalizedCpf = !string.IsNullOrWhiteSpace(command.Customer.Cpf)
            ? System.Text.RegularExpressions.Regex.Replace(command.Customer.Cpf, @"\D", "")
            : null;

        // Verificar unicidade do CPF
        if (normalizedCpf != null && normalizedCpf.Length == 11)
        {
            if (await _repository.ExistsByCpfAsync(_currentTenant.TenantId!.Value, normalizedCpf, cancellationToken))
            {
                return Result<Guid>.Failure("CPF já cadastrado neste tenant");
            }
        }

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = _currentTenant.TenantId!.Value,
            OriginBranchId = command.Customer.OriginBranchId,
            Name = command.Customer.Name,
            Cpf = normalizedCpf,
            Rg = command.Customer.Rg,
            BirthDate = command.Customer.BirthDate,
            Gender = command.Customer.Gender,
            Email = command.Customer.Email,
            Phone = command.Customer.Phone,
            Whatsapp = command.Customer.Whatsapp,
            Address = command.Customer.Address,
            Tags = command.Customer.Tags,
            Notes = command.Customer.Notes,
            InsuranceId = command.Customer.InsuranceId,
            CustomerType = command.Customer.CustomerType,
            CreatedBy = _currentUser.UserId!.Value,
            CreatedAt = DateTime.UtcNow,
            UpdatedBy = _currentUser.UserId.Value,
            UpdatedAt = DateTime.UtcNow
        };

        _repository.Add(customer);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Cliente criado: {CustomerId} - {CustomerName} - TenantId: {TenantId} - UserId: {UserId}",
            customer.Id, customer.Name, customer.TenantId, customer.CreatedBy);

        return Result<Guid>.Success(customer.Id);
    }
}
