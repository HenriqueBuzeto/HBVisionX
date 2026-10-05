using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace OticaSaas.Application.DataMigrations.Sales.Mapping;

public sealed class SqliteSalesSourceDatasetBuilder : ISalesSourceDatasetBuilder
{
    public async Task<List<RawSaleDataset>> BuildDatasetAsync(string connectionString, CancellationToken cancellationToken)
    {
        var datasets = new List<RawSaleDataset>();

        using (var conn = new SqliteConnection(connectionString))
        {
            await conn.OpenAsync(cancellationToken);

            // Fetch all headers
            var headers = new List<RawSaleHeader>();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT id, numero, data, status, cliente_id, vendedor_id, filial_id, subtotal, desconto, acrescimo, total, cancelado_em, caixa_id FROM venda";
                using (var reader = await cmd.ExecuteReaderAsync(cancellationToken))
                {
                    while (await reader.ReadAsync(cancellationToken))
                    {
                        headers.Add(new RawSaleHeader(
                            Id: reader.GetString(0),
                            Numero: reader.IsDBNull(1) ? null : reader.GetString(1),
                            Data: reader.IsDBNull(2) ? null : reader.GetString(2),
                            Status: reader.IsDBNull(3) ? null : reader.GetString(3),
                            ClienteId: reader.IsDBNull(4) ? null : reader.GetString(4),
                            VendedorId: reader.IsDBNull(5) ? null : reader.GetString(5),
                            FilialId: reader.IsDBNull(6) ? null : reader.GetString(6),
                            Subtotal: reader.IsDBNull(7) ? 0m : reader.GetDecimal(7),
                            Desconto: reader.IsDBNull(8) ? 0m : reader.GetDecimal(8),
                            Acrescimo: reader.IsDBNull(9) ? 0m : reader.GetDecimal(9),
                            Total: reader.IsDBNull(10) ? 0m : reader.GetDecimal(10),
                            CanceladoEm: reader.IsDBNull(11) ? null : reader.GetString(11),
                            CaixaId: reader.IsDBNull(12) ? null : reader.GetString(12)
                        ));
                    }
                }
            }

            // Fetch all items
            var items = new List<RawSaleItem>();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT id, venda_id, produto_id, grade_id, qtd, preco_unitario, desconto, total FROM venda_item";
                using (var reader = await cmd.ExecuteReaderAsync(cancellationToken))
                {
                    while (await reader.ReadAsync(cancellationToken))
                    {
                        items.Add(new RawSaleItem(
                            Id: reader.GetString(0),
                            VendaId: reader.GetString(1),
                            ProdutoId: reader.GetString(2),
                            GradeId: reader.IsDBNull(3) ? null : reader.GetString(3),
                            Qtd: reader.IsDBNull(4) ? 0m : reader.GetDecimal(4),
                            PrecoUnitario: reader.IsDBNull(5) ? 0m : reader.GetDecimal(5),
                            Desconto: reader.IsDBNull(6) ? 0m : reader.GetDecimal(6),
                            Total: reader.IsDBNull(7) ? 0m : reader.GetDecimal(7)
                        ));
                    }
                }
            }

            // Fetch all payments
            var payments = new List<RawPayment>();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT id, venda_id, valor, forma_pagto, caixa_id FROM venda_pagto";
                using (var reader = await cmd.ExecuteReaderAsync(cancellationToken))
                {
                    while (await reader.ReadAsync(cancellationToken))
                    {
                        payments.Add(new RawPayment(
                            Id: reader.GetString(0),
                            VendaId: reader.GetString(1),
                            Valor: reader.IsDBNull(2) ? 0m : reader.GetDecimal(2),
                            FormaPagto: reader.GetString(3),
                            CaixaId: reader.IsDBNull(4) ? null : reader.GetString(4)
                        ));
                    }
                }
            }

            // Fetch all receivables
            var receivables = new List<RawReceivable>();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT id, venda_id, numero_parcela, vencimento, valor, valor_pago, status FROM receber";
                using (var reader = await cmd.ExecuteReaderAsync(cancellationToken))
                {
                    while (await reader.ReadAsync(cancellationToken))
                    {
                        receivables.Add(new RawReceivable(
                            Id: reader.GetString(0),
                            VendaId: reader.GetString(1),
                            NumeroParcela: reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
                            Vencimento: reader.GetString(3),
                            Valor: reader.IsDBNull(4) ? 0m : reader.GetDecimal(4),
                            ValorPago: reader.IsDBNull(5) ? 0m : reader.GetDecimal(5),
                            Status: reader.GetString(6)
                        ));
                    }
                }
            }

            // Group into RawSaleDataset
            foreach (var header in headers)
            {
                var saleItems = items.FindAll(x => x.VendaId == header.Id);
                var salePayments = payments.FindAll(x => x.VendaId == header.Id);
                var saleReceivables = receivables.FindAll(x => x.VendaId == header.Id);

                datasets.Add(new RawSaleDataset(header, saleItems, salePayments, saleReceivables));
            }
        }

        return datasets;
    }
}
