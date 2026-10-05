using System;
using System.Collections.Generic;

namespace OticaSaas.Application.Services.Purchases
{
    public class ParsedNfe
    {
        public string AccessKey { get; set; } = string.Empty;
        public string InvoiceNumber { get; set; } = string.Empty;
        public string Series { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public DateTime IssueDate { get; set; }
        public DateTime? OperationDate { get; set; }
        public string IssuerCnpj { get; set; } = string.Empty;
        public string IssuerName { get; set; } = string.Empty;
        public string? IssuerStateRegistration { get; set; }
        public string? IssuerAddress { get; set; }
        public string RecipientCnpj { get; set; } = string.Empty;
        public string RecipientName { get; set; } = string.Empty;
        public string OperationNature { get; set; } = string.Empty;
        public string Purpose { get; set; } = string.Empty;

        public decimal TotalProducts { get; set; }
        public decimal FreightAmount { get; set; }
        public decimal InsuranceAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal OtherExpensesAmount { get; set; }
        public decimal TotalTaxes { get; set; }
        public decimal InvoiceTotal { get; set; }

        public string? AuthorizationCode { get; set; }
        public string? AuthorizationProtocol { get; set; }
        public DateTime? AuthorizationDate { get; set; }

        public string SignatureStatus { get; set; } = "PENDING";
        public string AuthorizationStatus { get; set; } = "PENDING";
        public string SchemaValidationStatus { get; set; } = "PENDING";

        public List<ParsedNfeItem> Items { get; set; } = new();
        public List<ParsedNfeEvent> Events { get; set; } = new();
    }

    public class ParsedNfeItem
    {
        public int ItemNumber { get; set; }
        public string SupplierProductCode { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Ncm { get; set; } = string.Empty;
        public string? Cest { get; set; }
        public string Cfop { get; set; } = string.Empty;
        public int Origin { get; set; }
        public string CommercialUnit { get; set; } = string.Empty;
        public decimal CommercialQuantity { get; set; }
        public decimal CommercialUnitValue { get; set; }
        public string TaxableUnit { get; set; } = string.Empty;
        public decimal TaxableQuantity { get; set; }
        public decimal TaxableUnitValue { get; set; }
        public string? Gtin { get; set; }
        public string? TaxableGtin { get; set; }
        public decimal ProductTotal { get; set; }
        public decimal Discount { get; set; }
        public decimal Freight { get; set; }
        public decimal Insurance { get; set; }
        public decimal OtherExpenses { get; set; }

        public List<ParsedNfeTax> Taxes { get; set; } = new();
    }

    public class ParsedNfeTax
    {
        public string TaxType { get; set; } = string.Empty;
        public string? Cst { get; set; }
        public string? Csosn { get; set; }
        public int TaxOrigin { get; set; }
        public decimal BaseAmount { get; set; }
        public decimal Rate { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal StBaseAmount { get; set; }
        public decimal StRate { get; set; }
        public decimal StAmount { get; set; }
        public string? AdditionalDataJson { get; set; }
    }

    public class ParsedNfeEvent
    {
        public string EventType { get; set; } = string.Empty;
        public int EventSequence { get; set; }
        public string EventCode { get; set; } = string.Empty;
        public string EventStatusCode { get; set; } = string.Empty;
        public string EventDescription { get; set; } = string.Empty;
        public string Protocol { get; set; } = string.Empty;
        public DateTime EventDate { get; set; }
    }
}
