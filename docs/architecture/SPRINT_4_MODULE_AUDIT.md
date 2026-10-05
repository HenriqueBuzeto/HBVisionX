# Sprint 4 - Architectural Module Audit Report

## Overview
**Sprint:** 4  
**Date:** 2026-06-01  
**Status:** ✅ Completed  
**Objective:** Audit all remaining modules to identify implementation status and architectural compliance

## Scope
**Modules Already Validated (Sprints 1-3):**
- Conventions ✅ (10.0/10)
- Profissões ✅ (10.0/10)
- Origins ✅ (10.0/10)
- CustomerTags ✅ (10.0/10)

**Modules Audited (Sprint 4):**
- CustomerGroups
- CustomerBlocks
- CustomerCreditLimits
- CustomerAgreements
- PaymentConditions
- DiscountTables
- Suppliers
- Laboratories
- Insurances
- Sales
- Stock
- Fiscal
- Finance
- CRM
- Settings
- Users/RBAC
- Billing
- Customers
- Branches
- Dashboard
- Auth

## Audit Criteria

For each module, the following aspects were evaluated:
- Controller exists?
- DTOs exist?
- Commands exist?
- Queries exist?
- Handlers exist?
- Validators exist?
- Repository exists?
- Controller accesses DbContext directly?
- Service in API accesses DbContext directly?
- Uses tenant filter?
- Uses soft delete?
- Main endpoints exist?
- Estimated architectural score (0-10)

## Module Audit Results

### 1. CustomerGroups
**Status:** ✅ Fully Implemented (Ready for minor refactoring)  
**Controller:** `CustomerGroupsController.cs`  
**Architecture Score:** 9/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ✅ | Uses ICommandDispatcher/IQueryDispatcher |
| DTOs | ✅ | CreateCustomerGroupDto, UpdateCustomerGroupDto, CustomerGroupDto |
| Commands | ✅ | Create, Update, Delete commands |
| Queries | ✅ | List, GetById queries |
| Handlers | ✅ | Command and Query handlers |
| Validators | ✅ | Create, Update validators |
| Repository | ✅ | CustomerGroupRepository exists |
| DbContext Direct Access | ❌ | Uses dispatcher (correct) |
| Tenant Filter | ✅ | Applied in repository |
| Soft Delete | ✅ | Implemented |
| Endpoints | ✅ | GET, POST, PUT, DELETE complete |
| HTTP Standards | ⚠️ | Uses CreatedAtAction/NoContent (needs model binder workaround) |

**Main Violations:**
- Missing manual JSON deserialization workaround (like Origins/CustomerTags)

**Recommendation:** Minor refactoring to apply model binder workaround. Ready for Sprint 5.

---

### 2. CustomerBlocks
**Status:** ❌ Not Implemented (Stub only)  
**Controller:** `CustomerBlocksController.cs`  
**Architecture Score:** 1/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ⚠️ | Empty, injects DbContext directly |
| DTOs | ❌ | None |
| Commands | ❌ | None |
| Queries | ❌ | None |
| Handlers | ❌ | None |
| Validators | ❌ | None |
| Repository | ❌ | None |
| DbContext Direct Access | ❌ | Injects DbContext but no endpoints |
| Tenant Filter | ❌ | N/A |
| Soft Delete | ❌ | N/A |
| Endpoints | ❌ | None implemented |
| Domain Entity | ✅ | CustomerBlock exists |

**Main Violations:**
- No Application layer
- No Repository
- Controller is empty stub
- No endpoints

**Recommendation:** Backlog functional implementation. Not ready for architectural refactoring.

---

### 3. CustomerCreditLimits
**Status:** ❌ Not Implemented (Stub only)  
**Controller:** `CustomerCreditLimitsController.cs`  
**Architecture Score:** 1/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ⚠️ | Empty, injects DbContext directly |
| DTOs | ❌ | None |
| Commands | ❌ | None |
| Queries | ❌ | None |
| Handlers | ❌ | None |
| Validators | ❌ | None |
| Repository | ❌ | None |
| DbContext Direct Access | ❌ | Injects DbContext but no endpoints |
| Tenant Filter | ❌ | N/A |
| Soft Delete | ❌ | N/A |
| Endpoints | ❌ | None implemented |
| Domain Entity | ✅ | CustomerCreditLimit exists |

