namespace OticaSaas.Api.Contracts.Doctors;

public sealed class UpdateDoctorRequest
{
    public string? Name { get; set; }
    public string? Crm { get; set; }
    public string? Specialty { get; set; }
    public string? Cpf { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string[]? Tags { get; set; }
    public string? Notes { get; set; }
}
