using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DataMigrations.Sales.Canonical;

public record CanonicalSaleAggregate(
    CanonicalSale Sale,
    List<CanonicalSaleItem> Items,
    List<CanonicalPayment> Payments,
    List<CanonicalReceivable> Receivables,
    List<CanonicalFiscalDocument> FiscalDocuments,
    List<CanonicalCommission> Commissions,
    List<CanonicalWorkOrderReference> WorkOrders,
    List<CanonicalPrescriptionReference> Prescriptions);

public record CanonicalSale(
    string SourceSystem,
    string SourceTable,
    string SourcePrimaryKey,
    string? LegacySaleNumber,
    string TenantCandidate,
    string BranchCandidate,
    string Status, // Draft, Open, Completed, Cancelled, Returned, PartiallyReturned, Unknown
    decimal SubtotalAmount,
    decimal DiscountAmount,
    decimal SurchargeAmount,
    decimal TotalAmount,
    string? Notes,
    DateTimeOffset? SoldAt,
    DateTimeOffset? CancelledAt,
    string? CancelReason,
    string? CustomerReference,
    string? SellerReference,
    string? CashSessionReference);

public record CanonicalSaleItem(
    string SourcePrimaryKey,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountAmount,
    decimal SurchargeAmount,
    decimal LineTotal,
    string SourceProductKey,
    string? SourceVariantKey,
    string? LegacySku,
    string? LegacyEan);

public record CanonicalPayment(
    string SourcePrimaryKey,
    decimal Amount,
    string PaymentMethod,
    DateTimeOffset PaidAt,
    string? CashSessionReference);

public record CanonicalReceivable(
    string SourcePrimaryKey,
    int InstallmentNumber,
    DateTimeOffset DueDate,
    DateTimeOffset? PaidAt,
    decimal PrincipalAmount,
    decimal PaidAmount,
    string Status);

public record CanonicalFiscalDocument(
    string SourceIdentity,
    string DocumentType,
    string DocumentNumber,
    string Series,
    string? AccessKey,
    DateTimeOffset IssuedAt,
    DateTimeOffset? CancelledAt,
    decimal Amount,
    string Status);

public record CanonicalCommission(
    string SourcePrimaryKey,
    string SellerReference,
    decimal Amount,
    string Status, // Calculated, Provisioned, Paid
    DateTimeOffset? PaidAt);

public record CanonicalWorkOrderReference(
    string SourcePrimaryKey,
    string Status);

public record CanonicalPrescriptionReference(
    string SourcePrimaryKey,
    string DoctorReference);
