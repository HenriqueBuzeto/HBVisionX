using System;

namespace OticaSaas.Domain.Entities;

public sealed class SystemFeatureFlag : BaseEntity
{
    public string Key { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public string Description { get; set; } = string.Empty;
    public string RolloutStrategy { get; set; } = "all"; // all, beta, percentage
}
