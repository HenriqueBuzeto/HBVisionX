# Stock Module Architecture Assessment

**Module:** Stock  
**Date:** 2026-06-01  
**Purpose:** Pre-refactoring analysis for Sprint 7  
**Current Architecture Score:** 3/10

---

## Executive Summary

The Stock module is critical for inventory management and is tightly integrated with Sales for automatic stock deduction. However, it currently has significant architectural debt with direct DbContext access, inline business logic, and missing Command/Query pattern implementation.

**Key Findings:**
- ❌ Direct DbContext access in controller (all methods)
- ❌ Inline business logic in controller (stock balance creation, adjustment calculation)
- ❌ Manual tenant filtering via TenantUserResolver
- ❌ No soft delete filtering in stock balances query
- ❌ No Command/Query pattern
- ❌ No Validators
- ❌ No Repository layer
- ❌ No Handler layer
- ❌ DTOs in API Layer (should be in Application Layer)
- ⚠️ Tight integration with Sales via SaleCompletionService (must preserve)
- ⚠️ Stock balances query does not filter by soft delete (security risk)

---

## Module Overview

### Current Architecture Score: 3/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ❌ | Direct DbContext access, inline business logic |
| DTOs | ⚠️ | In API Layer, should be in Application Layer |
| Commands | ❌ | Not implemented |
| Queries | ❌ | Not implemented |
| Handlers | ❌ | Not implemented |
| Validators | ❌ | Not implemented |
| Repository | ❌ | Not implemented |
| DbContext Direct Access | ❌ | Controller accesses AppDbContext directly |
| Tenant Filter | ⚠️ | Manual filtering via TenantUserResolver |
| Branch Filter | ✅ | Implemented in queries |
| Soft Delete | ❌ | Missing in stock balances query (security risk) |
| Sales Integration | ⚠️ | SaleCompletionService uses StockBalance/StockMovement directly |

---

## Controller Analysis

### File: `StockController.cs`
**Location:** `backend/src/OticaSaas.Api/Controllers/StockController.cs`  
**Size:** 293 lines  
**Constructor:** Injects AppDbContext directly (violation)

### Endpoints

| Method | Route | Purpose | DbContext Access | Business Logic |
|--------|-------|---------|------------------|----------------|
| GET | `/stock` | List products (not stock-specific) | ✅ Direct | Filter logic inline |
| GET | `/stock/{id}` | Get product by ID (not stock-specific) | ✅ Direct | None |
| GET | `/stock/balances` | List stock balances | ✅ Direct | No soft delete filter |
| GET | `/stock/movements` | List stock movements | ✅ Direct | Filter logic inline |
| POST | `/stock/adjustments` | Create manual adjustment | ✅ Direct | Balance creation, adjustment calculation inline |

### Methods Accessing DbContext

All 5 methods access `AppDbContext` directly:

1. **List (GET /stock)** - Lines 24-81
   - Direct query: `_dbContext.Products.AsNoTracking()`
   - Manual tenant filtering: `p.TenantId == tenantId && p.DeletedAt == null`
   - Inline filter logic (status, categoryId, brandId, search)
   - **Note:** This endpoint lists Products, not Stock - should be in ProductsController

2. **Get (GET /stock/{id})** - Lines 84-102
   - Direct query: `_dbContext.Products.AsNoTracking()`
   - Manual tenant filtering: `p.Id == id && p.TenantId == tenantId && p.DeletedAt == null`
   - **Note:** This endpoint gets Product, not Stock - should be in ProductsController

3. **GetBalances (GET /stock/balances)** - Lines 104-149
   - Direct query: `_dbContext.StockBalances.AsNoTracking()`
   - Manual tenant filtering: `sb.TenantId == tenantId`
   - **SECURITY RISK:** No soft delete filter (`sb.DeletedAt == null`)
   - Inline filter logic (branchId, productId)

4. **GetMovements (GET /stock/movements)** - Lines 151-214
   - Direct query: `_dbContext.StockMovements.AsNoTracking()`
   - Manual tenant filtering: `sm.TenantId == tenantId`
   - **SECURITY RISK:** No soft delete filter (`sm.DeletedAt == null`)
   - Inline filter logic (branchId, productId, movementType, startDate, endDate)

