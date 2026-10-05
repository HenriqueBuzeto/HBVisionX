# Modelo de Domínio — Sprint 4.1B (Customer Portal Autenticado)

Este documento descreve as extensões do modelo de domínio do OticaSaas para viabilizar as contas de cliente, garantias, dependentes e consentimentos.

---

## 1. Novas Entidades

### `CustomerPortalAccount`
* `Id` (Guid)
* `TenantId` (Guid)
* `CustomerId` (Guid)
* `Email` (string)
* `PasswordHash` (string)
* `IsActive` (bool)
* `LastLoginAt` (DateTimeOffset?)
* `EmailConfirmed` (bool)
* `PasswordResetToken` (string?)
* `PasswordResetExpiresAt` (DateTimeOffset?)
* `CreatedAt` (DateTimeOffset)

### `WarrantyCertificate`
* `Id` (Guid)
* `TenantId` (Guid)
* `CustomerId` (Guid)
* `SaleId` (Guid)
* `ProductId` (Guid)
* `WarrantyStartDate` (DateOnly)
* `WarrantyEndDate` (DateOnly)
* `Terms` (string)
* `Status` (string) // active, expired, claimed

### `CustomerDependent`
* `Id` (Guid)
* `TenantId` (Guid)
* `ResponsibleCustomerId` (Guid)
* `DependentCustomerId` (Guid)
* `Relationship` (string) // son, spouse, other

### `CustomerConsent`
* `Id` (Guid)
* `TenantId` (Guid)
* `CustomerId` (Guid)
* `ConsentType` (string) // marketing, whatsapp, email, sms, portal
* `AcceptedAt` (DateTimeOffset)
* `RevokedAt` (DateTimeOffset?)

---

## 2. DTOs de Cliente (Customer DTOs)

### `CustomerPortalAccountDto`
* `Email` (string)
* `IsActive` (bool)
* `EmailConfirmed` (bool)

### `WarrantyCertificateDto`
* `ProductName` (string)
* `WarrantyEndDate` (DateOnly)
* `Terms` (string)
* `Status` (string)
