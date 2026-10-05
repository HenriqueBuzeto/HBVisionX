using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

public class Convention : AuditableEntity
{
    public Guid? BranchId { get; set; } // Null implies tenant-wide
    
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string CompanyEntity { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal? DefaultDiscountPercentage { get; set; }
    
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? ValidFrom { get; set; }
    public DateTimeOffset? ValidUntil { get; set; }
    
    public long Version { get; set; } = 1;
    
    private readonly List<ConventionRule> _rules = new();
    public IReadOnlyCollection<ConventionRule> Rules => _rules.AsReadOnly();
    
    private readonly List<ConventionMember> _members = new();
    public IReadOnlyCollection<ConventionMember> Members => _members.AsReadOnly();
    
    public void AddRule(ConventionRule rule)
    {
        _rules.Add(rule);
    }
}