5. **CreateAdjustment (POST /stock/adjustments)** - Lines 216-283
   - Direct query: `_dbContext.StockBalances.FirstOrDefaultAsync()`
   - Direct add: `_dbContext.StockBalances.Add(stockBalance)`
   - Direct add: `_dbContext.StockMovements.Add(movement)`
   - Direct save: `await _dbContext.SaveChangesAsync()`
   - **Business Logic Inline:**
     - Stock balance creation if not exists
     - Adjustment calculation: `quantityDelta = request.NewQuantity - quantityBefore`
     - Stock movement creation with all fields

---

## Business Logic in Controller

### Stock Balance Creation Logic

**Location:** Lines 228-251 (CreateAdjustment)

```csharp
// Obter ou criar stock balance
var stockBalance = await _dbContext.StockBalances
    .FirstOrDefaultAsync(sb => sb.BranchId == request.BranchId && sb.ProductId == request.ProductId && sb.TenantId == tenantId, cancellationToken);

if (stockBalance == null)
{
    // Criar balance se não existir
    stockBalance = new StockBalance
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        BranchId = request.BranchId,
        ProductId = request.ProductId,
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
```

**Issue:** Business logic should be in Application Layer (Handler)

---

### Adjustment Calculation Logic

**Location:** Lines 253-278 (CreateAdjustment)

```csharp
var quantityBefore = stockBalance.PhysicalQty;
var quantityDelta = request.NewQuantity - quantityBefore;
stockBalance.PhysicalQty = request.NewQuantity;
stockBalance.UpdatedAt = DateTimeOffset.UtcNow;

// Criar movimento de ajuste
var movement = new StockMovement
{
    Id = Guid.NewGuid(),
    TenantId = tenantId,
    BranchId = request.BranchId,
    ProductId = request.ProductId,
    QuantityDelta = quantityDelta,
    QuantityBefore = quantityBefore,
    QuantityAfter = request.NewQuantity,
    MovementType = "adjustment",
    ReferenceType = "manual_adjustment",
    ReferenceId = null,
    Reason = request.Reason,
    Notes = request.Notes,
    UserId = Guid.Parse(userId),
    Status = "posted",
    CreatedAt = DateTimeOffset.UtcNow,
    UpdatedAt = DateTimeOffset.UtcNow
};
_dbContext.StockMovements.Add(movement);
```

**Issue:** Business logic should be in Application Layer (Handler)

---

### Tenant Filtering

**Location:** All methods use `TenantUserResolver.GetTenantId(User, Request.Headers)`

```csharp
var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
```

**Issue:** Should use `ICurrentTenant` from Application/Common

---

## DTOs Analysis

### Current State

DTOs are defined in API Layer (incorrect location):

**StockBalanceDto.cs** - `backend/src/OticaSaas.Api/Contracts/Stock/StockBalanceDto.cs`
```csharp
public sealed class StockBalanceDto
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? Sku { get; set; }
    public string? Barcode { get; set; }
    public string? BrandName { get; set; }
    public string? CategoryName { get; set; }
    public decimal? Price { get; set; }
    public Guid? BranchId { get; set; }
    public string? BranchName { get; set; }
    public decimal PhysicalQty { get; set; }
    public decimal ReservedQty { get; set; }
    public decimal InTransferQty { get; set; }
    public decimal InConditionalQty { get; set; }
    public decimal BlockedQty { get; set; }
    public decimal ConsignedQty { get; set; }
    public decimal AvailableQty { get; set; }
    public decimal? AverageCost { get; set; }
    public decimal? TotalValue { get; set; }
    public string Status { get; set; } = "active";
}
```

**StockMovementDto.cs** - `backend/src/OticaSaas.Api/Contracts/Stock/StockMovementDto.cs`
```csharp
public sealed class StockMovementDto
{
    public Guid Id { get; set; }
    public Guid BranchId { get; set; }
    public string? BranchName { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? Sku { get; set; }
    public decimal QuantityDelta { get; set; }
    public decimal QuantityBefore { get; set; }
    public decimal QuantityAfter { get; set; }
    public string MovementType { get; set; } = string.Empty;
    public string? ReferenceType { get; set; }
    public Guid? ReferenceId { get; set; }
    public string? Origin { get; set; }
    public string? Reason { get; set; }
    public string? Notes { get; set; }
    public Guid? UserId { get; set; }
    public string? UserName { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string Status { get; set; } = "active";
}
```

