using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Api.Fiscal;

public sealed class MockFiscalProvider : IFiscalProvider
{
    // Mock Behavior Configuration
    public static bool AlwaysAuthorize { get; set; } = true;
    public static bool AlwaysReject { get; set; } = false;
    public static bool ForceContingency { get; set; } = false;
    public static int SimulatedDelayMs { get; set; } = 0;

    public async Task<IssueFiscalDocumentResult> IssueNfceAsync(Guid fiscalDocumentId, CancellationToken cancellationToken)
    {
        if (SimulatedDelayMs > 0)
        {
            await Task.Delay(SimulatedDelayMs, cancellationToken);
        }

        var accessKey = GenerateAccessKey(fiscalDocumentId);
        var protocol = $"SIMULADO-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}-{accessKey.Substring(0, 6)}";

        var xml = $"""
        <?xml version="1.0" encoding="utf-8"?>
        <NFeSimulada>
          <Id>{fiscalDocumentId}</Id>
          <Model>65</Model>
          <AccessKey>{accessKey}</AccessKey>
          <Protocol>{protocol}</Protocol>
          <AuthorizedAt>{DateTimeOffset.UtcNow:O}</AuthorizedAt>
          <Disclaimer>Documento Fiscal Simulado - Sem Validade Fiscal</Disclaimer>
          <Ambiente>Simulado</Ambiente>
        </NFeSimulada>
        """;

        var danfeBytes = Encoding.UTF8.GetBytes($"DANFE-SIMULADO:{accessKey} - Documento Fiscal Simulado - Sem Validade Fiscal");

        if (AlwaysReject)
        {
            return new IssueFiscalDocumentResult(
                Ok: false,
                Status: "rejected",
                Message: "Rejeição Simulada do Provedor Fiscal",
                AccessKey: null,
                Protocol: null,
                SefazStatusCode: "778",
                SefazMessage: "Rejeicao: Informado NCM inexistente (Simulado)",
                XmlAuthorized: null,
                DanfePdf: null);
        }

        if (ForceContingency)
        {
            return new IssueFiscalDocumentResult(
                Ok: false,
                Status: "failed",
                Message: "Instabilidade no Provedor Fiscal Simulado. Emitido em Contingencia Offline.",
                AccessKey: accessKey,
                Protocol: null,
                SefazStatusCode: "500",
                SefazMessage: "Erro de Conexao com Provedor Simulado",
                XmlAuthorized: xml,
                DanfePdf: danfeBytes);
        }

        // Default successful simulated authorization
        return new IssueFiscalDocumentResult(
            Ok: true,
            Status: "authorized",
            Message: "Documento Fiscal Simulado Autorizado",
            AccessKey: accessKey,
            Protocol: protocol,
            SefazStatusCode: "100",
            SefazMessage: "Autorizado o uso do Documento Fiscal (Simulado)",
            XmlAuthorized: xml,
            DanfePdf: danfeBytes);
    }



    private static string GenerateAccessKey(Guid id)
    {
        var bytes = SHA256.HashData(id.ToByteArray());
        var sb = new StringBuilder(44);
        foreach (var b in bytes)
        {
            sb.Append((b % 10).ToString());
            if (sb.Length >= 44) break;
        }
        while (sb.Length < 44) sb.Append('0');
        return sb.ToString();
    }
}
