# Modelo de Domínio — Sprint 9.2 (Security Hardening)

Este documento mapeia as alterações no modelo de dados necessárias para auditorias de segurança, lockout de contas e tokens correlacionados a dispositivos.

---

## 1. Evolução de Entidades Existentes

### `User` / `CustomerPortalAccount`
* Adicionar colunas:
  * `FailedLoginAttempts` (int)
  * `LockoutEnd` (DateTimeOffset?)

### `CustomerPortalRefreshToken`
* Adicionar colunas:
  * `DeviceFingerprint` (string?)
  * `IpAddress` (string?)

## 2. Novas Entidades de Segurança

### `SecurityAuditEvent`
* `Id` (Guid)
* `TenantId` (Guid?)
* `EventName` (string) // brute_force_attempt, account_locked, session_anomaly
* `IpAddress` (string)
* `UserAgent` (string)
* `Details` (string?)
* `CreatedAt` (DateTimeOffset)
