# Customers Module Architecture Assessment

**Module:** Customers  
**Date:** 2026-06-01  
**Purpose:** Pre-refactoring analysis for Sprint 6  
**Current Architecture Score:** 3/10

---

## Executive Summary

The Customers module is one of the most critical business modules in the ERP, serving as the foundation for CRM, Sales, Finance, Convênios, Limites, Bloqueios, and LGPD. However, it currently has significant architectural debt with direct DbContext access, inline business logic, and missing Command/Query pattern implementation.

**Key Findings:**
- ❌ Direct DbContext access in controller (all methods)
- ❌ Inline CPF normalization and validation logic in controller
- ❌ Manual tenant filtering via TenantUserResolver
- ❌ Manual soft delete implementation
- ❌ No Command/Query pattern
- ❌ No Validators
- ❌ No Repository layer
- ❌ No Handler layer
- ❌ DTOs inline in controller file
- ⚠️ Related services also have direct DbContext access

---

## Module Overview

### Current Architecture Score: 3/10

| Aspect | Status | Notes |
|--------|--------|-------|
| Controller | ❌ | Direct DbContext access, inline business logic |
| DTOs | ⚠️ | Inline in controller file, should be separate |
| Commands | ❌ | Not implemented |
| Queries | ❌ | Not implemented |
| Handlers | ❌ | Not implemented |
| Validators | ❌ | Not implemented |
| Repository | ❌ | Not implemented |
| DbContext Direct Access | ❌ | Controller accesses AppDbContext directly |
| Tenant Filter | ⚠️ | Manual filtering via TenantUserResolver |
| Soft Delete | ⚠️ | Manual implementation (DeletedAt) |
| Main Endpoints | ✅ | All CRUD endpoints exist |

---

## Controller Analysis

### File: `CustomersController.cs`
**Location:** `backend/src/OticaSaas.Api/Controllers/CustomersController.cs`  
**Size:** 326 lines  
**Constructor:** Injects AppDbContext directly (violation)

### Endpoints

| Method | Route | Purpose | DbContext Access | Business Logic |
|--------|-------|---------|------------------|----------------|
| GET | `/customers` | List with pagination and search | ✅ Direct | Search logic inline |
| GET | `/customers/{id}` | Get by ID | ✅ Direct | None |
| POST | `/customers` | Create customer | ✅ Direct | CPF normalization, uniqueness validation inline |
| PUT | `/customers/{id}` | Update customer | ✅ Direct | CPF normalization, uniqueness validation inline |
| DELETE | `/customers/{id}` | Soft delete customer | ✅ Direct | Soft delete logic inline |

### Methods Accessing DbContext

All 5 methods access `AppDbContext` directly:

1. **List (GET /customers)** - Lines 37-78
   - Direct query: `_dbContext.Customers.AsNoTracking()`
   - Manual tenant filtering: `c.TenantId == tenantId && c.DeletedAt == null`
   - Inline search logic with ToLower()

2. **Get (GET /customers/{id})** - Lines 94-96
   - Direct query: `_dbContext.Customers.AsNoTracking()`
   - Manual tenant filtering: `c.Id == id && c.TenantId == tenantId && c.DeletedAt == null`

3. **Create (POST /customers)** - Lines 129-198
   - Direct query for CPF uniqueness check: `_dbContext.Customers.AnyAsync()`
   - Direct add: `_dbContext.Customers.Add(customer)`
   - Direct save: `await _dbContext.SaveChangesAsync()`

4. **Update (PUT /customers/{id})** - Lines 201-270
   - Direct query: `_dbContext.Customers.FirstOrDefaultAsync()`
   - Direct query for CPF uniqueness check: `_dbContext.Customers.AnyAsync()`
   - Direct save: `await _dbContext.SaveChangesAsync()`

5. **Delete (DELETE /customers/{id})** - Lines 273-291
   - Direct query: `_dbContext.Customers.FirstOrDefaultAsync()`
   - Manual soft delete: `customer.DeletedAt = DateTimeOffset.UtcNow`
   - Direct save: `await _dbContext.SaveChangesAsync()`

