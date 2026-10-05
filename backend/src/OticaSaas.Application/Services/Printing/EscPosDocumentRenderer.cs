using System;
using System.IO;
using System.Text;
using System.Xml.Serialization;

namespace OticaSaas.Application.Services.Printing;

public sealed class EscPosDocumentRenderer : IDocumentRenderer
{
    public string RenderToHtml(string xmlContent, string format)
    {
        throw new NotImplementedException("Use HtmlDocumentRenderer directly or implement this method.");
    }

    public byte[] RenderToEscPos(string xmlContent, string format)
    {
        if (string.IsNullOrWhiteSpace(xmlContent))
            return Array.Empty<byte>();

        DocumentPrintDto dto;
        try
        {
            var serializer = new XmlSerializer(typeof(DocumentPrintDto));
            using var reader = new StringReader(xmlContent);
            dto = (DocumentPrintDto)serializer.Deserialize(reader)!;
        }
        catch
        {
            return Array.Empty<byte>();
        }

        int cols = format switch
        {
            "58mm" => 32,
            _ => 48
        };

        var sb = new StringBuilder();
        sb.Append('\x1b').Append('@');

        string centerAlign = "\x1b" + "a" + "\x01";
        string leftAlign = "\x1b" + "a" + "\x00";

        if (!string.IsNullOrWhiteSpace(dto.Disclaimer) || (dto.SimulacaoFiscal != null && dto.SimulacaoFiscal.IsSimulated))
        {
            sb.Append(centerAlign);
            sb.AppendLine("----------------------------------------".Substring(0, Math.Min(40, cols)));
            sb.AppendLine("      DOCUMENTO FISCAL SIMULADO");
            sb.AppendLine("          SEM VALIDADE FISCAL");
            sb.AppendLine("           AMBIENTE SIMULADO");
            sb.AppendLine("----------------------------------------".Substring(0, Math.Min(40, cols)));
        }

        sb.Append(centerAlign);
        sb.AppendLine(dto.Empresa.Nome);
        if (!string.IsNullOrWhiteSpace(dto.Empresa.Cnpj)) sb.AppendLine($"CNPJ: {dto.Empresa.Cnpj}");
        if (!string.IsNullOrWhiteSpace(dto.Empresa.Ie)) sb.AppendLine($"IE: {dto.Empresa.Ie}");
        if (!string.IsNullOrWhiteSpace(dto.Empresa.Endereco)) sb.AppendLine(WrapText(dto.Empresa.Endereco, cols));
        if (!string.IsNullOrWhiteSpace(dto.Empresa.Telefone)) sb.AppendLine($"Tel: {dto.Empresa.Telefone}");
        if (!string.IsNullOrWhiteSpace(dto.Empresa.WhatsApp)) sb.AppendLine($"Whats: {dto.Empresa.WhatsApp}");

        sb.Append(leftAlign);
        sb.AppendLine(new string('-', cols));

        sb.Append(centerAlign);
        sb.AppendLine($"*** {dto.TipoDocumento.ToUpper()} ***");
        if (dto.Documento.IsSecondVia)
        {
            sb.AppendLine("*** SEGUNDA VIA ***");
        }

        sb.Append(leftAlign);
        sb.AppendLine(new string('-', cols));

        sb.AppendLine("DADOS DO DOCUMENTO:");
        sb.AppendLine($"Num: {dto.Documento.NumeroDocumento}");
        sb.AppendLine($"Data: {dto.Documento.DataEmissao.LocalDateTime:dd/MM/yyyy HH:mm}");
        sb.AppendLine($"Filial: {dto.Documento.FilialNome}");
        if (!string.IsNullOrWhiteSpace(dto.Documento.CaixaNome)) sb.AppendLine($"Caixa: {dto.Documento.CaixaNome}");
        if (!string.IsNullOrWhiteSpace(dto.Documento.TerminalId)) sb.AppendLine($"Terminal: {dto.Documento.TerminalId}");
        sb.AppendLine($"Operador: {dto.Operador.Nome}");

        if (dto.Cliente != null && !string.IsNullOrWhiteSpace(dto.Cliente.Nome))
        {
            sb.AppendLine(new string('-', cols));
            sb.AppendLine("CLIENTE:");
            sb.AppendLine($"Nome: {dto.Cliente.Nome}");
            if (!string.IsNullOrWhiteSpace(dto.Cliente.Documento))
            {
                sb.AppendLine($"Doc: {dto.Cliente.Documento}");
            }
        }

        if (dto.SessaoCaixa != null)
        {
            sb.AppendLine(new string('-', cols));
            sb.AppendLine("DADOS DO CAIXA:");
            sb.AppendLine($"Status: {dto.SessaoCaixa.Status.ToUpper()}");
            sb.AppendLine($"Abertura: {dto.SessaoCaixa.OpenedAt.LocalDateTime:dd/MM/yyyy HH:mm}");
            if (dto.SessaoCaixa.ClosedAt.HasValue)
            {
                sb.AppendLine($"Fechamento: {dto.SessaoCaixa.ClosedAt.Value.LocalDateTime:dd/MM/yyyy HH:mm}");
            }
            sb.AppendLine(AlignLeftRight("Saldo Inicial:", dto.SessaoCaixa.OpeningAmount.ToString("C2"), cols));
            sb.AppendLine(AlignLeftRight("Entradas (Supr.):", dto.SessaoCaixa.DepositsTotal.ToString("C2"), cols));
            sb.AppendLine(AlignLeftRight("Saídas (Sangria):", dto.SessaoCaixa.WithdrawalsTotal.ToString("C2"), cols));
            sb.AppendLine(AlignLeftRight("Saldo Final:", dto.SessaoCaixa.ClosingAmount.ToString("C2"), cols));
        }

        if (dto.Itens != null && dto.Itens.Count > 0)
        {
            sb.AppendLine(new string('-', cols));
            sb.AppendLine("ITENS:");
            foreach (var item in dto.Itens)
            {
                string desc = WrapText(item.Descricao, cols);
                sb.AppendLine(desc);
                string lineVals = $"{item.Quantidade:N0} x {item.PrecoUnitario:C2}";
                string lineTotal = item.Total.ToString("C2");
                sb.AppendLine(AlignLeftRight("  " + lineVals, lineTotal, cols));
            }
        }

        if (dto.Totals.Total > 0 || (dto.Pagamentos != null && dto.Pagamentos.Count > 0))
        {
            sb.AppendLine(new string('-', cols));
            sb.AppendLine(AlignLeftRight("Subtotal:", dto.Totals.Subtotal.ToString("C2"), cols));
            if (dto.Totals.Desconto > 0)
            {
                sb.AppendLine(AlignLeftRight("Desconto:", $"-{dto.Totals.Desconto.ToString("C2")}", cols));
            }
            sb.AppendLine(AlignLeftRight("TOTAL GERAL:", dto.Totals.Total.ToString("C2"), cols));

            if (dto.Pagamentos != null && dto.Pagamentos.Count > 0)
            {
                sb.AppendLine(new string('-', cols));
                foreach (var p in dto.Pagamentos)
                {
                    sb.AppendLine(AlignLeftRight(p.Metodo.ToUpper() + ":", p.Valor.ToString("C2"), cols));
                }
            }

            if (dto.Totals.ValorPago > 0)
            {
                sb.AppendLine(AlignLeftRight("Valor Pago:", dto.Totals.ValorPago.ToString("C2"), cols));
                sb.AppendLine(AlignLeftRight("Troco:", dto.Totals.Troco.ToString("C2"), cols));
            }
        }

        if (dto.Contingencia != null)
        {
            sb.AppendLine(new string('-', cols));
            sb.Append(centerAlign);
            sb.AppendLine("EMITIDO EM CONTINGENCIA SIMULADA");
            sb.AppendLine(WrapText(dto.Contingencia.Wording, cols));
            sb.Append(leftAlign);
        }

        if (dto.SimulacaoFiscal != null && dto.SimulacaoFiscal.IsSimulated && !string.IsNullOrWhiteSpace(dto.SimulacaoFiscal.ChaveAcesso))
        {
            sb.AppendLine(new string('-', cols));
            sb.AppendLine("DADOS FISCAIS SIMULADOS:");
            sb.AppendLine(WrapText("Chave: " + dto.SimulacaoFiscal.ChaveAcesso, cols));
            sb.AppendLine($"Protocolo: {dto.SimulacaoFiscal.Protocolo}");
            sb.AppendLine($"Ambiente: {dto.SimulacaoFiscal.Environment}");
        }

        if (!string.IsNullOrWhiteSpace(dto.Footer))
        {
            sb.AppendLine(new string('-', cols));
            sb.Append(centerAlign);
            sb.AppendLine(WrapText(dto.Footer, cols));
            sb.Append(leftAlign);
        }

        sb.Append('\x1d').Append('V').Append('\x42').Append('\x00');

        return Encoding.ASCII.GetBytes(sb.ToString());
    }

    private string AlignLeftRight(string left, string right, int cols)
    {
        int spaces = cols - left.Length - right.Length;
        if (spaces <= 0)
        {
            return left + " " + right;
        }
        return left + new string(' ', spaces) + right;
    }

    private string WrapText(string text, int cols)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        var sb = new StringBuilder();
        int index = 0;
        while (index < text.Length)
        {
            if (index + cols >= text.Length)
            {
                sb.Append(text.Substring(index));
                break;
            }
            else
            {
                sb.AppendLine(text.Substring(index, cols));
                index += cols;
            }
        }
        return sb.ToString();
    }
}
