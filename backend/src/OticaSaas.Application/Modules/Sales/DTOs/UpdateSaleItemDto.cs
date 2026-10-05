namespace OticaSaas.Application.Modules.Sales.DTOs;

public record UpdateSaleItemDto
{
    public required decimal Quantity { get; init; }
    public required decimal UnitPrice { get; init; }
    public string? Description { get; init; }
}
