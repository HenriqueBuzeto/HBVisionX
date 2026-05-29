namespace OticaSaas.Api.Contracts.Doctors;

public sealed class DoctorListResponse
{
    public List<DoctorDto> Items { get; set; } = new();
}