**Main Violations:**
- No Application layer
- No Repository
- Controller is empty stub
- No endpoints

**Recommendation:** Backlog functional implementation. Not ready for architectural refactoring.

---

### 4. CustomerAgreements
**Status:** ❌ Not Implemented (Stub only)  
**Controller:** `CustomerAgreementsController.cs`  
**Architecture Score:** 1/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ⚠️ | Empty, injects DbContext directly |
| DTOs | ❌ | None |
| Commands | ❌ | None |
| Queries | ❌ | None |
| Handlers | ❌ | None |
| Validators | ❌ | None |
| Repository | ❌ | None |
| DbContext Direct Access | ❌ | Injects DbContext but no endpoints |
| Tenant Filter | ❌ | N/A |
| Soft Delete | ❌ | N/A |
| Endpoints | ❌ | None implemented |
| Domain Entity | ✅ | CustomerAgreement, CustomerAgreementLink exist |

**Main Violations:**
- No Application layer
- No Repository
- Controller is empty stub
- No endpoints

**Recommendation:** Backlog functional implementation. Not ready for architectural refactoring.

---

### 5. PaymentConditions
**Status:** ❌ Not Implemented  
**Controller:** Not found  
**Architecture Score:** 0/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ❌ | Does not exist |
| DTOs | ❌ | None |
| Commands | ❌ | None |
| Queries | ❌ | None |
| Handlers | ❌ | None |
| Validators | ❌ | None |
| Repository | ❌ | None |
| Domain Entity | ❌ | Not found |

**Main Violations:**
- No controller
- No domain entity
- No implementation at all

**Recommendation:** Backlog functional implementation. Not ready for architectural refactoring.

---

### 6. DiscountTables
**Status:** ❌ Not Implemented (Stub only)  
**Controller:** `DiscountTablesController.cs`  
**Architecture Score:** 1/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ⚠️ | Empty, injects DbContext directly |
| DTOs | ❌ | None |
| Commands | ❌ | None |
| Queries | ❌ | None |
| Handlers | ❌ | None |
| Validators | ❌ | None |
| Repository | ❌ | None |
| DbContext Direct Access | ❌ | Injects DbContext but no endpoints |
| Tenant Filter | ❌ | N/A |
| Soft Delete | ❌ | N/A |
| Endpoints | ❌ | None implemented |
| Domain Entity | ✅ | DiscountTable, DiscountTableRule exist |

**Main Violations:**
- No Application layer
- No Repository
- Controller is empty stub
- No endpoints

**Recommendation:** Backlog functional implementation. Not ready for architectural refactoring.

---

### 7. Suppliers
**Status:** ❌ Not Implemented (Domain entity only)  
**Controller:** Not found  
**Architecture Score:** 1/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ❌ | Does not exist |
| DTOs | ❌ | None |
| Commands | ❌ | None |
| Queries | ❌ | None |
| Handlers | ❌ | None |
| Validators | ❌ | None |
| Repository | ❌ | None |
| Domain Entity | ✅ | Supplier exists |

**Main Violations:**
- No controller
- No Application layer
- No Repository
- Domain entity exists but no API

**Recommendation:** Backlog functional implementation. Not ready for architectural refactoring.

---

### 8. Laboratories
**Status:** ❌ Not Implemented (Domain entity only)  
**Controller:** Not found  
**Architecture Score:** 1/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ❌ | Does not exist |
| DTOs | ❌ | None |
| Commands | ❌ | None |
| Queries | ❌ | None |
| Handlers | ❌ | None |
| Validators | ❌ | None |
| Repository | ❌ | None |
| Domain Entity | ✅ | Laboratory exists |

**Main Violations:**
- No controller
- No Application layer
- No Repository
- Domain entity exists but no API

**Recommendation:** Backlog functional implementation. Not ready for architectural refactoring.

---

### 9. Insurances
**Status:** ❌ Not Implemented (Domain entity only)  
**Controller:** Not found  
**Architecture Score:** 1/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ❌ | Does not exist |
| DTOs | ❌ | None |
| Commands | ❌ | None |
| Queries | ❌ | None |
| Handlers | ❌ | None |
| Validators | ❌ | None |
| Repository | ❌ | None |
| Domain Entity | ✅ | Insurance exists |

