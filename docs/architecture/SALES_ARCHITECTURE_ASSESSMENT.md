# Sales Module Architecture Assessment

**Module:** Sales  
**Date:** 2026-06-01  
**Purpose:** Pre-refactoring analysis for Sprint 8  
**Current Architecture Score:** 2/10  
**Criticality:** HIGH - Impacts cash, stock, fiscal, finance, CRM, commissions, dashboard

---

## Executive Summary

The Sales module is the most critical module in the ERP, with tight integration to multiple other systems. It currently has significant architectural debt with direct DbContext access, inline business logic, and missing Command/Query pattern implementation.

**Key Findings:**
- ❌ Direct DbContext access in controller (all methods)
- ❌ Inline business logic in controller (sale creation, item calculation, payment, completion with stock deduction)
- ❌ Manual tenant filtering via TenantUserResolver
- ❌ No soft delete filtering in sales queries
- ❌ No Command/Query pattern
- ❌ No Validators
- ❌ No Repository layer
- ❌ No Handler layer
- ❌ DTOs in API Layer (inline records in controller)
- ⚠️ SaleCompletionService contains critical business logic (stock deduction, idempotency, cash movements, commission, CRM triggers)
- ⚠️ Direct DbContext access in SaleCompletionService for stock deduction (FOR UPDATE locks)
- ⚠️ Integration with CommissionService for automatic commission calculation
- ⚠️ Integration with CrmService for CRM automation triggers
- ⚠️ Integration with DiscountResolverService for discount validation
- ⚠️ Integration with AuditLogService for audit logging
- ⚠️ Cash session validation for blocking sales when cash is closed
- ⚠️ Idempotency key validation to prevent duplicate completions
- ⚠️ Stock balance creation and deduction logic in controller (lines 352-408)
- ⚠️ Stock balance creation and deduction logic in SaleCompletionService (lines 248-306)

---

## Module Overview

### Current Architecture Score: 2/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ❌ | Direct DbContext access, inline business logic, stock deduction |
| DTOs | ❌ | Inline records in controller (incorrect location) |
| Commands | ❌ | Not implemented |
| Queries | ❌ | Not implemented |
| Handlers | ❌ | Not implemented |
| Validators | ❌ | Not implemented |
| Repository | ❌ | Not implemented |
| DbContext Direct Access | ❌ | Controller and SaleCompletionService access AppDbContext directly |
| Tenant Filter | ❌ | Manual filtering via TenantUserResolver |
| Branch Filter | ⚠️ | Implemented in queries but without repository pattern |
| Soft Delete | ❌ | Missing in sales queries (security risk) |
| Cash Session Validation | ⚠️ | Inline in controller and SaleCompletionService |
| Idempotency | ⚠️ | Implemented in SaleCompletionService (critical logic) |
| Stock Deduction | ⚠️ | Inline in controller and SaleCompletionService (critical logic) |
| Commission Integration | ⚠️ | SaleCompletionService triggers CommissionService |
| CRM Integration | ⚠️ | SaleCompletionService triggers CrmService |
| Discount Validation | ⚠️ | SaleCompletionService validates discounts via DiscountResolverService |
| Audit Logging | ⚠️ | SaleCompletionService logs to AuditLogService |

---

## Controller Analysis

### File: `SalesController.cs`
**Location:** `backend/src/OticaSaas.Api/Controllers/SalesController.cs`  
**Size:** 447 lines  
**Constructor:** Injects AppDbContext directly (violation)

### Endpoints

| Method | Route | Purpose | DbContext Access | Business Logic |
|--------|-------|---------|------------------|----------------|
| GET | `/sales` | List sales (paginated) | ✅ Direct | Filter logic inline |
| GET | `/sales/{id}` | Get sale by ID | ✅ Direct | None |
| POST | `/sales/draft` | Create draft sale | ✅ Direct | Sale creation inline |
| GET | `/sales/{id}/items` | Get sale items | ✅ Direct | None |
| POST | `/sales/{id}/items` | Add item to sale | ✅ Direct | Item calculation, total update inline |
| POST | `/sales/{id}/payments` | Add payment to sale | ✅ Direct | Payment creation inline |
| POST | `/sales/{id}/complete` | Complete sale | ✅ Direct | **CRITICAL:** Stock deduction inline, cash validation inline |

### Methods Accessing DbContext

All 7 methods access `AppDbContext` directly:

1. **List (GET /sales)** - Lines 24-87
   - Direct query: `_dbContext.Sales.AsNoTracking()`
   - Manual tenant filtering: `s.Branch.TenantId == tenantId`
   - Inline filter logic (status, branchId, customerId, startDate, endDate)
   - **SECURITY RISK:** No soft delete filter (`s.DeletedAt == null`)

2. **Get (GET /sales/{id})** - Lines 89-110
   - Direct query: `_dbContext.Sales.AsNoTracking()`
   - Manual tenant filtering: `s.Branch.TenantId == tenantId`
   - **SECURITY RISK:** No soft delete filter (`s.DeletedAt == null`)

3. **CreateDraft (POST /sales/draft)** - Lines 112-149
   - Direct add: `_dbContext.Sales.Add(sale)`
   - Direct save: `await _dbContext.SaveChangesAsync()`
   - **Business Logic Inline:** Sale creation with all fields

4. **GetItems (GET /sales/{id}/items)** - Lines 151-172
   - Direct query: `_dbContext.Sales.AsNoTracking()`
   - Direct query: `_dbContext.SaleItems.AsNoTracking()`
   - **SECURITY RISK:** No soft delete filter

5. **AddItem (POST /sales/{id}/items)** - Lines 174-239
   - Direct query: `_dbContext.Sales.FirstOrDefaultAsync()`
   - Direct query: `_dbContext.Products.AsNoTracking()`
   - Direct add: `_dbContext.SaleItems.Add(saleItem)`
   - Direct save: `await _dbContext.SaveChangesAsync()`
   - **Business Logic Inline:** Item calculation, discount calculation, total update

