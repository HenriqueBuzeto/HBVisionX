# Sprint 2.0 - QA Test Plan: Simulated Fiscal PDV

This test plan defines the testing strategy, test cases, and validation criteria for the **Simulated Fiscal PDV** module.

---

## 1. Test Strategy & Scope

The testing matrix verifies UI behaviors, backend provider states, background queue retries, and data consistency under simulated conditions.

---

## 2. Test Cases Matrix

### 2.1 Mock Provider States

| Test ID | Scenario | Expected Behavior |
| :--- | :--- | :--- |
| `TC-MP-001` | Config: `AlwaysAuthorize` | Document authorized in < 2 seconds. Status updated to `authorized_simulated` with mock key and protocol. |
| `TC-MP-002` | Config: `AlwaysReject` | Document rejected with tax error payload (e.g. Code 539). Status is `rejected_simulated`. |
| `TC-MP-003` | Config: `ForceContingency` | API transmission times out or fails. Document marked as `contingency_pending`. |

---

### 2.2 30-Second Transmission UI/UX

| Test ID | Scenario | Expected Behavior |
| :--- | :--- | :--- |
| `TC-UI-001` | Progress Milestone Timeline | Visual showbox modal opens immediately on finish sale. Showbox remains open for exactly 30s. Visual steps check off sequentially. |
| `TC-UI-002` | API Response Non-Blocking Check | Verify that the backend sale transaction commits immediately. The browser connection does not hang during the 30s visual timer. |
| `TC-UI-003` | Instability Contingency Transition | If provider simulates timeout, at 30s the modal displays a contingency warning and redirects the user to the checkout dashboard. |

---

### 2.3 Contingency Worker Queue

| Test ID | Scenario | Expected Behavior |
| :--- | :--- | :--- |
| `TC-WQ-001` | Worker Retry Execution | Worker runs. Picks up `contingency_pending` documents. Retransmits them. On success, updates status to `authorized_simulated`. |
| `TC-WQ-002` | Exponential Backoff Check | If retry fails, `transmission_attempts` increases and `next_retry_at` is pushed out proportionally. |
| `TC-WQ-003` | Idempotency Verification | Simulating two worker threads fetching the same document must result in only one execution due to row locks. |

---

### 2.4 Sales Maintenance & Reversals

| Test ID | Scenario | Expected Behavior |
| :--- | :--- | :--- |
| `TC-SM-001` | Print Template Output | Review cupom print commands. Verify disclaimer `"DOCUMENTO FISCAL SIMULADO - SEM VALIDADE FISCAL"` is printed clearly. |
| `TC-SM-002` | Cancelation within 30 minutes | Sale status becomes `cancelled_simulated`. Inventory, cash movements, and receivables are reverted. AuditEvent is generated. |
| `TC-SM-003` | Cancelation out of timeframe | Cancelation request > 30 minutes is rejected by the system. UI blocks action. |
