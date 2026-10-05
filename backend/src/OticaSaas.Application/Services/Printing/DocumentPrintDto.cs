using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace OticaSaas.Application.Services.Printing;

[XmlRoot("DocumentoImpressao")]
public class DocumentPrintDto
{
    [XmlElement("TipoDocumento")]
    public string TipoDocumento { get; set; } = string.Empty;

    [XmlElement("Disclaimer")]
    public string Disclaimer { get; set; } = string.Empty;

    [XmlElement("Empresa")]
    public PrintCompanyDto Empresa { get; set; } = new();

    [XmlElement("Documento")]
    public PrintDocumentHeaderDto Documento { get; set; } = new();

    [XmlElement("Cliente")]
    public PrintCustomerDto? Cliente { get; set; }

    [XmlElement("Operador")]
    public PrintOperatorDto Operador { get; set; } = new();

    [XmlElement("SessaoCaixa")]
    public PrintCashSessionDto? SessaoCaixa { get; set; }

    [XmlElement("SimulacaoFiscal")]
    public PrintFiscalSimulationDto? SimulacaoFiscal { get; set; }

    [XmlElement("Contingencia")]
    public PrintContingencyDto? Contingencia { get; set; }

    [XmlArray("Itens")]
    [XmlArrayItem("Item")]
    public List<PrintItemDto> Itens { get; set; } = new();

    [XmlArray("Pagamentos")]
    [XmlArrayItem("Pagamento")]
    public List<PrintPaymentDto> Pagamentos { get; set; } = new();

    [XmlElement("Totals")]
    public PrintTotalsDto Totals { get; set; } = new();

    [XmlElement("Footer")]
    public string Footer { get; set; } = string.Empty;
}

public class PrintCompanyDto
{
    public string Nome { get; set; } = string.Empty;
    public string Cnpj { get; set; } = string.Empty;
    public string Ie { get; set; } = string.Empty;
    public string Endereco { get; set; } = string.Empty;
    public string Telefone { get; set; } = string.Empty;
    public string WhatsApp { get; set; } = string.Empty;
}

public class PrintDocumentHeaderDto
{
    public string NumeroDocumento { get; set; } = string.Empty;
    public DateTimeOffset DataEmissao { get; set; }
    public bool IsSecondVia { get; set; }
    public string FilialNome { get; set; } = string.Empty;
    public string CaixaNome { get; set; } = string.Empty;
    public string TerminalId { get; set; } = string.Empty;
}

public class PrintCustomerDto
{
    public string Nome { get; set; } = string.Empty;
    public string Documento { get; set; } = string.Empty; // CPF ou CNPJ
}

public class PrintOperatorDto
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
}

public class PrintCashSessionDto
{
    public Guid SessionId { get; set; }
    public DateTimeOffset OpenedAt { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public decimal OpeningAmount { get; set; }
    public decimal ClosingAmount { get; set; }
    public decimal WithdrawalsTotal { get; set; }
    public decimal DepositsTotal { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class PrintFiscalSimulationDto
{
    public bool IsSimulated { get; set; }
    public string ChaveAcesso { get; set; } = string.Empty;
    public string Protocolo { get; set; } = string.Empty;
    public string Environment { get; set; } = string.Empty;
}

public class PrintContingencyDto
{
    public Guid DocumentId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Wording { get; set; } = string.Empty;
}

public class PrintItemDto
{
    public string Codigo { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public decimal Quantidade { get; set; }
    public decimal PrecoUnitario { get; set; }
    public decimal Total { get; set; }
}

public class PrintPaymentDto
{
    public string Metodo { get; set; } = string.Empty;
    public decimal Valor { get; set; }
}

public class PrintTotalsDto
{
    public decimal Subtotal { get; set; }
    public decimal Desconto { get; set; }
    public decimal Total { get; set; }
    public decimal ValorPago { get; set; }
    public decimal Troco { get; set; }
}