**Main Violations:**
- No controller
- No Application layer
- No Repository
- Domain entity exists but no API

**Recommendation:** Backlog functional implementation. Not ready for architectural refactoring.

---

### 10. Sales
**Status:** ❌ Implemented with Heavy Controller (Needs major refactoring)  
**Controller:** `SalesController.cs`  
**Architecture Score:** 2/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ❌ | Heavy logic, accesses DbContext directly |
| DTOs | ⚠️ | Inline records (CreateDraftRequest, etc.) |
| Commands | ❌ | None |
| Queries | ❌ | None |
| Handlers | ❌ | None |
| Validators | ❌ | None |
| Repository | ❌ | None |
| DbContext Direct Access | ❌ | Direct access with heavy business logic |
| Tenant Filter | ✅ | Applied in queries |
| Soft Delete | ❌ | Not used |
| Endpoints | ✅ | GET, POST (draft), POST (items), POST (payments), POST (complete) |
| Domain Entities | ✅ | Sale, SaleItem, SalePayment, SaleIdempotency exist |

**Main Violations:**
- Direct DbContext access
- Heavy business logic in controller (stock deduction, validation)
- No Application layer
- No Repository
- No Commands/Queries
- No Validators
- Inline DTOs instead of proper Application layer

**Recommendation:** HIGH PRIORITY for architectural refactoring. Critical module with complex business logic that should be in Handlers.

---

### 11. Stock
**Status:** ❌ Implemented with Heavy Controller (Needs major refactoring)  
**Controller:** `StockController.cs`  
**Architecture Score:** 2/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ❌ | Heavy logic, accesses DbContext directly |
| DTOs | ⚠️ | Inline record (CreateAdjustmentRequest) |
| Commands | ❌ | None |
| Queries | ❌ | None |
| Handlers | ❌ | None |
| Validators | ❌ | None |
| Repository | ❌ | None |
| DbContext Direct Access | ❌ | Direct access with business logic |
| Tenant Filter | ✅ | Applied in queries |
| Soft Delete | ✅ | Used in queries (DeletedAt) |
| Endpoints | ✅ | GET (list), GET (balances), GET (movements), POST (adjustments) |
| Domain Entities | ✅ | StockBalance, StockMovement, StockAdjustment exist |

**Main Violations:**
- Direct DbContext access
- Business logic in controller (stock adjustment calculation)
- No Application layer
- No Repository
- No Commands/Queries
- No Validators
- Inline DTOs

**Recommendation:** HIGH PRIORITY for architectural refactoring. Critical module with business logic.

---

### 12. Fiscal
**Status:** ❌ Implemented with Direct DbContext (Needs refactoring)  
**Controller:** `FiscalDocumentsController.cs`  
**Architecture Score:** 3/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ❌ | Accesses DbContext directly |
| DTOs | ❌ | Returns domain entities directly |
| Commands | ❌ | None |
| Queries | ❌ | None |
| Handlers | ❌ | None |
| Validators | ❌ | None |
| Repository | ❌ | None |
| DbContext Direct Access | ❌ | Direct access |
| Tenant Filter | ✅ | Applied in queries |
| Soft Delete | ❌ | Not used |
| Endpoints | ✅ | GET (list), GET (by id) |
| Domain Entities | ✅ | FiscalDocument, FiscalEvent, FiscalJob, etc. exist |

**Main Violations:**
- Direct DbContext access
- Returns domain entities instead of DTOs
- No Application layer
- No Repository
- No Commands/Queries

**Recommendation:** Medium priority for architectural refactoring. Less complex than Sales/Stock.

---

### 13. Finance
**Status:** ❌ Implemented with Direct DbContext (Needs refactoring)  
**Controller:** `FinanceSubscriptionsController.cs`  
**Architecture Score:** 3/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ❌ | Accesses DbContext directly |
| DTOs | ⚠️ | Inline record (UpdateSubscriptionRequest) |
| Commands | ❌ | None |
| Queries | ❌ | None |
| Handlers | ❌ | None |
| Validators | ❌ | None |
| Repository | ❌ | None |
| DbContext Direct Access | ❌ | Direct access |
| Tenant Filter | ✅ | Applied in queries |
| Soft Delete | ❌ | Not used |
| Endpoints | ✅ | GET, PUT, POST (cancel) |
| Domain Entity | ✅ | Subscription exists |

