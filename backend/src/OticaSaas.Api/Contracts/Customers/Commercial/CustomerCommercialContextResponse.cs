namespace OticaSaas.Api.Contracts.Customers.Commercial;

public sealed class CustomerCommercialContextResponse
{
    public Guid CustomerId { get; init; }

    public string Status { get; init; } = "active";

    public bool CanSell { get; init; } = true;
    public bool CanUseCredit { get; init; } = true;

    public List<CustomerCommercialBlockDto> Blocks { get; init; } = [];
    public CustomerCommercialCreditDto? Credit { get; init; }
    public CustomerCommercialAgreementDto? Agreement { get; init; }

    public List<CustomerCommercialDiscountRuleDto> DiscountRules { get; init; } = [];
    public CustomerCommercialEffectiveDiscountDto? EffectiveDiscount { get; init; }

    public List<CustomerCommercialAlertDto> Alerts { get; init; } = [];
}

public sealed class CustomerCommercialBlockDto
{
    public Guid Id { get; init; }
    public string BlockType { get; init; } = "manual";
    public string Severity { get; init; } = "warning";
    public string? Reason { get; init; }

    public bool Active { get; init; } = true;

    public DateTimeOffset? StartsAt { get; init; }
    public DateTimeOffset? EndsAt { get; init; }
}

public sealed class CustomerCommercialCreditDto
{
    public decimal Limit { get; init; }
    public decimal Used { get; init; }
    public decimal Available { get; init; }
    public string RiskLevel { get; init; } = "low";

    public bool AllowOverLimit { get; init; }
    public bool RequiresApprovalOverLimit { get; init; }
}

public sealed class CustomerCommercialAgreementDto
{
    public Guid AgreementId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Code { get; init; }

    public string DiscountType { get; init; } = "percentage";
    public decimal? DiscountValue { get; init; }
    public decimal? MaxDiscountPercentage { get; init; }

    public bool RequiresAuthorization { get; init; }
    public bool RequiresCardNumber { get; init; }

    public string? CardNumber { get; init; }
    public DateOnly? ValidUntil { get; init; }
}

public sealed class CustomerCommercialDiscountRuleDto
{
    public string Source { get; init; } = "discount_table";
    public Guid? RuleId { get; init; }

    public string DiscountType { get; init; } = "percentage";
    public decimal? DiscountValue { get; init; }
    public bool RequiresApproval { get; init; }
}

public sealed class CustomerCommercialEffectiveDiscountDto
{
    public string Source { get; init; } = "promotion";
    public Guid? SourceId { get; init; }

    public Guid? DiscountTableId { get; init; }
    public Guid? DiscountRuleId { get; init; }

    public string Specificity { get; init; } = "general";

    public string DiscountType { get; init; } = "percentage";
    public decimal? DiscountValue { get; init; }
    public bool RequiresApproval { get; init; }

    public string Message { get; init; } = string.Empty;
}

public sealed class CustomerCommercialAlertDto
{
    public string Type { get; init; } = "info";
    public string Severity { get; init; } = "info";
    public string Message { get; init; } = string.Empty;
}
