namespace OticaSaas.Application.Services.Purchases
{
    public class NfeImportOptions
    {
        public long MaxFileSizeBytes { get; set; } = 2 * 1024 * 1024; // 2 MB
        public int MaxItems { get; set; } = 500;
        public int MaxXmlDepth { get; set; } = 32;
        public int ValidationTimeoutMs { get; set; } = 5000;
    }
}
