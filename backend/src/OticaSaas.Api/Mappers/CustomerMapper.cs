using OticaSaas.Api.Contracts.Customers;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Api.Mappers;

public static class CustomerMapper
{
    public static CustomerDto ToDto(Customer entity)
    {
        return new CustomerDto
        {
            Id = entity.Id,
            TenantId = entity.TenantId,
            OriginBranchId = entity.OriginBranchId,
            Name = entity.Name,
            Cpf = entity.Cpf,
            Rg = entity.Rg,
            BirthDate = entity.BirthDate,
            Gender = entity.Gender,
            Email = entity.Email,
            Phone = entity.Phone,
            Whatsapp = entity.Whatsapp,
            Address = entity.Address,
            Tags = entity.Tags,
            Notes = entity.Notes,
            InsuranceId = entity.InsuranceId,
            CustomerType = entity.CustomerType,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }
}