6. **AddPayment (POST /sales/{id}/payments)** - Lines 241-285
   - Direct query: `_dbContext.Sales.FirstOrDefaultAsync()`
   - Direct add: `_dbContext.SalePayments.Add(payment)`
   - Direct save: `await _dbContext.SaveChangesAsync()`
   - **Business Logic Inline:** Payment creation

7. **Complete (POST /sales/{id}/complete)** - Lines 287-413
   - Direct query: `_dbContext.Sales.Include(s => s.Items).FirstOrDefaultAsync()`
   - Direct query: `_dbContext.CashSessions.FirstOrDefaultAsync()`
   - Direct query: `_dbContext.SalePayments.Where().ToListAsync()`
   - Direct query: `_dbContext.StockBalances.FirstOrDefaultAsync()`
   - Direct add: `_dbContext.StockBalances.Add(stockBalance)`
   - Direct add: `_dbContext.StockMovements.Add(movement)`
   - Direct save: `await _dbContext.SaveChangesAsync()`
   - **CRITICAL BUSINESS LOGIC INLINE:**
     - Cash session validation (lines 312-322)
     - Item validation (lines 324-328)
     - Payment validation (lines 330-344)
     - **Stock balance creation if not exists (lines 357-380)**
     - **Stock deduction (lines 382-406)**
     - Sale number generation (line 350)
     - Status update (lines 347-349)

---

## Business Logic in Controller

### Sale Creation Logic

**Location:** Lines 123-146 (CreateDraft)

```csharp
var sale = new Sale
{
    Id = Guid.NewGuid(),
    TenantId = tenantId,
    BranchId = request.BranchId,
    CustomerId = request.CustomerId,
    DoctorId = request.DoctorId,
    SellerUserId = Guid.Parse(userId),
    SellerProfileId = request.SellerProfileId,
    CashSessionId = request.CashSessionId,
    SaleNumber = null,
    Type = "sale",
    Status = "draft",
    SubtotalAmount = 0,
    DiscountAmount = 0,
    TotalAmount = 0,
    Notes = request.Notes,
    SoldAt = null,
    CreatedAt = DateTimeOffset.UtcNow,
    UpdatedAt = DateTimeOffset.UtcNow
};

_dbContext.Sales.Add(sale);
await _dbContext.SaveChangesAsync(cancellationToken);
```

**Issue:** Business logic should be in Application Layer (Handler)

---

### Item Calculation Logic

**Location:** Lines 201-236 (AddItem)

```csharp
var lineTotal = request.Quantity * request.UnitPrice;
var discountValue = lineTotal * (request.DiscountPercentage / 100);

var saleItem = new SaleItem
{
    Id = Guid.NewGuid(),
    TenantId = tenantId,
    SaleId = id,
    BranchId = sale.BranchId,
    ProductId = request.ProductId,
    Description = request.Description ?? product.Name,
    Quantity = request.Quantity,
    UnitPrice = request.UnitPrice,
    LineTotal = lineTotal - discountValue,
    DiscountSource = request.DiscountSource,
    DiscountRuleId = request.DiscountRuleId,
    DiscountPercentage = request.DiscountPercentage,
    DiscountValue = discountValue,
    DiscountApprovedByUserId = request.DiscountApprovedByUserId,
    CreatedAt = DateTimeOffset.UtcNow,
    UpdatedAt = DateTimeOffset.UtcNow
};

_dbContext.SaleItems.Add(saleItem);

// Atualizar totais da venda
var allItems = await _dbContext.SaleItems
    .Where(si => si.SaleId == id)
    .ToListAsync(cancellationToken);

sale.SubtotalAmount = allItems.Sum(si => si.LineTotal + si.DiscountValue);
sale.DiscountAmount = allItems.Sum(si => si.DiscountValue);
sale.TotalAmount = allItems.Sum(si => si.LineTotal);
sale.UpdatedAt = DateTimeOffset.UtcNow;

await _dbContext.SaveChangesAsync(cancellationToken);
```

**Issue:** Business logic should be in Application Layer (Handler)

---

### Cash Session Validation Logic

**Location:** Lines 312-322 (Complete)

```csharp
if (sale.CashSessionId.HasValue)
{
    var cashSession = await _dbContext.CashSessions
        .FirstOrDefaultAsync(cs => cs.Id == sale.CashSessionId.Value && cs.TenantId == tenantId && cs.Status == "open", cancellationToken);

    if (cashSession == null)
    {
        return BadRequest(new { message = "Sessão de caixa não encontrada ou não está aberta." });
    }
}
```

**Issue:** Business logic should be in Application Layer (Handler)

---

### Stock Balance Creation Logic (Controller)

**Location:** Lines 357-380 (Complete)

```csharp
if (item.ProductId.HasValue)
{
    var stockBalance = await _dbContext.StockBalances
        .FirstOrDefaultAsync(sb => sb.BranchId == sale.BranchId && sb.ProductId == item.ProductId.Value && sb.TenantId == tenantId, cancellationToken);

    if (stockBalance == null)
    {
        // Criar balance se não existir
        stockBalance = new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = sale.BranchId,
            ProductId = item.ProductId.Value,
            PhysicalQty = 0,
            ReservedQty = 0,
            InTransferQty = 0,
            InConditionalQty = 0,
            BlockedQty = 0,
            ConsignedQty = 0,
            Status = "active",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        _dbContext.StockBalances.Add(stockBalance);
    }
}
```

**Issue:** **CRITICAL** Business logic should be in Application Layer (Handler). This duplicates logic in SaleCompletionService.

---

### Stock Deduction Logic (Controller)

**Location:** Lines 382-406 (Complete)

