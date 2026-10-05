namespace OticaSaas.Application.Modules.Sales.DTOs;

public record CreateDraftDto
{
    public required Guid BranchId { get; init; }
    public Guid? CustomerId { get; init; }
    public Guid? DoctorId { get; init; }
    public Guid? SellerProfileId { get; init; }
    public Guid? CashSessionId { get; init; }
    public string? Notes { get; init; }
}
