namespace OticaSaas.Api.Security;

public sealed class AccessExceptionPayload
{
    public string Code { get; set; } = "forbidden";
    public string Message { get; set; } = "Acesso negado.";
    public string? Permission { get; set; }
    public string? Mode { get; set; }
    public decimal? LimitValue { get; set; }
    public string? LimitPayload { get; set; }
    public bool? ApprovalRequired { get; set; }
    public string? Reason { get; set; }
}
