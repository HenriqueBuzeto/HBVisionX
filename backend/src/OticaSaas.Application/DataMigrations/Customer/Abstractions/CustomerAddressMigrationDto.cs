namespace OticaSaas.Application.DataMigrations.Customer.Abstractions;

public sealed record CustomerAddressMigrationDto(
    string? Street,
    string? Number,
    string? Complement,
    string? District,
    string? City,
    string? State,
    string? PostalCode);
