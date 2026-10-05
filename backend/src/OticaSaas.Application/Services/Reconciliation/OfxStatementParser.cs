using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace OticaSaas.Application.Services.Reconciliation;

public sealed record OfxParsedTransaction(
    string FitId,
    DateOnly TxDate,
    decimal Amount,
    string Memo,
    string? CheckNum,
    string? PayeeName
);

public sealed record OfxParseResult(
    string BankId,
    string AccountId,
    string Currency,
    IReadOnlyList<OfxParsedTransaction> Transactions
);

public static class OfxStatementParser
{
    public static OfxParseResult Parse(string ofxContent)
    {
        if (string.IsNullOrWhiteSpace(ofxContent))
            throw new ArgumentException("OFX content cannot be empty", nameof(ofxContent));

        // Normalizar tags SGML não fechadas (OFX 1.x) para XML válido se necessário
        var xmlContent = ConvertOfxToXml(ofxContent);

        XDocument doc;
        try
        {
            doc = XDocument.Parse(xmlContent);
        }
        catch (Exception ex)
        {
            throw new InvalidDataException("Failed to parse OFX XML document", ex);
        }

        var bankId = doc.Root?.Element("BANKID")?.Value ?? doc.Root?.Descendants("BANKID").FirstOrDefault()?.Value ?? "";
        var acctId = doc.Root?.Element("ACCTID")?.Value ?? doc.Root?.Descendants("ACCTID").FirstOrDefault()?.Value ?? "";
        var currency = doc.Root?.Element("CURDEF")?.Value ?? doc.Root?.Descendants("CURDEF").FirstOrDefault()?.Value ?? "BRL";

        var transactions = new List<OfxParsedTransaction>();
        var stmtTrns = doc.Descendants("STMTTRN");

        foreach (var trn in stmtTrns)
        {
            var fitId = trn.Element("FITID")?.Value?.Trim() ?? string.Empty;
            var dtPostedRaw = trn.Element("DTPOSTED")?.Value?.Trim() ?? string.Empty;
            var trnamtRaw = trn.Element("TRNAMT")?.Value?.Trim() ?? "0";
            var memo = trn.Element("MEMO")?.Value?.Trim() ?? trn.Element("NAME")?.Value?.Trim() ?? string.Empty;
            var checkNum = trn.Element("CHECKNUM")?.Value?.Trim();
            var payeeName = trn.Element("NAME")?.Value?.Trim();

            if (string.IsNullOrEmpty(fitId))
                continue;

            var txDate = ParseOfxDate(dtPostedRaw);
            var amount = decimal.Parse(trnamtRaw, CultureInfo.InvariantCulture);

            transactions.Add(new OfxParsedTransaction(fitId, txDate, amount, memo, checkNum, payeeName));
        }

        return new OfxParseResult(bankId, acctId, currency, transactions);
    }

    private static DateOnly ParseOfxDate(string rawDate)
    {
        if (rawDate.Length >= 8)
        {
            var year = int.Parse(rawDate.Substring(0, 4));
            var month = int.Parse(rawDate.Substring(4, 2));
            var day = int.Parse(rawDate.Substring(6, 2));
            return new DateOnly(year, month, day);
        }
        return DateOnly.FromDateTime(DateTime.UtcNow);
    }

    private static string ConvertOfxToXml(string ofx)
    {
        // Se já tiver declaração XML, extrair do ponto <OFX> em diante
        var ofxIndex = ofx.IndexOf("<OFX>", StringComparison.OrdinalIgnoreCase);
        if (ofxIndex >= 0)
        {
            ofx = ofx.Substring(ofxIndex);
        }

        // Fechar tags SGML comuns do OFX 1.x (<TAG>VALUE -> <TAG>VALUE</TAG>)
        string[] tagsToClose = [
            "TRNTYPE", "DTPOSTED", "TRNAMT", "FITID", "CHECKNUM", "MEMO", "NAME",
            "BANKID", "ACCTID", "ACCTTYPE", "CURDEF", "BALAMT", "DTASOF", "CODE", "SEVERITY"
        ];

        foreach (var tag in tagsToClose)
        {
            var pattern = $@"<{tag}>([^<\r\n]+)";
            var replacement = $"<{tag}>$1</{tag}>";
            ofx = Regex.Replace(ofx, pattern, replacement, RegexOptions.IgnoreCase);
        }

        return ofx;
    }
}
