using FluentValidation;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Customers.Commands;
using OticaSaas.Application.Modules.Customers.DTOs;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Customers.Handlers;

public class UpdateCustomerCommandHandler : ICommandHandler<UpdateCustomerCommand, Result>
{
    private readonly IValidator<UpdateCustomerCommand> _validator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly CustomerRepository _repository;
    private readonly ILogger<UpdateCustomerCommandHandler> _logger;

    public UpdateCustomerCommandHandler(
        IValidator<UpdateCustomerCommand> validator,
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        CustomerRepository repository,
        ILogger<UpdateCustomerCommandHandler> logger)
    {
        _validator = validator;
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result> Handle(UpdateCustomerCommand command, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result.Failure("Tenant não autenticado");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure("Usuário não autenticado");
        }

        var validationResult = await _validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return Result.Failure(validationResult.Errors.Select(e => e.ErrorMessage).ToList());
        }

        var customer = await _repository.GetByIdAsync(command.Id, _currentTenant.TenantId!.Value, cancellationToken);
        if (customer == null)
        {
            return Result.Failure("Cliente não encontrado");
        }

        // Normalizar CPF
        var normalizedCpf = !string.IsNullOrWhiteSpace(command.Customer.Cpf)
            ? System.Text.RegularExpressions.Regex.Replace(command.Customer.Cpf, @"\D", "")
            : null;

        // Verificar unicidade do CPF se mudou
        if (normalizedCpf != null && normalizedCpf.Length == 11 && normalizedCpf != customer.Cpf)
        {
            if (await _repository.ExistsByCpfAsync(_currentTenant.TenantId.Value, normalizedCpf, command.Id, cancellationToken))
            {
                return Result.Failure("CPF já cadastrado neste tenant");
            }
        }

        customer.Name = command.Customer.Name;
        customer.Cpf = normalizedCpf;
        customer.Rg = command.Customer.Rg;
        customer.BirthDate = command.Customer.BirthDate;
        customer.Gender = command.Customer.Gender;
        customer.Email = command.Customer.Email;
        customer.Phone = command.Customer.Phone;
        customer.Whatsapp = command.Customer.Whatsapp;
        customer.Address = command.Customer.Address;
        customer.Tags = command.Customer.Tags;
        customer.Notes = command.Customer.Notes;
        customer.InsuranceId = command.Customer.InsuranceId;
        customer.CustomerType = command.Customer.CustomerType;
        customer.UpdatedBy = _currentUser.UserId!.Value;
        customer.UpdatedAt = DateTime.UtcNow;

        _repository.Update(customer);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Cliente atualizado: {CustomerId} - {CustomerName} - TenantId: {TenantId} - UserId: {UserId}",
            customer.Id, customer.Name, customer.TenantId, customer.UpdatedBy);

        return Result.Success();
    }
}
