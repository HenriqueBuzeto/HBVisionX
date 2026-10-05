namespace OticaSaas.Api.Common;

public sealed class DemoDataOptions
{
    public const string SectionName = "DemoData";

    public bool Enabled { get; set; } = false;

    public string AdminKey { get; set; } = string.Empty;
}
