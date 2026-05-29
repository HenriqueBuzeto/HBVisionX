namespace OticaSaas.Api.AI;

public interface IAiCrmClient
{
    Task<CustomerSummaryResponse> GetCustomerSummaryAsync(CustomerSummaryRequest request, CancellationToken cancellationToken = default);
    Task<ClassifyResponseResponse> ClassifyResponseAsync(ClassifyResponseRequest request, CancellationToken cancellationToken = default);
    Task<GenerateMessageResponse> GenerateMessageAsync(GenerateMessageRequest request, CancellationToken cancellationToken = default);
}

// Request DTOs
public sealed class CustomerSummaryRequest
{
    public string CustomerId { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerEmail { get; set; }
    public string? CustomerPhone { get; set; }
    public List<PurchaseInfo> PurchaseHistory { get; set; } = new();
    public float TotalSpent { get; set; }
    public int PurchaseCount { get; set; }
    public DateTime? LastPurchaseDate { get; set; }
    public int? DaysSinceLastPurchase { get; set; }
}

public sealed class PurchaseInfo
{
    public string ProductName { get; set; } = string.Empty;
    public float Total { get; set; }
    public DateTime PurchaseDate { get; set; }
}

public sealed class CustomerSummaryResponse
{
    public string Summary { get; set; } = string.Empty;
    public string PurchaseProfile { get; set; } = string.Empty;
    public float SatisfactionScore { get; set; }
    public string ChurnRisk { get; set; } = string.Empty;
    public float RepurchaseProbability { get; set; }
    public string NextBestAction { get; set; } = string.Empty;
    public List<string> Insights { get; set; } = new();
}

public sealed class ClassifyResponseRequest
{
    public string Message { get; set; } = string.Empty;
    public string? CustomerId { get; set; }
    public Dictionary<string, object>? Context { get; set; }
}

public sealed class ClassifyResponseResponse
{
    public string Sentiment { get; set; } = string.Empty;
    public float SentimentScore { get; set; }
    public string Intent { get; set; } = string.Empty;
    public string Urgency { get; set; } = string.Empty;
    public bool NeedsHumanIntervention { get; set; }
    public string? SuggestedResponse { get; set; }
    public float Confidence { get; set; }
}

public sealed class GenerateMessageRequest
{
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerProfile { get; set; }
    public string? ProductName { get; set; }
    public string WorkflowStage { get; set; } = string.Empty;
    public Dictionary<string, object> TemplateVariables { get; set; } = new();
    public string Tone { get; set; } = "professional";
}

public sealed class GenerateMessageResponse
{
    public string Message { get; set; } = string.Empty;
    public string? Subject { get; set; }
    public string PersonalizationLevel { get; set; } = string.Empty;
    public float Confidence { get; set; }
}
