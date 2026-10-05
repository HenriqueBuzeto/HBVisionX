using System;
using System.Collections.Generic;

namespace OticaSaas.Application.Services.Reconciliation.AcquirerParsers;

public interface IAcquirerStatementParser
{
    string AcquirerName { get; }
    IReadOnlyList<AcquirerParsedRecord> Parse(string content);
}

public sealed class StoneStatementParser : IAcquirerStatementParser
{
    public string AcquirerName => "Stone";

    public IReadOnlyList<AcquirerParsedRecord> Parse(string content)
    {
        return AcquirerCsvStatementParser.ParseCsv(content, AcquirerName);
    }
}

public sealed class CieloStatementParser : IAcquirerStatementParser
{
    public string AcquirerName => "Cielo";

    public IReadOnlyList<AcquirerParsedRecord> Parse(string content)
    {
        return AcquirerCsvStatementParser.ParseCsv(content, AcquirerName);
    }
}

public sealed class RedeStatementParser : IAcquirerStatementParser
{
    public string AcquirerName => "Rede";

    public IReadOnlyList<AcquirerParsedRecord> Parse(string content)
    {
        return AcquirerCsvStatementParser.ParseCsv(content, AcquirerName);
    }
}

public sealed class PagBankStatementParser : IAcquirerStatementParser
{
    public string AcquirerName => "PagBank";

    public IReadOnlyList<AcquirerParsedRecord> Parse(string content)
    {
        return AcquirerCsvStatementParser.ParseCsv(content, AcquirerName);
    }
}

public static class AcquirerParserFactory
{
    private static readonly Dictionary<string, IAcquirerStatementParser> Parsers = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Stone"] = new StoneStatementParser(),
        ["Cielo"] = new CieloStatementParser(),
        ["Rede"] = new RedeStatementParser(),
        ["PagBank"] = new PagBankStatementParser()
    };

    public static IAcquirerStatementParser GetParser(string acquirerName)
    {
        if (Parsers.TryGetValue(acquirerName, out var parser))
            return parser;

        return new StoneStatementParser(); // Fallback adapter
    }
}