**CreateAdjustmentRequest** - Inline in controller (lines 286-292)
```csharp
public record CreateAdjustmentRequest(
    Guid BranchId,
    Guid ProductId,
    decimal NewQuantity,
    string Reason,
    string? Notes
);
```

**Issue:** DTOs should be in Application Layer, not API Layer

---

## Domain Entities

### StockBalance.cs

**Location:** `backend/src/OticaSaas.Domain/Entities/StockBalance.cs`  
**Base:** `AuditableEntity` (has TenantId, CreatedAt, UpdatedAt, DeletedAt)

**Fields:**
- `Guid BranchId`
- `Guid ProductId`
- `decimal PhysicalQty`
- `decimal ReservedQty`
- `decimal InTransferQty`
- `decimal InConditionalQty`
- `decimal BlockedQty`
- `decimal ConsignedQty`
- `string Status` (default: "active")

**Navigation Properties:**
- `Branch? Branch`
- `Product? Product`

---

### StockMovement.cs

**Location:** `backend/src/OticaSaas.Domain/Entities/StockMovement.cs`  
**Base:** `AuditableEntity` (has TenantId, CreatedAt, UpdatedAt, DeletedAt)

**Fields:**
- `Guid BranchId`
- `Guid ProductId`
- `decimal QuantityDelta`
- `decimal QuantityBefore`
- `decimal QuantityAfter`
- `string MovementType` (default: string.Empty)
- `string? ReferenceType`
- `Guid? ReferenceId`
- `string? Reason`
- `string? Notes`
- `Guid? UserId`
- `string Status` (default: "posted")

**Navigation Properties:**
- `Branch? Branch`
- `Product? Product`

---

## Sales Integration Analysis

### SaleCompletionService.cs

**Location:** `backend/src/OticaSaas.Api/Services/SaleCompletionService.cs`

**Direct DbContext Usage:**
- Line 258: `await _dbContext.StockBalances.FromSqlInterpolated($@"SELECT * FROM stock_balances WHERE tenant_id = {tenantId} AND branch_id = {sale.BranchId} AND product_id = {line.ProductId} FOR UPDATE")`
- Line 284: `_dbContext.StockMovements.Add(new StockMovement { ... })`

**Purpose:** Automatic stock deduction when sales are completed

**Critical Requirement:** This integration MUST NOT be broken. Sales module will be refactored in a future sprint (Sprint 8).

**Risk:** If StockController refactoring breaks the DbContext usage pattern, SaleCompletionService may fail.

---

## Security Issues

### Missing Soft Delete Filter

**Issue:** Stock balances and stock movements queries do not filter by `DeletedAt`

**Location:**
- Line 122 (GetBalances): `.Where(sb => sb.TenantId == tenantId)` - Missing `&& sb.DeletedAt == null`
- Line 172 (GetMovements): `.Where(sm => sm.TenantId == tenantId)` - Missing `&& sm.DeletedAt == null`

**Risk:** Deleted stock balances and movements could be visible in queries, causing data leakage and incorrect calculations.

**Severity:** HIGH

**Fix Required:** Add soft delete filter to all stock queries in repository.

---

## Complex Queries

### Stock Balances with Branch/Product Filter (GET /stock/balances)

**Location:** Lines 104-149

```csharp
var query = _dbContext.StockBalances
    .AsNoTracking()
    .Include(sb => sb.Branch)
    .Include(sb => sb.Product)
    .Where(sb => sb.TenantId == tenantId);

if (branchId.HasValue)
{
    query = query.Where(sb => sb.BranchId == branchId.Value);
}

if (productId.HasValue)
{
    query = query.Where(sb => sb.ProductId == productId.Value);
}
```

**Complexity:** Low  
**Issue:** Missing soft delete filter

---

### Stock Movements with Date Range Filter (GET /stock/movements)

**Location:** Lines 151-214

```csharp
var query = _dbContext.StockMovements
    .AsNoTracking()
    .Include(sm => sm.Branch)
    .Include(sm => sm.Product)
    .Where(sm => sm.TenantId == tenantId);

if (branchId.HasValue)
{
    query = query.Where(sm => sm.BranchId == branchId.Value);
}

if (productId.HasValue)
{
    query = query.Where(sm => sm.ProductId == productId.Value);
}

if (!string.IsNullOrWhiteSpace(movementType))
{
    query = query.Where(sm => sm.MovementType == movementType);
}

if (startDate.HasValue)
{
    query = query.Where(sm => sm.CreatedAt >= startDate.Value);
}

if (endDate.HasValue)
{
    query = query.Where(sm => sm.CreatedAt <= endDate.Value);
}
```