---

## Business Logic in Controller

### CPF Normalization Logic

**Location:** Lines 134-136 (Create) and 214-216 (Update)

```csharp
// Normalizar CPF
var normalizedCpf = !string.IsNullOrWhiteSpace(request.Cpf)
    ? System.Text.RegularExpressions.Regex.Replace(request.Cpf, @"\D", "")
    : null;
```

**Issue:** Business logic should be in Application Layer (Handler or Validator)

---

### CPF Uniqueness Validation

**Location:** Lines 138-148 (Create) and 218-228 (Update)

```csharp
// Verificar unicidade do CPF
if (normalizedCpf != null && normalizedCpf.Length == 11)
{
    var cpfExists = await _dbContext.Customers
        .AnyAsync(c => c.TenantId == tenantId && c.Cpf == normalizedCpf && c.DeletedAt == null, cancellationToken);

    if (cpfExists)
    {
        return BadRequest(new { message = "CPF já cadastrado neste tenant." });
    }
}
```

**Issue:** Business logic should be in Handler or Validator

---

### Tenant Filtering

**Location:** All methods use `TenantUserResolver.GetTenantId(User, Request.Headers)`

```csharp
var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
```

**Issue:** Should use `ICurrentTenant` from Application/Common

---

### Soft Delete Implementation

**Location:** Lines 279-286 (Delete)

```csharp
customer.DeletedAt = DateTimeOffset.UtcNow;
customer.UpdatedAt = DateTimeOffset.UtcNow;
```

**Issue:** Should use `ISoftDelete` pattern with repository

---

## DTOs Analysis

### Current State

DTOs are defined inline at the bottom of the controller file (lines 294-326):

```csharp
public record CreateCustomerRequest(
    string Name,
    string? Cpf,
    // ... 14 fields
);

public record UpdateCustomerRequest(
    string Name,
    string? Cpf,
    // ... 13 fields
);

public record CustomerDto
{
    // Defined inline in controller (lines 57-77)
}
```

**Issue:** DTOs should be in separate files under `Application/Modules/Customers/DTOs/`

---

## Related Entities

### Core Entity: Customer.cs

**Location:** `backend/src/OticaSaas.Domain/Entities/Customer.cs`  
**Base:** `AuditableEntity` (has TenantId, CreatedAt, UpdatedAt, DeletedAt)

**Fields:**
- `Guid? OriginBranchId`
- `string Name`
- `string? Cpf`
- `string? Rg`
- `DateOnly? BirthDate`
- `string? Gender`
- `string? Email`
- `string? Phone`
- `string? Whatsapp`
- `string? Address`
- `string[]? Tags`
- `string? Notes`
- `Guid? InsuranceId`
- `string? CustomerType`

**Navigation Properties:**
- `Insurance? Insurance`
- `ICollection<CustomerChangeRequest> ChangeRequests`
- `ICollection<CustomerTag> CustomerTags`

---

### Related Entities (Convênios/Dependentes/Limites/Bloqueios)

#### Convênios: Insurance.cs
**Location:** `backend/src/OticaSaas.Domain/Entities/Insurance.cs`  
**Purpose:** Convênios (Insurance plans)

**Fields:**
- `string Name`
- `string? Contact`
- `string? Address`
- `string[]? Tags`
- `string? Notes`

**Status:** ✅ Entity exists, no controller (stub)

---

#### Limites: CustomerCreditLimit.cs
**Location:** `backend/src/OticaSaas.Domain/Entities/CustomerCreditLimit.cs`  
**Purpose:** Credit limits per customer

**Fields:**
- `Guid CustomerId`
- `decimal CreditLimit`
- `bool AllowOverLimit`
- `bool RequiresApprovalOverLimit`
- `DateOnly? ReviewDate`
- `string RiskLevel`
- `bool Active`

**Status:** ✅ Entity exists, stub controller exists

---

