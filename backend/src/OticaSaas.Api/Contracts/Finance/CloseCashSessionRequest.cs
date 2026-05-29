namespace OticaSaas.Api.Contracts.Finance;

public sealed class CloseCashSessionRequest
{
    public Dictionary<string, long>? ExpectedByMethodCents { get; set; }
    public Dictionary<string, long>? CountedByMethodCents { get; set; }
    public string? ClosingNote { get; set; }
    public string? Justification { get; set; }
    public long? DifferenceApprovalThresholdCents { get; set; }
}