**Complexity:** Medium  
**Issue:** Missing soft delete filter

---

## Priority Targets for Refactoring

### High Priority (Must Migrate First)

1. **Soft Delete Filter**
   - **Current:** Missing in stock balances and movements queries
   - **Target:** Add `&& DeletedAt == null` to all repository query methods
   - **Impact:** Security fix, prevents data leakage
   - **Severity:** HIGH

2. **Stock Balance Creation Logic**
   - **Current:** Inline in controller (lines 228-251)
   - **Target:** Move to Handler
   - **Impact:** Affects CreateAdjustment endpoint

3. **Adjustment Calculation Logic**
   - **Current:** Inline in controller (lines 253-278)
   - **Target:** Move to Handler
   - **Impact:** Affects CreateAdjustment endpoint

4. **Tenant Filtering**
   - **Current:** Manual via TenantUserResolver
   - **Target:** Use ICurrentTenant from Application/Common
   - **Impact:** All endpoints

5. **DTOs Location**
   - **Current:** In API Layer
   - **Target:** Move to Application Layer
   - **Impact:** All endpoints

---

### Medium Priority

6. **Direct DbContext Access**
   - **Current:** All methods access AppDbContext directly
   - **Target:** Create StockRepository
   - **Impact:** All endpoints

7. **Filter Logic**
   - **Current:** Inline in List, GetBalances, GetMovements endpoints
   - **Target:** Move to Query Handlers
   - **Impact:** Multiple endpoints

---

### Low Priority (Future Sprints)

8. **Products Endpoints**
   - **Current:** GET /stock and GET /stock/{id} list Products, not Stock
   - **Target:** Move to ProductsController (future sprint)
   - **Impact:** Stock module scope

9. **SaleCompletionService Integration**
   - **Current:** Direct DbContext usage
   - **Target:** Refactor with Repository pattern (Sprint 8 - Sales)
   - **Impact:** Sales module

---

## Refactoring Strategy

### Phase 1: Core Stock CRUD (Sprint 7)

**Scope:**
- Create StockRepository with tenant/branch filter and soft delete filter
- Create DTOs in Application Layer (StockBalanceDto, StockMovementDto, CreateAdjustmentDto)
- Create Commands (CreateAdjustmentCommand)
- Create Queries (ListStockBalancesQuery, ListStockMovementsQuery)
- Create Handlers (CreateAdjustmentCommandHandler, ListStockBalancesQueryHandler, ListStockMovementsQueryHandler)
- Create Validators (CreateAdjustmentValidator)
- Apply model binder workaround to POST endpoint
- Add soft delete filter to repository
- Update controller to use ICommandDispatcher/IQueryDispatcher
- **DO NOT** refactor Products endpoints (GET /stock, GET /stock/{id}) - move to future sprint
- **DO NOT** touch SaleCompletionService - will be refactored in Sprint 8

**Expected Outcome:**
- Architecture Score: 3/10 → 9/10
- Security fix: Soft delete filter added
- No regression in functionality
- Sales integration preserved
- Tenant/branch isolation preserved

---

### Phase 2: Products Endpoints Migration (Future Sprint)

**Scope:**
- Move GET /stock and GET /stock/{id} to ProductsController
- Refactor Products module following same pattern

---

### Phase 3: Sales Integration (Sprint 8)

**Scope:**
- Refactor SaleCompletionService to use StockRepository
- Ensure automatic stock deduction continues to work

---

## Dependencies

### Upstream Dependencies (What Stock Depends On)

- Tenant (TenantId)
- Branch (BranchId)
- Product (ProductId)

### Downstream Dependencies (What Depends on Stock)

- Sales (via SaleCompletionService for automatic stock deduction)
- Dashboard (for stock metrics)

---

## Risk Assessment

### High Risk Areas

1. **Soft Delete Filter Missing**
   - **Risk:** Deleted records could be visible, causing data leakage
   - **Mitigation:** Add soft delete filter to all repository query methods
   - **Severity:** HIGH

