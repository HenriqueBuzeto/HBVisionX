namespace OticaSaas.Application.Modules.Sales.DTOs;

public record CancelSaleDto
{
    public required string Reason { get; set; }
    public Guid? AuthorizedByUserId { get; set; }
}
