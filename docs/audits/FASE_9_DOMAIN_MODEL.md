# Modelo de Domínio — FASE 9 (Hardening & Pilot)

Este documento descreve as extensões de modelo para suportar feature flags de piloto, status de resiliência e logs de simulações de caos.

---

## 1. Novas Entidades

### `PilotFeatureFlag`
* `Id` (Guid)
* `TenantId` (Guid)
* `FeatureKey` (string) // e.g. beta.dashboard, beta.billing
* `IsEnabled` (bool)
* `ActivatedAt` (DateTimeOffset)

### `ChaosSimulationLog`
* `Id` (Guid)
* `SimulatedComponent` (string) // db, redis, sms_provider
* `Status` (string) // triggered, recovered, failed
* `DurationMs` (long)
* `CreatedAt` (DateTimeOffset)