#### Bloqueios: CustomerBlock.cs
**Location:** `backend/src/OticaSaas.Domain/Entities/CustomerBlock.cs`  
**Purpose:** Customer blocks (blocking rules)

**Fields:**
- `Guid CustomerId`
- `string BlockType`
- `string? Reason`
- `string Severity`
- `DateTimeOffset? StartsAt`
- `DateTimeOffset? EndsAt`
- `Guid? CreatedByUserId`
- `Guid? ReleasedByUserId`
- `DateTimeOffset? ReleasedAt`
- `bool Active`

**Status:** ✅ Entity exists, stub controller exists

---

#### Convênios/Descontos: CustomerAgreement.cs
**Location:** `backend/src/OticaSaas.Domain/Entities/CustomerAgreement.cs`  
**Purpose:** Customer agreements (convênios com descontos)

**Fields:**
- `string Name`
- `string? Code`
- `string? Description`
- `string DiscountType`
- `decimal? DiscountValue`
- `bool RequiresAuthorization`
- `bool RequiresCardNumber`
- `DateOnly? ValidityStart`
- `DateOnly? ValidityEnd`
- `decimal? MaxDiscountPercentage`
- `bool Active`
- `ICollection<CustomerAgreementLink> Links`

**Status:** ✅ Entity exists, stub controller exists

---

#### Dependentes: Not Found
**Status:** ❌ No CustomerDependent entity found

**Note:** Dependentes functionality may be implemented through a different mechanism or not yet implemented.

---

## Services Analysis

### CustomerConsentService.cs

**Location:** `backend/src/OticaSaas.Api/Services/CustomerConsentService.cs`  
**Size:** 129 lines  
**DbContext Access:** ✅ Direct (injected AppDbContext)

**Methods:**
- `GetOrCreateAsync` - Lines 16-43
- `CanSendWhatsappAsync` - Lines 45-52
- `CanSendEmailAsync` - Lines 54-61
- `CanSendSmsAsync` - Lines 63-70
- `CanSendMarketingAsync` - Lines 72-79
- `CanSendPostSaleTransactionalAsync` - Lines 81-88
- `UpdateConsentAsync` - Lines 90-127

**Issue:** Direct DbContext access, should use Repository pattern

---

### CustomerScoringService.cs

**Location:** `backend/src/OticaSaas.Api/Services/CustomerScoringService.cs`  
**Size:** 268 lines  
**DbContext Access:** ✅ Direct (injected AppDbContext)

**Methods:**
- `CalculateScoresAsync` - Lines 19-122 (complex scoring logic)
- `CalculateAllScoresAsync` - Lines 127-141
- `CalculateRfm` - Lines 143-166 (RFM calculation)
- `CalculateEngagement` - Lines 168-179
- `CalculateRisk` - Lines 181-230
- `CalculateRepurchase` - Lines 232-266

**Issue:** Direct DbContext access, complex business logic should be in Application Layer

---

## Contracts Structure

### Location: `backend/src/OticaSaas.Api/Contracts/Customers/`

**Structure:**
```
Customers/
├── Agreements/ (5 files)
│   ├── CustomerAgreementDto.cs
│   ├── CustomerAgreementListResponse.cs
│   ├── Links/ (2 files)
│   ├── UpsertCustomerAgreementRequest.cs
│   └── ...
├── Blocks/ (3 files)
│   ├── CustomerBlockDto.cs
│   ├── CustomerBlockListResponse.cs
│   └── UpsertCustomerBlockRequest.cs
├── Commercial/ (1 file)
├── Credit/ (1 file)
│   └── CustomerCreditLimitDto.cs
├── Groups/ (4 files)
├── CreateCustomerRequest.cs
├── CustomerDto.cs
├── CustomerListResponse.cs
└── UpdateCustomerRequest.cs
```

**Issue:** Contracts should be in Application Layer, not API Layer

---

## Complex Queries

### List with Search (GET /customers)

**Location:** Lines 37-78

