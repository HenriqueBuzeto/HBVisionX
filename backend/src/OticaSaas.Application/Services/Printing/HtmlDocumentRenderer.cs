using System;
using System.IO;
using System.Text;
using System.Xml.Serialization;

namespace OticaSaas.Application.Services.Printing;

public sealed class HtmlDocumentRenderer : IDocumentRenderer
{
    public string RenderToHtml(string xmlContent, string format)
    {
        if (string.IsNullOrWhiteSpace(xmlContent))
            return string.Empty;

        DocumentPrintDto dto;
        try
        {
            var serializer = new XmlSerializer(typeof(DocumentPrintDto));
            using var reader = new StringReader(xmlContent);
            dto = (DocumentPrintDto)serializer.Deserialize(reader)!;
        }
        catch
        {
            return "<!-- XML Inválido -->";
        }

        var widthCss = format switch
        {
            "58mm" => "width: 58mm; max-width: 220px; font-size: 11px;",
            "a4" => "width: 210mm; max-width: 800px; font-size: 14px; border: 1px solid #ccc; padding: 40px;",
            _ => "width: 80mm; max-width: 300px; font-size: 12px;" // Default 80mm
        };
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html><html><head><meta charset='utf-8'/><style>");
        sb.AppendLine("body { font-family: 'Courier New', Courier, monospace; margin: 0; padding: 10px; color: #000; background-color: #fff; font-size: 11px; line-height: 1.2; }");
        sb.AppendLine($".container {{ {widthCss} margin: 0 auto; box-sizing: border-box; }}");
        sb.AppendLine(".center { text-align: center; }");
        sb.AppendLine(".bold { font-weight: bold; }");
        sb.AppendLine(".right { text-align: right; }");
        sb.AppendLine(".justify { display: flex; justify-content: space-between; }");
        sb.AppendLine(".disclaimer-alert { border: 1px dashed #000; padding: 6px; font-weight: bold; text-align: center; margin: 8px 0; font-size: 10px; }");
        sb.AppendLine(".separator { border-top: 1px dashed #000; margin: 6px 0; }");
        sb.AppendLine(".double-separator { border-top: 2px double #000; margin: 6px 0; }");
        sb.AppendLine("table { width: 100%; border-collapse: collapse; font-size: 11px; }");
        sb.AppendLine("th, td { text-align: left; padding: 2px 0; vertical-align: top; }");
        sb.AppendLine(".val-col { text-align: right; white-space: nowrap; }");
        sb.AppendLine("</style></head><body>");
        sb.AppendLine("<div class='container'>");

        // Company info header
        sb.AppendLine("<div class='center'>");
        sb.AppendLine($"  <div class='bold' style='font-size: 13px;'>{dto.Empresa.Nome.ToUpper()}</div>");
        if (!string.IsNullOrWhiteSpace(dto.Empresa.Cnpj)) sb.AppendLine($"  <div>CNPJ: {dto.Empresa.Cnpj}</div>");
        if (!string.IsNullOrWhiteSpace(dto.Empresa.Ie)) sb.AppendLine($"  <div>IE: {dto.Empresa.Ie}</div>");
        if (!string.IsNullOrWhiteSpace(dto.Empresa.Endereco)) sb.AppendLine($"  <div>{dto.Empresa.Endereco}</div>");
        if (!string.IsNullOrWhiteSpace(dto.Empresa.Telefone)) sb.AppendLine($"  <div>Fone: {dto.Empresa.Telefone}</div>");
        sb.AppendLine("</div>");

        sb.AppendLine("<div class='separator'></div>");

        // Document description title
        sb.AppendLine("<div class='center bold'>");
        if (dto.SimulacaoFiscal != null && !dto.SimulacaoFiscal.IsSimulated && dto.TipoDocumento.Contains("NFC-e"))
        {
            sb.AppendLine("  DOCUMENTO AUXILIAR DA NOTA FISCAL DE<br/>CONSUMIDOR ELETRÔNICA");
        }
        else
        {
            sb.AppendLine($"  *** {dto.TipoDocumento.ToUpper()} ***");
        }
        
        if (dto.Documento.IsSecondVia)
        {
            sb.AppendLine("  <br/>*** SEGUNDA VIA ***");
        }
        sb.AppendLine("</div>");

        // Environment warning if applicable
        if (!string.IsNullOrWhiteSpace(dto.Disclaimer))
        {
            sb.AppendLine($"<div class='disclaimer-alert'>{dto.Disclaimer}</div>");
        }
        else if (dto.SimulacaoFiscal != null)
        {
            if (dto.SimulacaoFiscal.IsSimulated)
            {
                sb.AppendLine("<div class='disclaimer-alert'>DOCUMENTO FISCAL SIMULADO - SEM VALIDADE FISCAL</div>");
            }
            else if (dto.SimulacaoFiscal.Environment == "homologation")
            {
                sb.AppendLine("<div class='disclaimer-alert'>EMITIDA EM AMBIENTE DE HOMOLOGAÇÃO - SEM VALIDADE FISCAL</div>");
            }
        }
        else
        {
            sb.AppendLine("<div class='disclaimer-alert'>DOCUMENTO AUXILIAR DE VENDA - SEM VALIDADE FISCAL</div>");
        }

        sb.AppendLine("<div class='separator'></div>");

        // Table headers for items
        if (dto.Itens != null && dto.Itens.Count > 0)
        {
            sb.AppendLine("<table>");
            sb.AppendLine("  <thead>");
            sb.AppendLine("    <tr style='border-bottom: 1px dashed #000;'>");
            sb.AppendLine("      <th style='width: 5%;'>#</th>");
            sb.AppendLine("      <th style='width: 15%;'>COD</th>");
            sb.AppendLine("      <th style='width: 40%;'>DESCRIÇÃO</th>");
            sb.AppendLine("      <th class='val-col' style='width: 10%;'>QTD</th>");
            sb.AppendLine("      <th style='width: 8%; text-align: center;'>UN</th>");
            sb.AppendLine("      <th class='val-col' style='width: 11%;'>VL UN R$</th>");
            sb.AppendLine("      <th class='val-col' style='width: 11%;'>VL TOT R$</th>");
            sb.AppendLine("    </tr>");
            sb.AppendLine("  </thead>");
            sb.AppendLine("  <tbody>");
            for (int i = 0; i < dto.Itens.Count; i++)
            {
                var item = dto.Itens[i];
                var itemNum = (i + 1).ToString("D3");
                sb.AppendLine("    <tr>");
                sb.AppendLine($"      <td>{itemNum}</td>");
                sb.AppendLine($"      <td>{item.Codigo}</td>");
                sb.AppendLine($"      <td>{item.Descricao.ToUpper()}</td>");
                sb.AppendLine($"      <td class='val-col'>{item.Quantidade:N0}</td>");
                sb.AppendLine($"      <td style='text-align: center;'>UN</td>");
                sb.AppendLine($"      <td class='val-col'>{item.PrecoUnitario:N2}</td>");
                sb.AppendLine($"      <td class='val-col'>{item.Total:N2}</td>");
                sb.AppendLine("    </tr>");
            }
            sb.AppendLine("  </tbody>");
            sb.AppendLine("</table>");
        }

        sb.AppendLine("<div class='separator'></div>");

        // Totals section formatted exactly like physical coupon
        sb.AppendLine($"<div class='justify'><span>Qtd. Total de Itens</span><span>{dto.Itens?.Count ?? 0}</span></div>");
        sb.AppendLine($"<div class='justify'><span>Valor Total R$</span><span>{dto.Totals.Subtotal:N2}</span></div>");
        if (dto.Totals.Desconto > 0)
        {
            sb.AppendLine($"<div class='justify'><span>Descontos R$</span><span>-{dto.Totals.Desconto:N2}</span></div>");
        }
        sb.AppendLine($"<div class='justify bold' style='font-size: 12px; margin: 4px 0;'><span>Valor a Pagar R$</span><span>{dto.Totals.Total:N2}</span></div>");

        // Form of payment details
        sb.AppendLine("<div class='separator'></div>");
        sb.AppendLine("<div class='bold' style='font-size: 10px;'>FORMA DE PAGAMENTO / VALOR PAGO</div>");
        if (dto.Pagamentos != null && dto.Pagamentos.Count > 0)
        {
            foreach (var p in dto.Pagamentos)
            {
                sb.AppendLine($"<div class='justify'><span>{p.Metodo}</span><span>{p.Valor:N2}</span></div>");
            }
        }
        else
        {
            sb.AppendLine($"<div class='justify'><span>Dinheiro</span><span>{dto.Totals.Total:N2}</span></div>");
        }

        if (dto.Totals.Troco > 0)
        {
            sb.AppendLine($"<div class='justify'><span>Troco R$</span><span>{dto.Totals.Troco:N2}</span></div>");
        }

        sb.AppendLine("<div class='separator'></div>");

        // Sefaz keys & details
        if (dto.SimulacaoFiscal != null && !string.IsNullOrWhiteSpace(dto.SimulacaoFiscal.ChaveAcesso))
        {
            var rawKey = dto.SimulacaoFiscal.ChaveAcesso.Replace(" ", "").Replace("-", "");
            var formattedKey = "";
            for (int i = 0; i < rawKey.Length; i += 4)
            {
                if (i + 4 <= rawKey.Length)
                    formattedKey += rawKey.Substring(i, 4) + " ";
                else
                    formattedKey += rawKey.Substring(i) + " ";
            }
            formattedKey = formattedKey.Trim();

            sb.AppendLine("<div class='center' style='font-size: 10px;'>");
            sb.AppendLine($"  Consulte pela Chave de Acesso em:<br/>");
            sb.AppendLine($"  <span class='bold'>http://app.sefaz.es.gov.br/ConsultaNFCe</span><br/>");
            sb.AppendLine($"  <span style='font-size: 9px; word-break: break-all;'>{formattedKey}</span>");
            sb.AppendLine("</div>");

            sb.AppendLine("<div class='separator'></div>");

            // NFC-e document details
            sb.AppendLine("<div class='center'>");
            sb.AppendLine($"  Nº {dto.Documento.NumeroDocumento?.PadLeft(9, '0')} Série {dto.Documento.TerminalId ?? "001"} Emissão {dto.Documento.DataEmissao.LocalDateTime:dd/MM/yyyy HH:mm:ss}");
            if (!string.IsNullOrEmpty(dto.SimulacaoFiscal.Protocolo))
            {
                sb.AppendLine($"  <br/>Protocolo de Autorização: {dto.SimulacaoFiscal.Protocolo}");
            }
            sb.AppendLine("</div>");

            sb.AppendLine("<div class='separator'></div>");

            // Client/Consumer Info
            sb.AppendLine("<div class='center bold'>");
            if (dto.Cliente != null && !string.IsNullOrWhiteSpace(dto.Cliente.Nome))
            {
                sb.AppendLine($"  CONSUMIDOR: {dto.Cliente.Nome.ToUpper()}");
                if (!string.IsNullOrWhiteSpace(dto.Cliente.Documento))
                {
                    sb.AppendLine($"  <br/>CPF/CNPJ: {dto.Cliente.Documento}");
                }
            }
            else
            {
                sb.AppendLine("  CONSUMIDOR NÃO IDENTIFICADO");
            }
            sb.AppendLine("</div>");

            // Dynamic QR Code Rendering
            sb.AppendLine("<div class='center' style='margin: 12px 0;'>");
            sb.AppendLine($"  <img src='https://api.qrserver.com/v1/create-qr-code/?size=130x130&data={rawKey}' style='width: 130px; height: 130px;' alt='QR Code NFC-e' />");
            sb.AppendLine("</div>");
        }
        else
        {
            // Non-fiscal coupon print details
            sb.AppendLine("<div class='center'>");
            sb.AppendLine($"  Documento de Venda Nº: #{dto.Documento.NumeroDocumento}");
            sb.AppendLine($"  Data Emissão: {dto.Documento.DataEmissao.LocalDateTime:dd/MM/yyyy HH:mm:ss}");
            sb.AppendLine($"  Operador: {dto.Operador.Nome}");
            sb.AppendLine("</div>");
        }

        if (!string.IsNullOrWhiteSpace(dto.Footer))
        {
            sb.AppendLine("<div class='separator'></div>");
            sb.AppendLine($"<div class='center'>{dto.Footer}</div>");
        }
        else
        {
            sb.AppendLine("<div class='separator'></div>");
            sb.AppendLine("<div class='center'>Obrigado pela preferência!</div>");
        }

        sb.AppendLine("</div></body></html>");
        return sb.ToString();
    }

    public byte[] RenderToEscPos(string xmlContent, string format)
    {
        throw new NotImplementedException("Use EscPosDocumentRenderer directly or implement this method.");
    }
}
