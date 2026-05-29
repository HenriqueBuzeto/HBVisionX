namespace OticaSaas.Api.Contracts.Finance;

public sealed class OpenCashSessionRequest
{
    public string? CashId { get; set; }
    public string? CashLabel { get; set; }
    public string? OperatorUserId { get; set; }
    public string? OperatorName { get; set; }
    public string? Shift { get; set; }
    public string? OpeningNote { get; set; }
    public Dictionary<string, long>? InitialByMethodCents { get; set; }
}