**Main Violations:**
- Direct DbContext access
- Inline DTOs
- No Application layer
- No Repository
- No Commands/Queries

**Recommendation:** Medium priority for architectural refactoring. Simpler than Sales/Stock.

---

### 14. CRM
**Status:** ❌ Implemented with Direct DbContext (Needs refactoring)  
**Controller:** `CrmController.cs`  
**Architecture Score:** 3/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ❌ | Accesses DbContext directly |
| DTOs | ❌ | Returns domain entities directly |
| Commands | ❌ | None |
| Queries | ❌ | None |
| Handlers | ❌ | None |
| Validators | ❌ | None |
| Repository | ❌ | None |
| DbContext Direct Access | ❌ | Direct access |
| Tenant Filter | ✅ | Applied in queries |
| Soft Delete | ✅ | Used in queries (DeletedAt) |
| Endpoints | ✅ | GET (dashboard), GET (conversations), GET (campaigns), GET (segments) |
| Domain Entities | ✅ | CrmCampaign, CrmWorkflow, etc. exist |

**Main Violations:**
- Direct DbContext access
- Returns domain entities instead of DTOs
- No Application layer
- No Repository
- No Commands/Queries

**Recommendation:** Medium priority for architectural refactoring. Read-only operations.

---

### 15. Settings
**Status:** ❌ Implemented with Direct DbContext (Needs refactoring)  
**Controller:** `SettingsCompanyController.cs`  
**Architecture Score:** 3/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ❌ | Accesses DbContext directly |
| DTOs | ⚠️ | Inline record (UpdateCompanySettingsRequest) |
| Commands | ❌ | None |
| Queries | ❌ | None |
| Handlers | ❌ | None |
| Validators | ❌ | None |
| Repository | ❌ | None |
| DbContext Direct Access | ❌ | Direct access |
| Tenant Filter | ✅ | Applied in queries |
| Soft Delete | ❌ | Not used |
| Endpoints | ✅ | GET, PUT |
| Domain Entity | ✅ | Tenant exists |

**Main Violations:**
- Direct DbContext access
- Inline DTOs
- No Application layer
- No Repository
- No Commands/Queries

**Recommendation:** Medium priority for architectural refactoring. Simple CRUD.

---

### 16. Users/RBAC
**Status:** ❌ Implemented with Direct DbContext (Needs refactoring)  
**Controller:** `UsersController.cs`  
**Architecture Score:** 3/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ❌ | Accesses DbContext directly |
| DTOs | ⚠️ | Inline records (CreateUserRequest, UpdateUserRequest) |
| Commands | ❌ | None |
| Queries | ❌ | None |
| Handlers | ❌ | None |
| Validators | ❌ | None |
| Repository | ❌ | None |
| DbContext Direct Access | ❌ | Direct access |
| Tenant Filter | ✅ | Applied in queries |
| Soft Delete | ✅ | Used (DeletedAt) |
| Endpoints | ✅ | GET, POST, PUT, DELETE |
| Domain Entity | ✅ | User exists |

**Main Violations:**
- Direct DbContext access
- Inline DTOs
- No Application layer
- No Repository
- No Commands/Queries
- Business logic in controller (CPF normalization, uniqueness check)

**Recommendation:** Medium priority for architectural refactoring. Important RBAC module.

---

### 17. Billing
**Status:** ❌ Partially Implemented (FinanceSubscriptionsController)  
**Controller:** `FinanceSubscriptionsController.cs`  
**Architecture Score:** 3/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ❌ | Accesses DbContext directly |
| DTOs | ⚠️ | Inline record (UpdateSubscriptionRequest) |
| Commands | ❌ | None |
| Queries | ❌ | None |
| Handlers | ❌ | None |
| Validators | ❌ | None |
| Repository | ❌ | None |
| DbContext Direct Access | ❌ | Direct access |
| Tenant Filter | ✅ | Applied in queries |
| Soft Delete | ❌ | Not used |
| Endpoints | ✅ | GET, PUT, POST (cancel) |
| Domain Entity | ✅ | Subscription exists |

