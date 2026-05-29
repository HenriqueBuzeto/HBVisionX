using OticaSaas.Api.Contracts.Doctors;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Api.Mappers;

public static class DoctorMapper
{
    public static DoctorDto ToDto(Doctor entity)
    {
        return new DoctorDto
        {
            Id = entity.Id,
            TenantId = entity.TenantId,
            Name = entity.Name,
            Crm = entity.Crm,
            Specialty = entity.Specialty,
            Cpf = entity.Cpf,
            Email = entity.Email,
            Phone = entity.Phone,
            Address = entity.Address,
            Tags = entity.Tags,
            Notes = entity.Notes,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }
}
