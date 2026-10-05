using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace OticaSaas.Application.Services.Reconciliation;

public sealed record AcquirerParsedRecord(
    string AcquirerName,
    string MerchantId,
    string Nsu,
    string AuthorizationCode,
    string? PixEndToEndId,
    int InstallmentNumber,
    decimal GrossAmount,
    decimal MdrAmount,
    decimal AnticipationFeeAmount,
    decimal NetAmount,
    DateOnly TransactionDate,
    DateOnly SettlementDate
);

public static class AcquirerCsvStatementParser
{
    public static IReadOnlyList<AcquirerParsedRecord> ParseCsv(string csvContent, string acquirerName = "Generic")
    {
        if (string.IsNullOrWhiteSpace(csvContent))
            return Array.Empty<AcquirerParsedRecord>();

        var records = new List<AcquirerParsedRecord>();
        using var reader = new StringReader(csvContent);
        
        string? line;
        bool isHeader = true;

        while ((line = reader.ReadLine()) != null)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            // Ignorar linha de cabeçalho
            if (isHeader)
            {
                isHeader = false;
                if (line.Contains("nsu", StringComparison.OrdinalIgnoreCase) || line.Contains("merchant", StringComparison.OrdinalIgnoreCase))
                    continue;
            }

            var parts = line.Split(new[] { ',', ';' }, StringSplitOptions.TrimEntries);
            if (parts.Length < 7)
                continue;

            // Formato esperado CSV (MerchantId;NSU;AuthCode;Installment;GrossAmt;MdrAmt;NetAmt;TxDate;SettlementDate)
            var merchantId = parts[0];
            var nsu = parts[1];
            var authCode = parts[2];
            int.TryParse(parts[3], out var installment);
            if (installment <= 0) installment = 1;

            decimal.TryParse(parts[4], NumberStyles.Any, CultureInfo.InvariantCulture, out var gross);
            decimal.TryParse(parts[5], NumberStyles.Any, CultureInfo.InvariantCulture, out var mdr);
            decimal.TryParse(parts[6], NumberStyles.Any, CultureInfo.InvariantCulture, out var net);

            var txDate = parts.Length > 7 && DateOnly.TryParse(parts[7], out var td) ? td : DateOnly.FromDateTime(DateTime.UtcNow);
            var stDate = parts.Length > 8 && DateOnly.TryParse(parts[8], out var sd) ? sd : txDate;

            records.Add(new AcquirerParsedRecord(
                AcquirerName: acquirerName,
                MerchantId: merchantId,
                Nsu: nsu,
                AuthorizationCode: authCode,
                PixEndToEndId: null,
                InstallmentNumber: installment,
                GrossAmount: gross,
                MdrAmount: mdr,
                AnticipationFeeAmount: 0m,
                NetAmount: net > 0 ? net : (gross - mdr),
                TransactionDate: txDate,
                SettlementDate: stDate
            ));
        }

        return records;
    }
}