**Main Violations:**
- Direct DbContext access
- Inline DTOs
- No Application layer
- No Repository
- No Commands/Queries

**Recommendation:** Medium priority for architectural refactoring. Part of Finance module.

---

### 18. Customers
**Status:** ❌ Implemented with Direct DbContext (Needs refactoring)  
**Controller:** `CustomersController.cs`  
**Architecture Score:** 3/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ❌ | Accesses DbContext directly |
| DTOs | ⚠️ | Inline records + CustomerDto in Contracts |
| Commands | ❌ | None |
| Queries | ❌ | None |
| Handlers | ❌ | None |
| Validators | ❌ | None |
| Repository | ❌ | None |
| DbContext Direct Access | ❌ | Direct access |
| Tenant Filter | ✅ | Applied in queries |
| Soft Delete | ✅ | Used (DeletedAt) |
| Endpoints | ✅ | GET, POST, PUT, DELETE |
| Domain Entity | ✅ | Customer exists |

**Main Violations:**
- Direct DbContext access
- Business logic in controller (CPF normalization, uniqueness check)
- Inline DTOs
- No Application layer
- No Repository
- No Commands/Queries

**Recommendation:** HIGH PRIORITY for architectural refactoring. Core module with business logic.

---

### 19. Branches
**Status:** ❌ Implemented with Direct DbContext (Needs refactoring)  
**Controller:** `BranchesController.cs`  
**Architecture Score:** 3/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ❌ | Accesses DbContext directly |
| DTOs | ⚠️ | Inline records + BranchListItemDto in Contracts |
| Commands | ❌ | None |
| Queries | ❌ | None |
| Handlers | ❌ | None |
| Validators | ❌ | None |
| Repository | ❌ | None |
| DbContext Direct Access | ❌ | Direct access |
| Tenant Filter | ✅ | Applied in queries |
| Soft Delete | ✅ | Used (DeletedAt) |
| Endpoints | ✅ | GET, POST, PUT, DELETE |
| Domain Entity | ✅ | Branch exists |

**Main Violations:**
- Direct DbContext access
- Inline DTOs
- No Application layer
- No Repository
- No Commands/Queries

**Recommendation:** Medium priority for architectural refactoring. Simple CRUD.

---

### 20. Dashboard
**Status:** ❌ Special Module (Complex read-only)  
**Controller:** `DashboardController.cs`  
**Architecture Score:** 2/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ❌ | Heavy logic, accesses DbContext directly |
| DTOs | ❌ | Returns anonymous objects |
| Commands | ❌ | N/A (read-only) |
| Queries | ❌ | None |
| Handlers | ❌ | None |
| Validators | ❌ | N/A |
| Repository | ❌ | None |
| DbContext Direct Access | ❌ | Direct access with complex aggregations |
| Tenant Filter | ✅ | Applied in all queries |
| Soft Delete | ✅ | Used where applicable |
| Endpoints | ✅ | GET (summary), GET (pending-orders), GET (financial-summary), GET (indicators) |

**Main Violations:**
- Direct DbContext access
- Complex aggregation logic in controller
- No Repository
- No Query layer
- Returns anonymous objects instead of DTOs

**Recommendation:** Special case. Consider creating dedicated DashboardQueryHandler with read-only repository pattern. Lower priority than Sales/Stock.

---

### 21. Auth
**Status:** ⚠️ Special Module (Authentication flow)  
**Controller:** `AuthController.cs`  
**Architecture Score:** 4/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ⚠️ | Special authentication flow, accesses DbContext directly |
| DTOs | ⚠️ | Inline records (LoginRequest, SignupV2Request, etc.) |
| Commands | ❌ | None |
| Queries | ❌ | None |
| Handlers | ❌ | None |
| Validators | ❌ | Inline validation (CNPJ validation, etc.) |
| Repository | ❌ | None |
| DbContext Direct Access | ❌ | Direct access (acceptable for auth) |
| Tenant Filter | ✅ | Applied where applicable |
| Soft Delete | ✅ | Used (DeletedAt) |
| Endpoints | ✅ | POST (login), POST (refresh), POST (logout), GET (me), POST (signup-v2) |

**Main Violations:**
- Direct DbContext access (acceptable for auth)
- Inline validation logic
- No Application layer
- No Commands/Queries