```csharp
var quantityBefore = stockBalance.PhysicalQty;
stockBalance.PhysicalQty -= item.Quantity;
stockBalance.UpdatedAt = DateTimeOffset.UtcNow;

// Criar movimento de estoque
var movement = new StockMovement
{
    Id = Guid.NewGuid(),
    TenantId = tenantId,
    BranchId = sale.BranchId,
    ProductId = item.ProductId.Value,
    QuantityDelta = -item.Quantity,
    QuantityBefore = quantityBefore,
    QuantityAfter = stockBalance.PhysicalQty,
    MovementType = "sale",
    ReferenceType = "sale",
    ReferenceId = sale.Id,
    Reason = "Baixa por venda",
    Notes = $"Venda {sale.SaleNumber}",
    UserId = Guid.Parse(userId),
    Status = "posted",
    CreatedAt = DateTimeOffset.UtcNow,
    UpdatedAt = DateTimeOffset.UtcNow
};
_dbContext.StockMovements.Add(movement);
```

**Issue:** **CRITICAL** Business logic should be in Application Layer (Handler). This duplicates logic in SaleCompletionService.

---

## SaleCompletionService Analysis

### File: `SaleCompletionService.cs`
**Location:** `backend/src/OticaSaas.Api/Services/SaleCompletionService.cs`  
**Size:** 360 lines  
**Constructor:** Injects AppDbContext directly (violation)

### Dependencies
- AppDbContext (direct access)
- DiscountResolverService (discount validation)
- AuditLogService (audit logging)
- CommissionService (commission calculation)
- CrmService (CRM automation triggers)
- ILogger (logging)

### Method: CompleteAsync

**Location:** Lines 38-210

**Critical Logic:**
1. **Idempotency validation** (lines 42-59): Checks if sale already completed with same idempotency key
2. **Row locking** (lines 62-78): Uses FOR UPDATE to prevent double-complete due to concurrent requests
3. **Status validation** (lines 75-81): Only draft sales can be completed
4. **Cash session validation** (lines 83-92): Validates cash session is open and belongs to same branch
5. **Item validation** (line 94): Sale must have items
6. **Payment validation** (lines 96-104): Sale must have sufficient payments
7. **Discount revalidation** (lines 107-246): Validates discounts are still valid before completion
8. **Stock deduction** (lines 248-306): Deducts stock with FOR UPDATE locks
9. **Sale status update** (lines 114-127): Updates status and generates sale number
10. **Cash movements creation** (lines 129-328): Creates cash movements for each payment
11. **Sale status history** (lines 132-144): Records status change
12. **Idempotency record** (lines 146-180): Records idempotency key with unique constraint
13. **Commission trigger** (lines 183-184): Triggers commission calculation
14. **Audit log** (lines 186-204): Logs sale completion
15. **CRM trigger** (lines 206-207): Triggers CRM automation

### Stock Deduction Logic (SaleCompletionService)

**Location:** Lines 248-306

```csharp
private async Task DeductStockAsync(Guid tenantId, Guid userId, Sale sale, CancellationToken cancellationToken)
{
    var grouped = sale.Items
        .Where(x => x.ProductId.HasValue)
        .GroupBy(x => x.ProductId!.Value)
        .Select(g => new { ProductId = g.Key, Qty = g.Sum(x => x.Quantity) })
        .ToList();

    foreach (var line in grouped)
    {
        var balances = await _dbContext.StockBalances
            .FromSqlInterpolated($@"SELECT * FROM stock_balances
WHERE tenant_id = {tenantId} AND branch_id = {sale.BranchId} AND product_id = {line.ProductId}
FOR UPDATE")
            .ToListAsync(cancellationToken);

        var balance = balances.FirstOrDefault();
        if (balance is null)
            throw new InvalidOperationException("Saldo de estoque não encontrado para um item da venda.");

        var available = balance.PhysicalQty
            - balance.ReservedQty
            - balance.InTransferQty
            - balance.InConditionalQty
            - balance.BlockedQty;

        if (available < line.Qty)
            throw new InvalidOperationException("Estoque insuficiente para finalizar a venda.");

        var before = balance.PhysicalQty;
        var after = before - line.Qty;

        balance.PhysicalQty = after;
        balance.UpdatedAt = DateTimeOffset.UtcNow;
        balance.UpdatedBy = userId;

        _dbContext.StockMovements.Add(new StockMovement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = sale.BranchId,
            ProductId = line.ProductId,
            QuantityDelta = -line.Qty,
            QuantityBefore = before,
            QuantityAfter = after,
            MovementType = "sale",
            ReferenceType = "sale",
            ReferenceId = sale.Id,
            Reason = "sale_completed",
            Notes = null,
            UserId = userId,
            Status = "posted",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedBy = userId,
        });
    }
}
```

**Issue:** **CRITICAL** This service directly accesses AppDbContext and performs stock deduction. This logic should be preserved but potentially refactored to use StockRepository (created in Sprint 7) in a future sprint. For Sprint 8, this service must remain untouched to avoid breaking stock deduction.

---

## DTOs Analysis

### Current State

DTOs are defined inline in controller (incorrect location):

**CreateDraftRequest** - Lines 416-423
```csharp
public record CreateDraftRequest(
    Guid BranchId,
    Guid? CustomerId,
    Guid? DoctorId,
    Guid? SellerProfileId,
    Guid? CashSessionId,
    string? Notes
);
```

**AddSaleItemRequest** - Lines 425-434
```csharp
public record AddSaleItemRequest(
    Guid ProductId,
    string? Description,
    decimal Quantity,
    decimal UnitPrice,
    string? DiscountSource,
    Guid? DiscountRuleId,
    decimal DiscountPercentage,
    Guid? DiscountApprovedByUserId
);
```

**AddSalePaymentRequest** - Lines 436-442
```csharp
public record AddSalePaymentRequest(
    Guid? CashSessionId,
    string Method,
    decimal Amount,
    string? ProviderRef,
    string? Notes
);
```

**CompleteSaleRequest** - Lines 444-446
```csharp
public record CompleteSaleRequest(
    string? SaleNumber
);
```

**Issue:** DTOs should be in Application Layer, not inline in controller

---

## Domain Entities

### Sale.cs

**Location:** `backend/src/OticaSaas.Domain/Entities/Sale.cs`  
**Base:** `AuditableEntity` (has TenantId, CreatedAt, UpdatedAt, DeletedAt)

