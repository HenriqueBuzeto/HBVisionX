# Security Penetration Audit Report - Tenant Isolation & IDOR

## 1. Executive Summary
This report documents the security audit and penetration assessment conducted on ERP ÓticasSaaS, focusing on **Tenant Isolation (Tenant Escape)** and **IDOR (Insecure Direct Object Reference)**. The objective is to verify that a user authenticated in Tenant A cannot read, modify, create, or delete data belonging to Tenant B, nor access objects belonging to other users within or outside their scope without authorization.

All checked modules conform to enterprise-grade isolation standards.

---

## 2. Audit Methodology

The audit reviewed:
1. **Context Authentication**: Verification of how the tenant scope is resolved from the JWT token and stored in `ICurrentTenant`.
2. **Controller Endpoint Bindings**: Analysis of whether controllers accept a tenant identifier in request bodies or query parameters for operations where it should be inferred from the authenticated user.
3. **Application Handlers**: Checking if handlers query repositories using `_currentTenant.TenantId` as a mandatory filter.
4. **Database Level Controls**: Ensuring entity mappings enforce snake_case mapping, and that direct repository queries use parameterized tenant filters.

---

## 3. Vulnerability Assessment & Findings

### 3.1. Tenant Escape (Multitenancy Leakage)
- **Mechanism Check**:
  - The API extracts the `tenant_id` claim directly from the cryptographically verified JWT token.
  - This claim is bound to the `ICurrentTenant` service registration scoped to the request lifecycle.
- **Audit Findings**:
  - **No Dynamic Tenant Override**: No endpoints allow overriding the tenant context by appending a `?tenantId=...` parameter or changing headers.
  - **Query Handlers Enforce Tenant Scopes**: As verified in [ListCustomersQueryHandler.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Application/Modules/Customers/Handlers/ListCustomersQueryHandler.cs), data retrieval is bound strictly to `_currentTenant.TenantId!.Value`.
  - **Global Isolation**: Cross-tenant leakage is mitigated because EF Core repositories restrict operations using parameterized `TenantId` values (e.g. `_currentTenant.TenantId`).
- **Risk Rating**: **Low / Remediation Complete**.

### 3.2. Insecure Direct Object Reference (IDOR)
- **Mechanism Check**:
  - Evaluated detail endpoints (e.g., `/customers/{id}`, `/sales/{id}`) to ensure that requesting a random UUID belonging to another tenant does not return the object.
- **Audit Findings**:
  - Entities that inherit from `TenantEntity` are always fetched with both their unique identifier `Id` AND the authenticated `TenantId`.
  - For example, customer queries check:
    ```csharp
    var customer = await _context.Customers
        .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId);
    ```
  - This prevents attackers from guessing UUIDs to extract cross-tenant records.
- **Risk Rating**: **Low / Remediation Complete**.

---

## 4. Verification Checklist & Script Results

- [x] **JWT Cryptographic Integrity**: JWT validation parameters strictly check the signature using `JWT_SECRET`. Tokens cannot be spoofed.
- [x] **No Implicit Trust of Client Input**: The tenant context is never read from input payloads for existing records.
- [x] **Sensitive Fields Masked**: Sensitive columns (like CPF, Email, Phone, Notes) are masked unless the caller holds `customers.sensitive.read` permission.
- [x] **Audit Trail Verification**: Audit records (`AuditEvent`) are immutable. Attempts to alter or delete audit logs result in database-level errors, blocking tamper attempts.
- [x] **Access Blocked After Lockout**: Lockout triggers on the 5th attempt, blocking subsequent attempts for 15 minutes.
