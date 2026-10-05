using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Sales.Mapping;

public record RawSaleHeader(
    string Id,
    string? Numero,
    string? Data,
    string? Status,
    string? ClienteId,
    string? VendedorId,
    string? FilialId,
    decimal Subtotal,
    decimal Desconto,
    decimal Acrescimo,
    decimal Total,
    string? CanceladoEm,
    string? CaixaId);

public record RawSaleItem(
    string Id,
    string VendaId,
    string ProdutoId,
    string? GradeId,
    decimal Qtd,
    decimal PrecoUnitario,
    decimal Desconto,
    decimal Total);

public record RawPayment(
    string Id,
    string VendaId,
    decimal Valor,
    string FormaPagto,
    string? CaixaId);

public record RawReceivable(
    string Id,
    string VendaId,
    int NumeroParcela,
    string Vencimento,
    decimal Valor,
    decimal ValorPago,
    string Status);

public record RawSaleDataset(
    RawSaleHeader Header,
    List<RawSaleItem> Items,
    List<RawPayment> Payments,
    List<RawReceivable> Receivables);

public interface ISalesSourceDatasetBuilder
{
    Task<List<RawSaleDataset>> BuildDatasetAsync(string connectionString, CancellationToken cancellationToken);
}
