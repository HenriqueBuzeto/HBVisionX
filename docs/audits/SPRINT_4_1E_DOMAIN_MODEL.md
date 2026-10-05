# Modelo de Domínio — Sprint 4.1E (Communication Dashboard & DLQ)

Este documento mapeia as alterações e adições na modelagem de domínio para dar suporte à Dead Letter Queue (DLQ) e logs operacionais.

---

## 1. Evolução de Entidades Existentes

### `CommunicationMessage`
* Adicionar novos status ao enum/restrição de status: `dead_letter`.
* Adicionar campo `MovedToDlqAt` (DateTimeOffset?) e `DlqReason` (string?).

## 2. Novas Entidades / Tabelas de Auditoria

### `ProviderHealthStatus`
* `Id` (Guid)
* `ProviderName` (string)
* `IsAvailable` (bool)
* `LatencyMs` (long)
* `LastCheckedAt` (DateTimeOffset)
* `ErrorMessage` (string?)
