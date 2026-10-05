# Modelo de Domínio — Sprint 4.1C (Comunicação Omnichannel)

Este documento define as entidades e modelos necessários para armazenar templates de comunicação, filas de envio e preferências.

---

## 1. Novas Entidades

### `CommunicationTemplate`
* `Id` (Guid)
* `TenantId` (Guid)
* `Name` (string)
* `Channel` (string) // whatsapp, email, sms
* `EventType` (string) // workorder.ready_for_delivery, customer.birthday, etc.
* `Subject` (string?)
* `Body` (string)
* `VariablesJson` (string)
* `IsActive` (bool)
* `CreatedAt` (DateTimeOffset)

### `CommunicationMessage`
* `Id` (Guid)
* `TenantId` (Guid)
* `CustomerId` (Guid)
* `Channel` (string) // whatsapp, email, sms
* `Recipient` (string)
* `EventType` (string)
* `Status` (string) // pending, scheduled, processing, sent, delivered, failed, cancelled
* `ProviderMessageId` (string?)
* `ScheduledAt` (DateTimeOffset?)
* `SentAt` (DateTimeOffset?)
* `DeliveredAt` (DateTimeOffset?)
* `FailedAt` (DateTimeOffset?)
* `ErrorMessage` (string?)
* `Retries` (int)
* `PayloadJson` (string)
* `CreatedAt` (DateTimeOffset)

### `CommunicationPreference`
* `Id` (Guid)
* `TenantId` (Guid)
* `CustomerId` (Guid)
* `AllowWhatsapp` (bool)
* `AllowEmail` (bool)
* `AllowSms` (bool)
* `AllowPush` (bool)
* `QuietHoursStart` (TimeOnly) // default 21:00
* `QuietHoursEnd` (TimeOnly) // default 08:00
