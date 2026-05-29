using System.Security.Cryptography;
using System.Text;

namespace OticaSaas.Api.Fiscal;

public sealed class FakeFiscalProvider : IFiscalProvider
{
    public Task<IssueFiscalDocumentResult> IssueNfceAsync(Guid fiscalDocumentId, CancellationToken cancellationToken)
    {
        var accessKey = GenerateAccessKey(fiscalDocumentId);
        var protocol = $"FAKE-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}-{accessKey.Substring(0, 6)}";

        var xml = $"""
<?xml version=\"1.0\" encoding=\"utf-8\"?>
<NFeFake>
  <Id>{fiscalDocumentId}</Id>
  <Model>65</Model>
  <AccessKey>{accessKey}</AccessKey>
  <Protocol>{protocol}</Protocol>
  <AuthorizedAt>{DateTimeOffset.UtcNow:O}</AuthorizedAt>
</NFeFake>
""";

        // DANFE fake: placeholder bytes (not a real PDF)
        var danfeBytes = Encoding.UTF8.GetBytes($"DANFE-FAKE:{accessKey}");

        return Task.FromResult(new IssueFiscalDocumentResult(
            Ok: true,
            Status: "authorized",
            Message: "Autorizado (fake)",
            AccessKey: accessKey,
            Protocol: protocol,
            SefazStatusCode: "100",
            SefazMessage: "Autorizado o uso da NF-e (fake)",
            XmlAuthorized: xml,
            DanfePdf: danfeBytes));
    }

    private static string GenerateAccessKey(Guid id)
    {
        // NFC-e access key is 44 numeric digits; we generate a deterministic numeric string from a hash.
        var bytes = SHA256.HashData(id.ToByteArray());
        var sb = new StringBuilder(44);
        foreach (var b in bytes)
        {
            sb.Append((b % 10).ToString());
            if (sb.Length >= 44) break;
        }

        // pad defensively
        while (sb.Length < 44) sb.Append('0');
        return sb.ToString();
    }
}
