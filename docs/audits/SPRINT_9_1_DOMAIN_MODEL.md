# Modelo de Domínio — Sprint 9.1 (Observability & Hardening)

Este documento mapeia as alterações no modelo de dados necessárias para registrar métricas acumuladas e vinculações de CorrelationId.

---

## 1. Evolução de Entidades Existentes

### `AuditLog` / `AuditEvent`
* Adicionar coluna `CorrelationId` (Guid?) para permitir Distributed Tracing entre ações HTTP e alterações de banco de dados.

## 2. Novas Entidades de Telemetria

### `SystemMetricLog`
* `Id` (Guid)
* `MetricName` (string) // db.connections, queue.backlog, api.latency
* `Value` (double)
* `Timestamp` (DateTimeOffset)
* `TenantId` (Guid?)