**Fields:**
- `Guid BranchId`
- `Guid? CustomerId`
- `Guid? DoctorId`
- `Guid? SellerUserId`
- `Guid? SellerProfileId`
- `Guid? CashSessionId`
- `string? SaleNumber`
- `string Type` (default: "sale")
- `string Status` (default: "completed")
- `decimal SubtotalAmount`
- `decimal DiscountAmount`
- `decimal TotalAmount`
- `string? Notes`
- `DateTimeOffset? SoldAt`

**Navigation Properties:**
- `Branch? Branch`
- `Customer? Customer`
- `Doctor? Doctor`
- `User? SellerUser`
- `SellerProfile? SellerProfile`
- `CashSession? CashSession`
- `List<SaleItem> Items`

---

### SaleItem.cs

**Location:** `backend/src/OticaSaas.Domain/Entities/SaleItem.cs`  
**Base:** `AuditableEntity` (has TenantId, CreatedAt, UpdatedAt, DeletedAt)

**Fields:**
- `Guid SaleId`
- `Guid BranchId`
- `Guid? ProductId`
- `string Description` (default: string.Empty)
- `decimal Quantity`
- `decimal UnitPrice`
- `decimal LineTotal`
- `string? DiscountSource`
- `Guid? DiscountRuleId`
- `decimal DiscountPercentage`
- `decimal DiscountValue`
- `Guid? DiscountApprovedByUserId`

**Navigation Properties:**
- `Sale? Sale`
- `Product? Product`

---

### SalePayment.cs

**Location:** `backend/src/OticaSaas.Domain/Entities/SalePayment.cs`  
**Base:** `TenantEntity` (has TenantId, CreatedAt)

**Fields:**
- `Guid SaleId`
- `Guid BranchId`
- `Guid? CashSessionId`
- `string Method` (default: "pix")
- `decimal Amount`
- `DateTimeOffset PaidAt`
- `string? ProviderRef`
- `string? Notes`
- `Guid? CreatedBy`

**Navigation Properties:**
- `Sale? Sale`
- `CashSession? CashSession`

---

### SaleIdempotency.cs

**Location:** `backend/src/OticaSaas.Domain/Entities/SaleIdempotency.cs`  
**Base:** `TenantEntity` (has TenantId, CreatedAt)

**Fields:**
- `Guid SaleId`
- `string IdempotencyKey` (default: string.Empty)
- `DateTimeOffset CreatedAt`

**Navigation Properties:**
- `Sale? Sale`

---

### SaleStatusHistory.cs

**Location:** `backend/src/OticaSaas.Domain/Entities/SaleStatusHistory.cs`  
**Base:** `TenantEntity` (has TenantId, CreatedAt)

**Fields:**
- `Guid SaleId`
- `Guid BranchId`
- `string? FromStatus`
- `string ToStatus` (default: string.Empty)
- `string? Reason`
- `DateTimeOffset ChangedAt`
- `Guid? ChangedBy`

**Navigation Properties:**
- `Sale? Sale`

---

## Related Services Analysis

### CommissionService.cs

**Location:** `backend/src/OticaSaas.Api/Services/CommissionService.cs`  
**Size:** 421 lines

**Purpose:** Calculates and manages commissions for sales

**Key Methods:**
- `CreateForSaleAsync`: Automatically creates commission for a sale (idempotent)
- `RefundForSaleAsync`: Refunds all commissions for a sale
- `CreateAsync`: Creates commission manually with full control
- `BlockAsync`: Blocks a commission
- `PayAsync`: Marks commission as paid
- `RefundAsync`: Refunds a specific commission

**Integration:** Called by SaleCompletionService after sale completion

**DbContext Access:** Direct access to AppDbContext

**Risk:** If refactored incorrectly, could break commission calculation

---

### CrmService.cs

**Location:** `backend/src/OticaSaas.Api/Services/CrmService.cs`  
**Size:** 475 lines

**Purpose:** Triggers CRM automation workflows for events

**Key Methods:**
- `TriggerEventAsync`: Triggers automation workflows for a specific event (e.g., SALE_COMPLETED)
- `ExecutePendingAutomationsAsync`: Executes pending automations with batch limit
- `LogWhatsAppMessageAsync`: Logs WhatsApp message in CRM audit log

**Integration:** Called by SaleCompletionService after sale completion

**DbContext Access:** Direct access to AppDbContext

**Risk:** If refactored incorrectly, could break CRM automation

---

### DiscountResolverService.cs

**Location:** `backend/src/OticaSaas.Api/Services/DiscountResolverService.cs`  
**Size:** 275 lines

**Purpose:** Resolves applicable discounts for a sale based on customer, agreement, group, and promotion rules

**Key Methods:**
- `ResolveAsync`: Resolves the effective discount for a sale

**Integration:** Called by SaleCompletionService to validate discounts before completion

**DbContext Access:** Direct access via IDiscountResolverDbContext interface

**Risk:** If refactored incorrectly, could break discount validation

---

### AuditLogService.cs

**Location:** `backend/src/OticaSaas.Api/Services/AuditLogService.cs`  
**Size:** 90 lines

**Purpose:** Logs audit events for compliance and debugging

**Key Methods:**
- `LogAsync`: Logs an audit event
- `LogChangeAsync`: Logs a change event with before/after state

**Integration:** Called by SaleCompletionService to log sale completion

**DbContext Access:** Direct access to AppDbContext

**Risk:** If refactored incorrectly, could break audit logging

---

## Security Issues

### Missing Soft Delete Filter

**Issue:** Sales queries do not filter by `DeletedAt`

