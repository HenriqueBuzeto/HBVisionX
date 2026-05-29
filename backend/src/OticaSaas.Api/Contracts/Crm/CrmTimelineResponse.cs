namespace OticaSaas.Api.Contracts.Crm;

public sealed class CrmTimelineResponse
{
    public List<object> Events { get; set; } = new();
    public List<object> Tasks { get; set; } = new();
    public List<object> Messages { get; set; } = new();
    public List<object> Timeline { get; set; } = new();
}