2. **Sales Integration**
   - **Risk:** Breaking SaleCompletionService could break automatic stock deduction
   - **Mitigation:** Do not refactor SaleCompletionService in this sprint; preserve DbContext usage pattern
   - **Severity:** MEDIUM

3. **Stock Balance Creation Logic**
   - **Risk:** Breaking balance creation could cause adjustment failures
   - **Mitigation:** Preserve exact logic, move to handler
   - **Severity:** MEDIUM

### Medium Risk Areas

4. **Adjustment Calculation**
   - **Risk:** Changing calculation could cause incorrect stock levels
   - **Mitigation:** Preserve exact logic, move to handler
   - **Severity:** MEDIUM

5. **DTOs**
   - **Risk:** Changing DTO structure could break frontend
   - **Mitigation:** Keep DTO structure identical, only move location
   - **Severity:** LOW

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
| Sales integration preserved | ✅ Yes | ✅ Yes | ✅ |
| Soft delete in queries | ❌ No | ✅ Yes | ❌ |

---

## Success Criteria for Sprint 7

### Functional Requirements
- ✅ Build successful (0 errors)
- ✅ Stock balances endpoint working (GET /stock/balances)
- ✅ Stock movements endpoint working (GET /stock/movements)
- ✅ Manual adjustment endpoint working (POST /stock/adjustments)
- ✅ Tenant/branch isolation preserved
- ✅ Soft delete filter added (security fix)
- ✅ No regression in existing functionality
- ✅ Sales integration preserved (automatic stock deduction)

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
- ✅ No inline business logic in controller
- ✅ No direct DbContext access in controller

### Quality Requirements
- ✅ Architecture Score ≥ 9.0/10
- ✅ Code follows CustomerGroups/Profissões pattern
- ✅ No inline business logic in controller
- ✅ No direct DbContext access in controller
- ✅ Security fix: Soft delete filter in all queries

---

## Estimated Effort

### Phase 1: Core Stock CRUD (Sprint 7)

| Task | Estimated Effort |
|------|------------------|
| Create StockRepository with tenant/branch/soft delete filters | 2 hours |
| Move DTOs to Application Layer | 1 hour |
| Create Commands (CreateAdjustmentCommand) | 0.5 hours |
| Create Queries (ListStockBalancesQuery, ListStockMovementsQuery) | 1 hour |
| Create Handlers (3 handlers) | 3 hours |
| Create Validators (CreateAdjustmentValidator) | 1 hour |
| Update Controller (remove Products endpoints, apply pattern) | 2 hours |
| Apply model binder workaround | 0.5 hours |
| Testing | 2 hours |
| Build verification | 0.5 hours |
| Documentation | 1 hour |
| **Total** | **14.5 hours** |

---

## Next Steps

1. ✅ **Generate this assessment document** (COMPLETED)
2. **Review with user** to confirm scope and priorities
3. **Begin refactoring** following CustomerGroups/Profissões pattern
4. **Focus on security fix:** Add soft delete filter to repository
5. **Preserve Sales integration:** Do not touch SaleCompletionService
6. **Test thoroughly** before considering complete
7. **Generate Sprint 7 report** with before/after comparison

---

## Conclusion

The Stock module is currently at **3/10** architecture compliance due to direct DbContext access, inline business logic, and missing architectural layers. However, the business logic is well-defined and the module has clear boundaries, making it a good candidate for refactoring.

**Key Takeaways:**
- **CRITICAL SECURITY ISSUE:** Missing soft delete filter in stock queries must be fixed
- Stock balance creation and adjustment calculation are the most critical pieces to preserve
- Tenant/branch isolation must be maintained
- Sales integration via SaleCompletionService must NOT be broken (will be refactored in Sprint 8)
- Products endpoints in StockController should be moved to ProductsController (future sprint)
- The refactoring follows a proven pattern (CustomerGroups/Profissões/Customers)
- Related services (SaleCompletionService) can be refactored in future sprints

**Expected Outcome:** After Sprint 7, Stock should reach **9/10** architecture compliance, significantly improving the global architecture score from **8.1-8.4** to **8.5-8.8**.

**Special Attention:** Stock is tightly integrated with Sales. This refactoring focuses only on StockController and Application Layer. SaleCompletionService will be refactored in Sprint 8 when Sales module is refactored.
