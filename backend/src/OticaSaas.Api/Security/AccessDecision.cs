namespace OticaSaas.Api.Security;

public sealed record AccessDecision(
    bool Allowed,
    string Mode,
    decimal? LimitValue = null,
    string? LimitPayload = null,
    bool ApprovalRequired = false,
    string? Reason = null);
