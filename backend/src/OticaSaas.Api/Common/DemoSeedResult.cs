namespace OticaSaas.Api.Common;

public sealed class DemoSeedResult
{
    public Guid TenantId { get; set; }
    public string TenantName { get; set; } = string.Empty;
    public List<Guid> BranchIds { get; set; } = new();
    public List<string> UserEmails { get; set; } = new();
    public string Password { get; set; } = string.Empty;
    public DemoSeedCreatedCounts Created { get; set; } = new();
}

public sealed class DemoSeedCreatedCounts
{
    public int Insurances { get; set; }
    public int Suppliers { get; set; }
    public int Laboratories { get; set; }
    public int Doctors { get; set; }
    public int Customers { get; set; }

    public int ProductBrands { get; set; }
    public int ProductCategories { get; set; }
    public int ProductCollections { get; set; }
    public int Products { get; set; }

    public int CashSessions { get; set; }
    public int CashMovements { get; set; }

    public int Sales { get; set; }
}
