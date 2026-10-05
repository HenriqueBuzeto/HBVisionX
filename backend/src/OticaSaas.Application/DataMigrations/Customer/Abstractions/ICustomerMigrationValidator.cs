using System.Collections.Generic;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Customer.Abstractions;

public record CustomerValidationResult(
    bool IsValid, 
    List<CustomerValidationError> Errors);

public record CustomerValidationError(
    string PropertyName,
    string ErrorCode,
    string ErrorMessage,
    int? MaxLength,
    int? ActualLength,
    string OriginalValueMasked,
    string SuggestedAction,
    string Severity = "error");

public interface ICustomerMigrationValidator
{
    CustomerValidationResult Validate(
        OticaSaas.Domain.Entities.Customer customer, 
        string sourcePrimaryKey,
        AppDbContext dbContext);
}
