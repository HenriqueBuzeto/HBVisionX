# Sprint 2.0 - Contingency Queue & Data Schema Specification

This document specifies the database tables, schemas, and background worker queues required to handle simulated offline contingency scenarios in ÓticaSaaS.

---

## 1. Database Schema Definitions

We will create two new tables (`fiscal_documents` and `fiscal_transmission_logs`) and configure the contingency queue tracking directly inside `fiscal_documents`.

### 1.1 `fiscal_documents` Table

| Column Name | Type | Constraints | Description |
| :--- | :--- | :--- | :--- |
| `id` | UUID | PRIMARY KEY | Unique identifier. |
| `tenant_id` | UUID | NOT NULL | Tenant isolation key. |
| `branch_id` | UUID | NOT NULL | Branch isolation key. |
| `sale_id` | UUID | NOT NULL, FK | Reference to the core sale. |
| `fiscal_model` | VARCHAR | NOT NULL | Options: `nfce_simulated`, `non_fiscal`. |
| `environment` | VARCHAR | NOT NULL | Set to `simulated` during this phase. |
| `status` | VARCHAR | NOT NULL | `draft`, `generated_simulated`, `authorized_simulated`, `contingency_pending`, `rejected_simulated`, `cancelled_simulated`. |
| `access_key` | VARCHAR | NULL | Mock access key (e.g. `SIMUL-352606...`). |
| `number` | INT | NOT NULL | Incremental document number. |
| `series` | INT | NOT NULL | Document series number (e.g., 1). |
| `xml_content` | TEXT | NULL | XML structural string. |
| `danfe_content` | BYTEA | NULL | PDF print stream. |
| `provider_name` | VARCHAR | NOT NULL | `"MockFiscalProvider"`. |
| `transmission_attempts` | INT | NOT NULL DEFAULT 0 | Count of attempts. |
| `max_retries` | INT | NOT NULL DEFAULT 5 | Maximum allowed background retries before marking as failed. |
| `last_transmission_attempt_at` | TIMESTAMPTZ | NULL | Timestamp of last attempt. |
| `next_retry_at` | TIMESTAMPTZ | NULL | Schedule for next retry. |
| `last_error` | TEXT | NULL | Text content of the last failure. |
| `authorized_at` | TIMESTAMPTZ | NULL | Time of authorization. |
| `cancelled_at` | TIMESTAMPTZ | NULL | Time of cancelation. |
| `cancellation_reason` | VARCHAR | NULL | Text reason. |
| `terminal_id` | UUID | NULL | Terminal originating the sale. |
| `correlation_id` | UUID | NULL | Trace logging ID. |
| `idempotency_key` | VARCHAR | NULL | Unique key. |
| `created_at` | TIMESTAMPTZ | NOT NULL | Record creation time. |
| `updated_at` | TIMESTAMPTZ | NOT NULL | Record last update. |

---

### 1.2 `fiscal_transmission_logs` Table

Records every transmission attempt for diagnostic audits:

- `id` (UUID, PK)
- `fiscal_document_id` (UUID, FK)
- `tenant_id` (UUID, NOT NULL)
- `branch_id` (UUID, NOT NULL)
- `attempt_number` (INT)
- `status_before` (VARCHAR)
- `status_after` (VARCHAR)
- `request_payload` (TEXT)
- `response_payload` (TEXT)
- `error_message` (TEXT, NULL)
- `duration_ms` (INT)
- `provider_name` (VARCHAR)
- `created_at` (TIMESTAMPTZ)
- `correlation_id` (UUID)

---

## 2. Background Queue Worker: `SimulatedContingencyWorker`

A hosted background service (`BackgroundService`) runs periodically in the API process to retransmit failed/offline documents:

1. **Scheduling**: Triggers every **5 minutes** (configurable).
2. **Target Selection**: Queries up to 50 items where `status = 'contingency_pending'` AND `next_retry_at <= DateTimeOffset.UtcNow` AND `transmission_attempts < max_retries` ordered by `created_at` ascending.
3. **Execution Pipeline**:
   - Opens a database transaction.
   - Applies row-level lock using PostgreSQL `FOR UPDATE SKIP LOCKED` (e.g. `SELECT * FROM fiscal_documents ... FOR UPDATE SKIP LOCKED` via EF Core `.FromSqlRaw`). This prevents two concurrent workers or threads from attempting to retransmit the same document.
   - Calls `IFiscalProvider.TransmitAsync(doc.Id)`.
   - Increments `transmission_attempts`.
   - If transmission succeeds:
     - Updates status to `authorized_simulated`.
     - Fills `authorized_at`.
   - If transmission fails (simulated instability continues):
     - Calculates exponential backoff: `next_retry_at = UtcNow + (5 minutes * attempts)`.
     - Logs error message in `last_error` and inserts a log in `fiscal_transmission_logs`.
   - Saves updates and commits database transaction.

---

## 3. Idempotency and Duplication Protections

To guarantee that no document is processed or authorized twice during concurrency or network retries:
1. **Database Lock**: The worker uses `FOR UPDATE SKIP LOCKED` row locking on `fiscal_documents` when processing a document.
2. **Idempotency Key Check**: The worker validates the unique `idempotency_key` header or database constraint to reject simultaneous requests.
3. **Status Lock**: If the document status is already `authorized_simulated`, the transaction immediately skips processing.
