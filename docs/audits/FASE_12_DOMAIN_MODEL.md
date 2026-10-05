# Modelo de Domínio — FASE 12 (Ecossistema & APIs Públicas)

Este documento mapeia as entidades necessárias para emitir API Keys, registrar assinaturas de Webhooks e auditar despachos.

---

## 1. Novas Entidades

### `ApiKey`
* `Id` (Guid)
* `TenantId` (Guid)
* `Name` (string)
* `KeyHash` (string)
* `Scopes` (string) // e.g. "read:sales,write:sales"
* `IsActive` (bool)
* `CreatedAt` (DateTimeOffset)
* `ExpiresAt` (DateTimeOffset?)

### `WebhookSubscription`
* `Id` (Guid)
* `TenantId` (Guid)
* `TargetUrl` (string)
* `Secret` (string)
* `SubscribedEvents` (string) // comma separated: sale.created, etc
* `IsActive` (bool)

### `WebhookDeliveryLog`
* `Id` (Guid)
* `TenantId` (Guid)
* `WebhookSubscriptionId` (Guid)
* `EventName` (string)
* `PayloadJson` (string)
* `StatusCode` (int?)
* `IsSuccess` (bool)
* `AttemptCount` (int)
* `CreatedAt` (DateTimeOffset)