**Location:**
- Line 45 (List): `.Where(s => s.Branch.TenantId == tenantId)` - Missing `&& s.DeletedAt == null`
- Line 102 (Get): `.Where(s => s.Id == id && s.Branch.TenantId == tenantId)` - Missing `&& s.DeletedAt == null`
- Line 158 (GetItems): `.Where(s => s.Id == id && s.TenantId == tenantId)` - Missing `&& s.DeletedAt == null`
- Line 180 (AddItem): `.Where(s => s.Id == id && s.TenantId == tenantId)` - Missing `&& s.DeletedAt == null`
- Line 253 (AddPayment): `.Where(s => s.Id == id && s.TenantId == tenantId)` - Missing `&& s.DeletedAt == null`
- Line 300 (Complete): `.Where(s => s.Id == id && s.TenantId == tenantId)` - Missing `&& s.DeletedAt == null`

**Risk:** Deleted sales could be visible in queries, causing data leakage and incorrect calculations.

**Severity:** HIGH

**Fix Required:** Add soft delete filter to all sales queries in repository.

---

## Complex Queries

### Sales List with Filters (GET /sales)

**Location:** Lines 40-78

```csharp
var query = _dbContext.Sales
    .AsNoTracking()
    .Include(s => s.Branch)
    .Include(s => s.Customer)
    .Include(s => s.Items)
    .Where(s => s.Branch.TenantId == tenantId);

if (!string.IsNullOrWhiteSpace(status))
{
    query = query.Where(s => s.Status == status);
}

if (branchId.HasValue)
{
    query = query.Where(s => s.BranchId == branchId.Value);
}

if (customerId.HasValue)
{
    query = query.Where(s => s.CustomerId == customerId.Value);
}

if (startDate.HasValue)
{
    query = query.Where(s => s.CreatedAt >= startDate.Value);
}

if (endDate.HasValue)
{
    query = query.Where(s => s.CreatedAt <= endDate.Value);
}
```

**Complexity:** Low  
**Issue:** Missing soft delete filter

---

### Stock Deduction with FOR UPDATE Lock

**Location:** SaleCompletionService.cs lines 258-262

```csharp
var balances = await _dbContext.StockBalances
    .FromSqlInterpolated($@"SELECT * FROM stock_balances
WHERE tenant_id = {tenantId} AND branch_id = {sale.BranchId} AND product_id = {line.ProductId}
FOR UPDATE")
    .ToListAsync(cancellationToken);
```

**Complexity:** High  
**Issue:** Direct SQL with FOR UPDATE lock for concurrency control. This is critical for preventing race conditions in stock deduction. Must be preserved.

---

## Priority Targets for Refactoring

### HIGH Priority (Must Migrate First - Queries/List/Get)

1. **Soft Delete Filter**
   - **Current:** Missing in all sales queries
   - **Target:** Add `&& DeletedAt == null` to all repository query methods
   - **Impact:** Security fix, prevents data leakage
   - **Severity:** HIGH

2. **Sales List Query**
   - **Current:** Inline in controller (lines 24-87)
   - **Target:** Move to Query Handler
   - **Impact:** Affects GET /sales endpoint

3. **Sales Get Query**
   - **Current:** Inline in controller (lines 89-110)
   - **Target:** Move to Query Handler
   - **Impact:** Affects GET /sales/{id} endpoint

4. **Sales Items Query**
   - **Current:** Inline in controller (lines 151-172)
   - **Target:** Move to Query Handler
   - **Impact:** Affects GET /sales/{id}/items endpoint

---

### MEDIUM Priority (Draft/Create - Phase 2)

5. **Sale Creation Logic**
   - **Current:** Inline in controller (lines 123-146)
   - **Target:** Move to Handler
   - **Impact:** Affects POST /sales/draft endpoint

---

### MEDIUM Priority (Items - Phase 3)

6. **Item Calculation Logic**
   - **Current:** Inline in controller (lines 201-236)
   - **Target:** Move to Handler
   - **Impact:** Affects POST /sales/{id}/items endpoint

---

### MEDIUM Priority (Payments - Phase 4)

7. **Payment Creation Logic**
   - **Current:** Inline in controller (lines 265-282)
   - **Target:** Move to Handler
   - **Impact:** Affects POST /sales/{id}/payments endpoint

---

### HIGH Priority (Complete/Cancel - Phase 5 - LAST)

8. **Cash Session Validation**
   - **Current:** Inline in controller (lines 312-322) and SaleCompletionService (lines 83-92)
   - **Target:** Move to Handler (preserve SaleCompletionService for now)
   - **Impact:** Affects POST /sales/{id}/complete endpoint
   - **Risk:** HIGH - Must preserve exact logic

9. **Stock Deduction Logic**
   - **Current:** Inline in controller (lines 357-406) and SaleCompletionService (lines 248-306)
   - **Target:** Use StockRepository (created in Sprint 7) in Handler, preserve SaleCompletionService for now
   - **Impact:** Affects POST /sales/{id}/complete endpoint
   - **Risk:** CRITICAL - Must preserve exact logic, FOR UPDATE locks

10. **Sale Number Generation**
    - **Current:** Inline in controller (line 350) and SaleCompletionService (lines 120-127)
    - **Target:** Move to Handler (preserve SaleCompletionService for now)
    - **Impact:** Affects POST /sales/{id}/complete endpoint
    - **Risk:** HIGH - Must preserve exact logic

---

### LOW Priority (Future Sprints)

11. **SaleCompletionService Integration**
    - **Current:** Direct DbContext usage with FOR UPDATE locks
    - **Target:** Refactor to use StockRepository after Sprint 7 is validated
    - **Impact:** Stock deduction, commission, CRM triggers
    - **Risk:** CRITICAL - Should be refactored in a separate sprint after validating Stock module

12. **CommissionService Integration**
    - **Current:** Direct DbContext usage
    - **Target:** Refactor to use Repository pattern (future sprint)
    - **Impact:** Commission calculation
    - **Risk:** MEDIUM

13. **CrmService Integration**
    - **Current:** Direct DbContext usage
    - **Target:** Refactor to use Repository pattern (future sprint)
    - **Impact:** CRM automation
    - **Risk:** MEDIUM

14. **DiscountResolverService Integration**
    - **Current:** Direct DbContext usage via interface
    - **Target:** Refactor to use Repository pattern (future sprint)
    - **Impact:** Discount validation
    - **Risk:** MEDIUM

