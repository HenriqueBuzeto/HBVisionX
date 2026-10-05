# Modelo de Domínio — Sprints 4.1F, 4.1G & 4.1H

Este documento mapeia as adições ao modelo de dados necessárias para analíticos de links, controle de aprovação e suporte a testes A/B.

---

## 1. Novas Entidades

### `LinkTracking`
* `Id` (Guid)
* `TenantId` (Guid)
* `CommunicationMessageId` (Guid)
* `OriginalUrl` (string)
* `TrackingToken` (string) // unique token for redirection
* `ClickCount` (int)
* `FirstClickedAt` (DateTimeOffset?)
* `LastClickedAt` (DateTimeOffset?)

### `MessageAnalytics`
* `Id` (Guid)
* `TenantId` (Guid)
* `Channel` (string)
* `OpenedCount` (int)
* `ClickedCount` (int)
* `DeliveredCount` (int)
* `ConversionCount` (int)
* `EventType` (string)
* `RecordedDate` (DateOnly)

### `CampaignApproval`
* `Id` (Guid)
* `TenantId` (Guid)
* `CampaignName` (string)
* `CreatedBy` (Guid)
* `ApprovedBy` (Guid?)
* `ApprovedAt` (DateTimeOffset?)
* `Status` (string) // pending, approved, rejected
* `RejectionReason` (string?)

## 2. Evolução de Entidades Existentes

### `CommunicationTemplate`
* Adicionar `Version` (int) e `IsApproved` (bool).
* Adicionar `Variant` (string) // A or B
* Adicionar `ABTestActive` (bool)
* Adicionar `TrafficSplitRatio` (double) // e.g. 0.50