**Recommendation:** Special case. Authentication is a cross-cutting concern. May benefit from dedicated AuthService but direct DbContext access is acceptable for auth flows. Lower priority.

---

## Summary Table

| Module | Status | Score | Controller | App Layer | Repository | DbContext | Tenant | Soft Delete | Priority |
|--------|--------|-------|------------|-----------|------------|-----------|--------|------------|----------|
| CustomerGroups | ✅ Ready for minor refactoring | 9/10 | ✅ | ✅ | ✅ | ❌ | ✅ | ✅ | High |
| CustomerBlocks | ❌ Stub only | 1/10 | ⚠️ | ❌ | ❌ | ❌ | ❌ | ❌ | Backlog |
| CustomerCreditLimits | ❌ Stub only | 1/10 | ⚠️ | ❌ | ❌ | ❌ | ❌ | ❌ | Backlog |
| CustomerAgreements | ❌ Stub only | 1/10 | ⚠️ | ❌ | ❌ | ❌ | ❌ | ❌ | Backlog |
| PaymentConditions | ❌ Not implemented | 0/10 | ❌ | ❌ | ❌ | ❌ | ❌ | ❌ | Backlog |
| DiscountTables | ❌ Stub only | 1/10 | ⚠️ | ❌ | ❌ | ❌ | ❌ | ❌ | Backlog |
| Suppliers | ❌ Domain only | 1/10 | ❌ | ❌ | ❌ | ❌ | ❌ | ❌ | Backlog |
| Laboratories | ❌ Domain only | 1/10 | ❌ | ❌ | ❌ | ❌ | ❌ | ❌ | Backlog |
| Insurances | ❌ Domain only | 1/10 | ❌ | ❌ | ❌ | ❌ | ❌ | ❌ | Backlog |
| Sales | ❌ Heavy controller | 2/10 | ❌ | ❌ | ❌ | ❌ | ✅ | ❌ | **Critical** |
| Stock | ❌ Heavy controller | 2/10 | ❌ | ❌ | ❌ | ❌ | ✅ | ✅ | **Critical** |
| Fiscal | ❌ Direct DbContext | 3/10 | ❌ | ❌ | ❌ | ❌ | ✅ | ❌ | Medium |
| Finance | ❌ Direct DbContext | 3/10 | ❌ | ❌ | ❌ | ❌ | ✅ | ❌ | Medium |
| CRM | ❌ Direct DbContext | 3/10 | ❌ | ❌ | ❌ | ❌ | ✅ | ✅ | Medium |
| Settings | ❌ Direct DbContext | 3/10 | ❌ | ❌ | ❌ | ❌ | ✅ | ❌ | Medium |
| Users/RBAC | ❌ Direct DbContext | 3/10 | ❌ | ❌ | ❌ | ❌ | ✅ | ✅ | Medium |
| Billing | ❌ Direct DbContext | 3/10 | ❌ | ❌ | ❌ | ❌ | ✅ | ❌ | Medium |
| Customers | ❌ Direct DbContext | 3/10 | ❌ | ❌ | ❌ | ❌ | ✅ | ✅ | **High** |
| Branches | ❌ Direct DbContext | 3/10 | ❌ | ❌ | ❌ | ❌ | ✅ | ✅ | Medium |
| Dashboard | ❌ Special | 2/10 | ❌ | ❌ | ❌ | ❌ | ✅ | ✅ | Low |
| Auth | ⚠️ Special | 4/10 | ⚠️ | ❌ | ❌ | ⚠️ | ✅ | ✅ | Low |

## Recommendations for Next Sprints

### Sprint 5 - High Impact Modules
**Focus:** Modules with high business impact and manageable complexity

1. **CustomerGroups** (Minor refactoring - apply model binder workaround)
   - Estimated effort: 1-2 hours
   - Risk: Low
   - Impact: Medium

2. **Customers** (Major refactoring - move business logic to handlers)
   - Estimated effort: 8-12 hours
   - Risk: Medium
   - Impact: High (core module)

### Sprint 6 - Critical Business Logic
**Focus:** Modules with complex business logic in controllers

3. **Sales** (Major refactoring - move stock deduction, validation to handlers)
   - Estimated effort: 16-24 hours
   - Risk: High
   - Impact: Critical (core business module)