15. **AuditLogService Integration**
    - **Current:** Direct DbContext usage
    - **Target:** Refactor to use Repository pattern (future sprint)
    - **Impact:** Audit logging
    - **Risk:** LOW

---

## Refactoring Strategy

### Phase 1: Queries/List/Get (Sprint 8 - First)

**Scope:**
- Create SalesRepository with tenant/branch filter and soft delete filter
- Create DTOs in Application Layer (SaleDto, SaleItemDto, SalePaymentDto)
- Create Queries (ListSalesQuery, GetSaleByIdQuery, ListSaleItemsQuery)
- Create Query Handlers (ListSalesQueryHandler, GetSaleByIdQueryHandler, ListSaleItemsQueryHandler)
- Apply model binder workaround to POST endpoints (not needed for GET)
- Add soft delete filter to repository
- Update controller GET methods to use IQueryDispatcher
- **DO NOT** touch SaleCompletionService
- **DO NOT** touch POST methods (Draft/Create, Items, Payments, Complete)
- **DO NOT** touch related services (CommissionService, CrmService, etc.)

**Expected Outcome:**
- Architecture Score: 2/10 → 4/10
- Security fix: Soft delete filter added
- No regression in functionality
- Sales integration preserved
- Tenant/branch isolation preserved

---

### Phase 2: Draft/Create (Sprint 8 - Second)

**Scope:**
- Create Commands (CreateDraftCommand)
- Create Validators (CreateDraftValidator)
- Create Handlers (CreateDraftCommandHandler)
- Update controller POST /sales/draft to use ICommandDispatcher
- Apply model binder workaround
- **DO NOT** touch Items, Payments, Complete
- **DO NOT** touch SaleCompletionService

**Expected Outcome:**
- Architecture Score: 4/10 → 6/10
- No regression in functionality

---

### Phase 3: Items (Sprint 8 - Third)

**Scope:**
- Create Commands (AddSaleItemCommand, RemoveSaleItemCommand if exists)
- Create Validators (AddSaleItemValidator)
- Create Handlers (AddSaleItemCommandHandler)
- Update controller POST /sales/{id}/items to use ICommandDispatcher
- Apply model binder workaround
- **DO NOT** touch Payments, Complete
- **DO NOT** touch SaleCompletionService

**Expected Outcome:**
- Architecture Score: 6/10 → 7/10
- No regression in functionality

---

### Phase 4: Payments (Sprint 8 - Fourth)

**Scope:**
- Create Commands (AddSalePaymentCommand)
- Create Validators (AddSalePaymentValidator)
- Create Handlers (AddSalePaymentCommandHandler)
- Update controller POST /sales/{id}/payments to use ICommandDispatcher
- Apply model binder workaround
- **DO NOT** touch Complete
- **DO NOT** touch SaleCompletionService

**Expected Outcome:**
- Architecture Score: 7/10 → 8/10
- No regression in functionality

---

### Phase 5: Complete/Cancel (Sprint 8 - Last - ONLY if previous phases validated)

**Scope:**
- **CRITICAL:** Only proceed if previous phases are validated and tested
- Create Commands (CompleteSaleCommand, CancelSaleCommand if exists)
- Create Validators (CompleteSaleValidator)
- Create Handlers (CompleteSaleCommandHandler)
- **CRITICAL:** Use StockRepository (created in Sprint 7) for stock deduction
- **CRITICAL:** Preserve SaleCompletionService logic (idempotency, cash validation, discount revalidation, commission trigger, CRM trigger, audit log)
- **CRITICAL:** Preserve FOR UPDATE locks for stock deduction
- Update controller POST /sales/{id}/complete to use ICommandDispatcher
- Apply model binder workaround
- **DO NOT** modify SaleCompletionService in this sprint
- **DO NOT** modify related services (CommissionService, CrmService, etc.)

**Expected Outcome:**
- Architecture Score: 8/10 → 9/10
- No regression in functionality
- Stock deduction preserved
- Idempotency preserved
- Cash session validation preserved
- Commission trigger preserved
- CRM trigger preserved
- Audit log preserved

**Rationale:** SaleCompletionService contains critical business logic with complex integrations. Refactoring it in this sprint would be too risky. The controller's Complete method already duplicates some of this logic (stock deduction). We should:
1. Refactor the controller's Complete method to use StockRepository (from Sprint 7)
2. Leave SaleCompletionService untouched for now
3. Refactor SaleCompletionService in a future sprint (Sprint 9) after validating Stock module

---

## Dependencies

### Upstream Dependencies (What Sales Depends On)
- Tenant (TenantId)
- Branch (BranchId)
- Customer (CustomerId)
- Doctor (DoctorId)
- User (SellerUserId)
- SellerProfile (SellerProfileId)
- CashSession (CashSessionId)
- Product (ProductId via SaleItem)
- StockBalance (for stock deduction)
- StockMovement (for stock deduction)

### Downstream Dependencies (What Depends on Sales)
- Stock (via automatic stock deduction)
- Cash (via cash movements)
- Commission (via CommissionService)
- CRM (via CrmService)
- AuditLog (via AuditLogService)
- Dashboard (for sales metrics)

---

## Risk Assessment

### CRITICAL Risk Areas

1. **Stock Deduction Logic**
   - **Risk:** Breaking stock deduction could cause inventory discrepancies
   - **Mitigation:** Use StockRepository from Sprint 7, preserve exact logic, preserve FOR UPDATE locks
   - **Severity:** CRITICAL
   - **Location:** Controller lines 357-406, SaleCompletionService lines 248-306

2. **Idempotency Logic**
   - **Risk:** Breaking idempotency could cause duplicate sales
   - **Mitigation:** Do not modify SaleCompletionService in this sprint
   - **Severity:** CRITICAL
   - **Location:** SaleCompletionService lines 42-59, 146-180

3. **Cash Session Validation**
   - **Risk:** Breaking cash validation could allow sales with closed cash
   - **Mitigation:** Preserve exact logic, do not modify SaleCompletionService
   - **Severity:** CRITICAL
   - **Location:** Controller lines 312-322, SaleCompletionService lines 83-92

