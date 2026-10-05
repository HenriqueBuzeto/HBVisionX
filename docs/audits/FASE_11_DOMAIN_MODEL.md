# Modelo de Domínio — FASE 11 (Billing & Expansão Comercial)

Este documento mapeia o modelo de entidades necessário para o faturamento multi-tenant, controle de comissionamento de representantes e add-ons.

---

## 1. Novas Entidades

### `SubscriptionPlan`
* `Id` (Guid)
* `Name` (string)
* `Price` (decimal)
* `Interval` (string) // monthly, yearly
* `BranchLimit` (int)

### `SubscriptionAddOn`
* `Id` (Guid)
* `Name` (string)
* `Price` (decimal)
* `FeatureKey` (string)

### `TenantSubscription`
* `Id` (Guid)
* `TenantId` (Guid)
* `SubscriptionPlanId` (Guid)
* `Status` (string) // active, past_due, suspended, canceled
* `PeriodStart` (DateTimeOffset)
* `PeriodEnd` (DateTimeOffset)
* `LastBilledAt` (DateTimeOffset?)

### `SubscriptionInvoice`
* `Id` (Guid)
* `TenantId` (Guid)
* `Amount` (decimal)
* `Status` (string) // paid, open, voided, uncollectible
* `DueDate` (DateTimeOffset)
* `PaidAt` (DateTimeOffset?)

### `PartnerRepresentative`
* `Id` (Guid)
* `Name` (string)
* `CommissionRate` (double) // e.g. 10.0 for 10%

### `RepresentativeCommissionLog`
* `Id` (Guid)
* `PartnerRepresentativeId` (Guid)
* `SubscriptionInvoiceId` (Guid)
* `CommissionAmount` (decimal)
* `PaidAt` (DateTimeOffset?)