4. **Stock** (Major refactoring - move adjustment logic to handlers)
   - Estimated effort: 12-16 hours
   - Risk: High
   - Impact: Critical (core business module)

### Sprint 7 - Medium Priority Modules
**Focus:** Modules with simpler CRUD operations

5. **Branches** (Medium refactoring)
   - Estimated effort: 4-6 hours
   - Risk: Low
   - Impact: Medium

6. **Users/RBAC** (Medium refactoring)
   - Estimated effort: 6-8 hours
   - Risk: Medium
   - Impact: High (security module)

7. **Settings** (Medium refactoring)
   - Estimated effort: 4-6 hours
   - Risk: Low
   - Impact: Low

### Sprint 8 - Read-Only Modules
**Focus:** Modules with read-only operations

8. **CRM** (Medium refactoring)
   - Estimated effort: 4-6 hours
   - Risk: Low
   - Impact: Medium

9. **Fiscal** (Medium refactoring)
   - Estimated effort: 6-8 hours
   - Risk: Medium
   - Impact: Medium

10. **Finance** (Medium refactoring)
    - Estimated effort: 4-6 hours
    - Risk: Low
    - Impact: Medium

### Modules for Functional Backlog
The following modules need functional implementation before architectural refactoring:

- **CustomerBlocks** - Needs complete implementation
- **CustomerCreditLimits** - Needs complete implementation
- **CustomerAgreements** - Needs complete implementation
- **PaymentConditions** - Needs complete implementation (no domain entity)
- **DiscountTables** - Needs complete implementation
- **Suppliers** - Needs API implementation
- **Laboratories** - Needs API implementation
- **Insurances** - Needs API implementation

### Special Cases
- **Dashboard** - Consider dedicated QueryHandler pattern for read-only aggregations
- **Auth** - Acceptable as-is (authentication is a cross-cutting concern)

## Architectural Violations Summary

### Common Violations Across Modules

1. **Direct DbContext Access** (15 modules)
   - Sales, Stock, Fiscal, Finance, CRM, Settings, Users, Billing, Customers, Branches, Dashboard, Auth, etc.
   - Impact: Tight coupling, difficult to test, no separation of concerns

2. **No Application Layer** (15 modules)
   - Missing Commands, Queries, Handlers, Validators
   - Impact: Business logic in controllers, no reusability

3. **No Repository** (15 modules)
   - Direct DbContext access throughout
   - Impact: No data access abstraction, no centralized tenant/soft delete logic

4. **Inline DTOs** (8 modules)
   - DTOs defined inline in controller files
   - Impact: No separation of concerns, difficult to reuse

5. **Business Logic in Controllers** (4 modules)
   - Sales (stock deduction, validation)
   - Stock (adjustment calculation)
   - Customers (CPF normalization, uniqueness check)
   - Auth (CNPJ validation, signup flow)

## Risk Assessment

### High Risk Modules
- **Sales** - Complex business logic, critical to operations
- **Stock** - Complex business logic, critical to operations

### Medium Risk Modules
- **Customers** - Core module with business logic
- **Users/RBAC** - Security module
- **Fiscal** - Regulatory compliance

### Low Risk Modules
- **Branches** - Simple CRUD
- **Settings** - Simple CRUD
- **CRM** - Read-only operations
- **Finance** - Simple operations

## Conclusion

The audit revealed that **only 1 module (CustomerGroups)** is architecturally compliant and ready for minor refactoring. **2 modules (Sales, Stock)** are critical with heavy business logic in controllers requiring major refactoring. **15 modules** need architectural refactoring to move from direct DbContext access to the thin controller pattern. **8 modules** are stubs or domain-only and require functional implementation before architectural refactoring.

**Recommended Order for Next Sprints:**
1. Sprint 5: CustomerGroups (minor), Customers (major)
2. Sprint 6: Sales (major), Stock (major)
3. Sprint 7: Branches, Users/RBAC, Settings
4. Sprint 8: CRM, Fiscal, Finance

**Modules for Functional Backlog:**
CustomerBlocks, CustomerCreditLimits, CustomerAgreements, PaymentConditions, DiscountTables, Suppliers, Laboratories, Insurances