4. **Commission Trigger**
   - **Risk:** Breaking commission trigger could cause missing commissions
   - **Mitigation:** Do not modify SaleCompletionService in this sprint
   - **Severity:** HIGH
   - **Location:** SaleCompletionService lines 183-184

5. **CRM Trigger**
   - **Risk:** Breaking CRM trigger could cause missing automation
   - **Mitigation:** Do not modify SaleCompletionService in this sprint
   - **Severity:** MEDIUM
   - **Location:** SaleCompletionService lines 206-207

---

### HIGH Risk Areas

6. **Discount Revalidation**
   - **Risk:** Breaking discount validation could allow invalid discounts
   - **Mitigation:** Do not modify SaleCompletionService in this sprint
   - **Severity:** HIGH
   - **Location:** SaleCompletionService lines 212-246

7. **Item Calculation**
   - **Risk:** Changing calculation could cause incorrect totals
   - **Mitigation:** Preserve exact logic, move to handler
   - **Severity:** HIGH
   - **Location:** Controller lines 201-236

8. **Payment Validation**
   - **Risk:** Breaking payment validation could allow insufficient payment
   - **Mitigation:** Preserve exact logic, move to handler
   - **Severity:** HIGH
   - **Location:** Controller lines 330-344

---

### MEDIUM Risk Areas

9. **Soft Delete Filter Missing**
   - **Risk:** Deleted sales could be visible, causing data leakage
   - **Mitigation:** Add soft delete filter to all repository query methods
   - **Severity:** HIGH (security risk)
   - **Location:** All sales queries

10. **Sale Number Generation**
    - **Risk:** Changing generation could cause duplicate numbers
    - **Mitigation:** Preserve exact logic, do not modify SaleCompletionService
    - **Severity:** MEDIUM
    - **Location:** Controller line 350, SaleCompletionService lines 120-127

11. **DTOs**
    - **Risk:** Changing DTO structure could break frontend
    - **Mitigation:** Keep DTO structure identical, only move location
    - **Severity:** LOW
    - **Location:** Controller lines 416-446

---

## Compliance Checklist (Pre-Refactoring)

| Aspect | Current | Target | Status |
|--------|---------|--------|--------|
| Controller uses ICommandDispatcher | ❌ No | ✅ Yes | ❌ |
| Controller uses IQueryDispatcher | ❌ No | ✅ Yes | ❌ |
| DTOs in Application Layer | ❌ No | ✅ Yes | ❌ |
| Commands with nested DTOs | ❌ No | ✅ Yes | ❌ |
| Queries with proper return types | ❌ No | ✅ Yes | ❌ |
| Handlers with validation | ❌ No | ✅ Yes | ❌ |
| Validators with FluentValidation | ❌ No | ✅ Yes | ❌ |
| Repository with tenant filter | ❌ No | ✅ Yes | ❌ |
| Repository with branch filter | ❌ No | ✅ Yes | ❌ |
| Repository with soft delete filter | ❌ No | ✅ Yes | ❌ |
| Model binder workaround | ❌ No | ✅ Yes | ❌ |
| ICurrentTenant usage | ❌ No | ✅ Yes | ❌ |
| ISoftDelete pattern | ❌ No | ✅ Yes | ❌ |
| Stock deduction preserved | ✅ Yes | ✅ Yes | ✅ |
| Idempotency preserved | ✅ Yes | ✅ Yes | ✅ |
| Cash session validation preserved | ✅ Yes | ✅ Yes | ✅ |
| Commission trigger preserved | ✅ Yes | ✅ Yes | ✅ |
| CRM trigger preserved | ✅ Yes | ✅ Yes | ✅ |
| Discount validation preserved | ✅ Yes | ✅ Yes | ✅ |
| Audit logging preserved | ✅ Yes | ✅ Yes | ✅ |
| SaleCompletionService untouched | ✅ Yes | ✅ Yes | ✅ |
| Soft delete in queries | ❌ No | ✅ Yes | ❌ |

---

## Success Criteria for Sprint 8

### Functional Requirements
- ✅ Build successful (0 errors)
- ✅ Sales list endpoint working (GET /sales)
- ✅ Sales get endpoint working (GET /sales/{id})
- ✅ Sales items endpoint working (GET /sales/{id}/items)
- ✅ Draft creation working (POST /sales/draft)
- ✅ Add item working (POST /sales/{id}/items)
- ✅ Add payment working (POST /sales/{id}/payments)
- ✅ Complete sale working (POST /sales/{id}/complete)
- ✅ Tenant/branch isolation preserved
- ✅ Soft delete filter added (security fix)
- ✅ No regression in existing functionality
- ✅ Stock deduction preserved
- ✅ Idempotency preserved
- ✅ Cash session validation preserved
- ✅ Commission trigger preserved
- ✅ CRM trigger preserved
- ✅ Discount validation preserved
- ✅ Audit logging preserved
- ✅ SaleCompletionService untouched

### Architectural Requirements
- ✅ Controller uses ICommandDispatcher/IQueryDispatcher
- ✅ DTOs in Application Layer
- ✅ Commands/Queries implemented
- ✅ Handlers implemented
- ✅ Validators implemented
- ✅ Repository implemented with tenant/branch filter
- ✅ Repository implemented with soft delete filter
- ✅ Model binder workaround applied
- ✅ ICurrentTenant used instead of TenantUserResolver
- ✅ No inline business logic in controller (except Complete method which calls SaleCompletionService)
- ✅ No direct DbContext access in controller (except Complete method which calls SaleCompletionService)
- ✅ Stock deduction uses StockRepository (from Sprint 7)
- ✅ SaleCompletionService remains untouched

### Quality Requirements
- ✅ Architecture Score ≥ 9.0/10
- ✅ Code follows CustomerGroups/Profissões/Customers/Stock pattern
- ✅ No inline business logic in controller (except Complete method)
- ✅ No direct DbContext access in controller (except Complete method)
- ✅ Security fix: Soft delete filter in all queries
- ✅ Stock deduction preserved with FOR UPDATE locks
- ✅ Idempotency preserved
- ✅ Cash session validation preserved