```csharp
var query = _dbContext.Customers
    .AsNoTracking()
    .Where(c => c.TenantId == tenantId && c.DeletedAt == null);

if (!string.IsNullOrWhiteSpace(q))
{
    var searchTerm = q.Trim().ToLower();
    query = query.Where(c =>
        c.Name.ToLower().Contains(searchTerm) ||
        (c.Cpf != null && c.Cpf.Contains(searchTerm)) ||
        (c.Phone != null && c.Phone.Contains(searchTerm)) ||
        (c.Email != null && c.Email.ToLower().Contains(searchTerm)));
}
```

**Complexity:** Medium  
**Issue:** Search logic in controller, should be in Query Handler

---

## Priority Targets for Refactoring

### High Priority (Must Migrate First)

1. **CPF Normalization Logic**
   - **Current:** Inline in controller (lines 134-136, 214-216)
   - **Target:** Move to Handler or create CpfNormalizer service
   - **Impact:** Affects Create and Update endpoints

2. **CPF Uniqueness Validation**
   - **Current:** Inline in controller (lines 138-148, 218-228)
   - **Target:** Move to Validator
   - **Impact:** Affects Create and Update endpoints

3. **Tenant Filtering**
   - **Current:** Manual via TenantUserResolver
   - **Target:** Use ICurrentTenant from Application/Common
   - **Impact:** All endpoints

4. **Soft Delete Implementation**
   - **Current:** Manual (DeletedAt field)
   - **Target:** Use ISoftDelete pattern in Repository
   - **Impact:** Delete endpoint and all queries

---

### Medium Priority

5. **Search Logic**
   - **Current:** Inline in List endpoint
   - **Target:** Move to Query Handler
   - **Impact:** List endpoint

6. **DTOs Location**
   - **Current:** Inline in controller file
   - **Target:** Move to Application/Modules/Customers/DTOs/
   - **Impact:** All endpoints

7. **Direct DbContext Access**
   - **Current:** All methods access AppDbContext directly
   - **Target:** Create CustomerRepository
   - **Impact:** All endpoints

---

### Low Priority (Future Sprints)

8. **CustomerConsentService**
   - **Current:** Direct DbContext access
   - **Target:** Refactor with Repository pattern
   - **Impact:** CRM module

9. **CustomerScoringService**
   - **Current:** Direct DbContext access, complex logic
   - **Target:** Refactor with Repository pattern, move logic to Application Layer
   - **Impact:** CRM module

---

## Refactoring Strategy

### Phase 1: Core CRUD (Sprint 6)

**Scope:**
- Create CustomerRepository
- Create DTOs in Application Layer
- Create Commands (CreateCustomerCommand, UpdateCustomerCommand, DeleteCustomerCommand)
- Create Queries (ListCustomersQuery, GetCustomerByIdQuery)
- Create Handlers
- Create Validators (CPF normalization and uniqueness)
- Apply model binder workaround
- Add soft delete filter to repository
- Update controller to use ICommandDispatcher/IQueryDispatcher

**Expected Outcome:**
- Architecture Score: 3/10 → 9/10
- No regression in functionality
- CPF rules preserved
- Tenant isolation preserved
- Soft delete preserved

---

### Phase 2: Related Services (Future Sprints)

**Scope:**
- Refactor CustomerConsentService
- Refactor CustomerScoringService
- Implement CustomerDependent if needed
- Refactor CustomerCreditLimit controller
- Refactor CustomerBlock controller
- Refactor CustomerAgreement controller

---

## Dependencies

### Upstream Dependencies (What Customers Depends On)

- Tenant (TenantId)
- Branch (OriginBranchId)
- Insurance (InsuranceId)
- CustomerTags (many-to-many)
- CustomerGroups (many-to-many)

### Downstream Dependencies (What Depends on Customers)

- Sales (CustomerId)
- CRM (CustomerId)
- CustomerConsent (CustomerId)
- CustomerCreditLimit (CustomerId)
- CustomerBlock (CustomerId)
- CustomerAgreementLink (CustomerId)
- CrmCustomerScores (CustomerId)

---

