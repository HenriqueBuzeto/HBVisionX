namespace OticaSaas.Api.Contracts.Stock;

public sealed class StockMovementsResponse
{
    public List<StockMovementDto> Items { get; set; } = new();
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