---

## Estimated Effort

### Phase 1: Queries/List/Get (Sprint 8 - First)

| Task | Estimated Effort |
|------|------------------|
| Create SalesRepository with tenant/branch/soft delete filters | 3 hours |
| Move DTOs to Application Layer (SaleDto, SaleItemDto, SalePaymentDto) | 2 hours |
| Create Queries (ListSalesQuery, GetSaleByIdQuery, ListSaleItemsQuery) | 1.5 hours |
| Create Query Handlers (3 handlers) | 4 hours |
| Update Controller GET methods | 2 hours |
| Testing | 3 hours |
| Build verification | 0.5 hours |
| **Total** | **16 hours** |

---

### Phase 2: Draft/Create (Sprint 8 - Second)

| Task | Estimated Effort |
|------|------------------|
| Create Commands (CreateDraftCommand) | 0.5 hours |
| Create Validators (CreateDraftValidator) | 1 hour |
| Create Handlers (CreateDraftCommandHandler) | 2.5 hours |
| Update Controller POST /sales/draft | 1.5 hours |
| Apply model binder workaround | 0.5 hours |
| Testing | 2 hours |
| Build verification | 0.5 hours |
| **Total** | **8.5 hours** |

---

### Phase 3: Items (Sprint 8 - Third)

| Task | Estimated Effort |
|------|------------------|
| Create Commands (AddSaleItemCommand) | 0.5 hours |
| Create Validators (AddSaleItemValidator) | 1 hour |
| Create Handlers (AddSaleItemCommandHandler) | 3 hours |
| Update Controller POST /sales/{id}/items | 1.5 hours |
| Apply model binder workaround | 0.5 hours |
| Testing | 2 hours |
| Build verification | 0.5 hours |
| **Total** | **9 hours** |

---

### Phase 4: Payments (Sprint 8 - Fourth)

| Task | Estimated Effort |
|------|------------------|
| Create Commands (AddSalePaymentCommand) | 0.5 hours |
| Create Validators (AddSalePaymentValidator) | 1 hour |
| Create Handlers (AddSalePaymentCommandHandler) | 2.5 hours |
| Update Controller POST /sales/{id}/payments | 1.5 hours |
| Apply model binder workaround | 0.5 hours |
| Testing | 2 hours |
| Build verification | 0.5 hours |
| **Total** | **8 hours** |

---

### Phase 5: Complete/Cancel (Sprint 8 - Last - ONLY if previous phases validated)

| Task | Estimated Effort |
|------|------------------|
| Create Commands (CompleteSaleCommand) | 0.5 hours |
| Create Validators (CompleteSaleValidator) | 1 hour |
| Create Handlers (CompleteSaleCommandHandler) - Use StockRepository | 4 hours |
| Update Controller POST /sales/{id}/complete | 2 hours |
| Apply model binder workaround | 0.5 hours |
| Testing (comprehensive) | 4 hours |
| Build verification | 0.5 hours |
| **Total** | **12.5 hours** |

---

### Total Estimated Effort (if all phases)

| Phase | Estimated Effort |
|-------|------------------|
| Phase 1: Queries/List/Get | 16 hours |
| Phase 2: Draft/Create | 8.5 hours |
| Phase 3: Items | 9 hours |
| Phase 4: Payments | 8 hours |
| Phase 5: Complete/Cancel | 12.5 hours |
| **Total** | **54 hours** |

---

## Next Steps

1. ✅ **Generate this assessment document** (COMPLETED)
2. **Review with user** to confirm scope and priorities
3. **Begin Phase 1 (Queries/List/Get)** following CustomerGroups/Profissões/Customers/Stock pattern
4. **Focus on security fix:** Add soft delete filter to repository
5. **Preserve SaleCompletionService:** Do not modify it in this sprint
6. **Follow phased approach:** Queries → Draft/Create → Items → Payments → Complete/Cancel
7. **Test thoroughly** after each phase before proceeding to next
8. **Generate Sprint 8 report** with before/after comparison

---

## Conclusion

The Sales module is currently at **2/10** architecture compliance due to direct DbContext access, inline business logic, and missing architectural layers. However, the business logic is well-defined and the module has clear boundaries, making it a good candidate for refactoring.

**Key Takeaways:**
- **CRITICAL SECURITY ISSUE:** Missing soft delete filter in sales queries must be fixed
- **CRITICAL:** Stock deduction logic exists in both controller and SaleCompletionService (duplication)
- **CRITICAL:** SaleCompletionService contains critical business logic (idempotency, cash validation, discount revalidation, stock deduction, commission trigger, CRM trigger, audit log)
- **CRITICAL:** FOR UPDATE locks in stock deduction must be preserved for concurrency control
- Sale creation, item calculation, and payment creation are the most critical pieces to preserve
- Tenant/branch isolation must be maintained
- Cash session validation must be preserved
- Idempotency must be preserved
- Commission, CRM, and Audit triggers must be preserved
- The refactoring follows a proven pattern (CustomerGroups/Profissões/Customers/Stock)
- Related services (SaleCompletionService, CommissionService, CrmService, DiscountResolverService, AuditLogService) can be refactored in future sprints
- **STRATEGY:** Follow phased approach - Queries/List/Get first, then Draft/Create, Items, Payments, Complete/Cancel last
- **STRATEGY:** SaleCompletionService must remain untouched in this sprint

**Expected Outcome:** After Sprint 8 (all phases), Sales should reach **9/10** architecture compliance, significantly improving the global architecture score from **8.5-8.8** to **8.9-9.2**.

**Special Attention:** Sales is the most critical module in the ERP. It must be treated like surgery, not a common refactoring. The phased approach is mandatory. SaleCompletionService must remain untouched in this sprint and will be refactored in Sprint 9 after validating Stock module and Sales controller refactoring.