## Risk Assessment

### High Risk Areas

1. **CPF Uniqueness Logic**
   - **Risk:** Breaking CPF validation could allow duplicates
   - **Mitigation:** Comprehensive testing, preserve exact logic

2. **Tenant Isolation**
   - **Risk:** Breaking tenant filtering could leak data
   - **Mitigation:** Ensure ICurrentTenant is correctly configured

3. **Soft Delete**
   - **Risk:** Breaking soft delete could show deleted records
   - **Mitigation:** Add comprehensive soft delete filter to repository

### Medium Risk Areas

4. **Search Logic**
   - **Risk:** Changing search behavior could affect UX
   - **Mitigation:** Preserve exact search logic

5. **DTOs**
   - **Risk:** Changing DTO structure could break frontend
   - **Mitigation:** Keep DTO structure identical, only move location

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
| Repository with soft delete filter | ❌ No | ✅ Yes | ❌ |
| Model binder workaround | ❌ No | ✅ Yes | ❌ |
| CPF normalization in Handler | ❌ No | ✅ Yes | ❌ |
| CPF uniqueness in Validator | ❌ No | ✅ Yes | ❌ |
| ICurrentTenant usage | ❌ No | ✅ Yes | ❌ |
| ISoftDelete pattern | ❌ No | ✅ Yes | ❌ |

---

## Success Criteria for Sprint 6

### Functional Requirements

- ✅ Build successful (0 errors)
- ✅ CRUD Customers working (POST, GET, GET by id, PUT, DELETE)
- ✅ Tenant isolation preserved
- ✅ Soft delete preserved
- ✅ CPF validation preserved (normalization + uniqueness)
- ✅ Search functionality preserved
- ✅ No regression in existing functionality

### Architectural Requirements

- ✅ Controller uses ICommandDispatcher/IQueryDispatcher
- ✅ DTOs in Application Layer
- ✅ Commands/Queries implemented
- ✅ Handlers implemented
- ✅ Validators implemented
- ✅ Repository implemented with tenant filter
- ✅ Repository implemented with soft delete filter
- ✅ Model binder workaround applied
- ✅ ICurrentTenant used instead of TenantUserResolver

### Quality Requirements

- ✅ Architecture Score ≥ 9.0/10
- ✅ Code follows CustomerGroups/Profissões pattern
- ✅ No inline business logic in controller
- ✅ No direct DbContext access in controller

---

## Estimated Effort

### Phase 1: Core CRUD (Sprint 6)

| Task | Estimated Effort |
|------|------------------|
| Create CustomerRepository | 2 hours |
| Move DTOs to Application Layer | 1 hour |
| Create Commands | 1 hour |
| Create Queries | 1 hour |
| Create Handlers | 3 hours |
| Create Validators (CPF) | 2 hours |
| Update Controller | 2 hours |
| Apply model binder workaround | 1 hour |
| Testing | 2 hours |
| Build verification | 0.5 hours |
| Documentation | 1 hour |
| **Total** | **16.5 hours** |

---

## Next Steps

1. ✅ **Generate this assessment document** (COMPLETED)
2. **Review with user** to confirm scope and priorities
3. **Begin refactoring** following CustomerGroups/Profissões pattern
4. **Test thoroughly** before considering complete
5. **Generate Sprint 6 report** with before/after comparison

---

## Conclusion

The Customers module is currently at **3/10** architecture compliance due to direct DbContext access, inline business logic, and missing architectural layers. However, the business logic is well-defined and the module has clear boundaries, making it a good candidate for refactoring.

**Key Takeaways:**
- CPF logic is the most critical piece to preserve
- Tenant isolation must be maintained
- Soft delete must be preserved
- The refactoring follows a proven pattern (CustomerGroups/Profissões)
- Related services (CustomerConsentService, CustomerScoringService) can be refactored in future sprints

**Expected Outcome:** After Sprint 6, Customers should reach **9/10** architecture compliance, significantly improving the global architecture score from **7.5-8.0** to **8.1-8.4**.
