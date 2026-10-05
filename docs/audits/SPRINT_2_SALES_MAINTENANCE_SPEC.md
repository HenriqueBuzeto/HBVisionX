# Sprint 2.0 - Sales Maintenance Specification

This specification describes the Sales Maintenance dashboard operations, cancelation business rules, and financial/stock database reversals.

---

## 1. Sales Maintenance Dashboard

The Sales Maintenance module provides operators with the ability to monitor, audit, and re-print completed documents.

### Key Actions
1. **Sales History Grid**: Search and filter by Sale ID, Date Range, Client, Branch, Operational Status, and Fiscal Status.
2. **Details View**: Render complete sale metadata including items, applied discounts, customer details, payment methods, and history.
3. **Fiscal Tab**: View simulated XML contents, transmission protocols, response logs, and transmission attempts.
4. **Re-Print Hub**: Trigger HTML previews or thermal commands (`58mm`, `80mm`) for sales receipts, contingent vouchers, or cancelation receipts.

---

## 2. Cancelation Business Rules

Cancelation of authorized documents follows simulated fiscal timeframes:

- **Cancelation Window**: Allowed within **30 minutes** after authorization (simulated). Uses UTC comparison logic (`DateTimeOffset.UtcNow`).
- **Block Out of Timeframe**: If request occurs > 30 minutes, the simple cancelation button is blocked. The UI prompts:
  > **Cancelamento Indisponível (Fora do Prazo de 30 Min)**
  > De acordo com as diretrizes fiscais simuladas da sua UF, este documento não pode ser cancelado diretamente. Por favor, proceda com o fluxo de Devolução de Mercadoria.
- **Contingency Block**: A document with status `contingency_pending` cannot be canceled until it is successfully authorized or rejected.
- **Scope Restriction**: **Partial cancelation is OUT OF SCOPE** for Sprint 2.1. The implementation will support only total cancelation. Partial cancelations are deferred to future Sprint 2.2.

---

## 3. Non-Destructive Reversals & Paid Receivables Rules

When a sale is canceled, the system executes an incremental, non-destructive rollback across modules:

```mermaid
graph TD
    Sale[Canceled Sale] -->|Audit Event| Audit[Write AuditEvent]
    Sale -->|Stock Update| Stock[Insert StockMovement Reverse]
    Sale -->|Cash Update| Cash[Insert CashMovement Out / Reversal]
    Sale -->|Financial Update| Receivables[Cancel / Close generated Receivables]
```

### 3.1 Strict Paid Receivables Rule
If a sale has generated receivables that have already been paid (wholly or partially):
1. The system **MUST NOT** allow automatic sale cancelation without validating existing payments first.
2. If any receivable payment is linked, a controlled financial reversal of the payment must be executed first (using `ReceivablePaymentAllocation` to restore original amounts and creating corresponding refund cash movements).
3. If the payment was made via cash/Pix/card, the system must generate a compensating negative cash movement.
4. If a payment cannot be automatically estornado (e.g., card gateways or closed cashier session limitations), the cancelation is **blocked**, and the operator is directed to the financial maintenance dashboard to manually resolve payments first.

### 3.2 Database Integrity
- The sale record is **never** deleted. Its status is updated to `cancelled_simulated`.
- A database transaction is started to commit all downstream updates atomically.

### 3.3 Inventory Rollback
- The system inserts a compensating record in `StockMovement` (type `"in"`, reason `"Canceled Sale [SaleId]"`) to restore the quantities. It does not update stock values directly without history logs.

### 3.4 Cashier Rollback
- If the sale was paid in cash, the system checks for an open cash session. It inserts a `CashMovement` (type `"out"`, amount `-PaidAmount`, description `"Estorno Venda Cancelada [SaleId]"`) to balance the drawer.

### 3.5 Auditing
- Every cancelation creates an `AuditEvent` recording the Tenant, User, Branch, Terminal, Cancellation Reason, Date, and Correlation ID.
