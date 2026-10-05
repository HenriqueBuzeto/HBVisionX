# Access Security Hardening Report

## Overview
This document describes the design, configuration, endpoints, and validation results of the Access Security Hardening implementation (Sprint 7) in the ERP ÓticasSaaS.

---

## 1. Endpoints & MFA Flows

### Auth & MFA Endpoints
- **`POST /auth/login`**:
  - Validates email and password.
  - If password is correct and user has an MFA-mandatory role (Admin Master, Administrador, Financeiro) or has enabled MFA, returns `{ "requiresMfa": true, "mfaToken": "jwt-mfa-token" }` instead of the final access/refresh tokens.
- **`POST /auth/mfa/verify`**:
  - Validates the temporary `mfaToken` and the 6-digit `totpCode` (or a recovery code).
  - Emits the final `accessToken` and `refreshToken` only upon valid MFA/Recovery code verification.
- **`POST /auth/mfa/setup`** `[Authorized]`:
  - Generates a cryptographically secure 20-byte Base32 secret.
  - Stores it encrypted using the `IEncryptionService` AES-256 implementation.
  - Returns the raw secret (for setup only) and the standard `otpauth://` URI.
- **`POST /auth/mfa/confirm`** `[Authorized]`:
  - Confirms Setup with a valid code.
  - Activates MFA (`MfaEnabled = true`).
  - Generates 10 single-use recovery codes, returns them once to the user, and stores only their SHA256 hashes.
- **`POST /auth/mfa/disable`** `[Authorized]`:
  - Disables MFA. Requires user password, a valid TOTP code (or recovery code), and proper authorization.

### Session Management Endpoints
- **`GET /auth/sessions`** `[Authorized]`: Lists active refresh token sessions.
- **`POST /auth/sessions/{id}/revoke`** `[Authorized]`: Revokes a specific active session.
- **`POST /auth/logout-all`** `[Authorized]`: Revokes all active refresh token sessions for the authenticated user.

---

## 2. Hardening Policies

### MFA Policy
- **RFC 6238 TOTP Standard**: 6 digits, 30-second window, Base32 secrets.
- **Drift Tolerance**: Accept codes from the previous window (-30s), current window, and next window (+30s) to avoid time synchronization errors.
- **Mandatory MFA Roles**: `administrador`, `financeiro`.
- **MFA Secrets Security**: Secret keys are never logged or stored in plain text. They are encrypted using `IEncryptionService`.
- **Recovery Codes**: 10 codes, single-use, displayed only once upon confirmation. Stored securely using SHA256 hashes.

### Account Lockout Policy
- **Threshold**: 5 consecutive failed login attempts.
- **Lockout Duration**: 15 minutes temporary lockout.
- **Attributes**: Tracked via `InvalidLoginAttempts`, `LockedUntil`, and `LastFailedLoginAt` fields.
- **Auto-Unlock**: Checked dynamically during step 1 authentication. If `LockedUntil < UtcNow`, the lockout resets automatically.

### Rate Limiting Policy
- **Threshold**: 10 requests per minute.
- **Key Strategy**: Segmented by `IP + Path + Normalized Email` (where available) to prevent distributed brute-force attacks against specific email addresses.
- **Scope**: Applied to `/auth/login`, `/auth/mfa/*`, `/auth/forgot-password`, `/auth/reset-password`, `/auth/refresh`.

---

## 3. Audited Events
All critical authentication and session events are registered in the immutable audit log system via `LogAuthAuditAsync`:
- `LOGIN_SUCCESS` / `LOGIN_FAILED` / `LOGIN_LOCKED`
- `MFA_REQUIRED` / `MFA_SUCCESS` / `MFA_FAILED`
- `MFA_ENABLED` / `MFA_DISABLED`
- `RECOVERY_CODE_USED`
- `SESSION_REVOKED` / `LOGOUT_ALL`
- `RATE_LIMIT_BLOCKED`

*Note: E-mails are stored as SHA256 hashes in the metadata (`EmailHash`) to protect personal data.*

---

## 4. Verification Results
Validation executed using the `test-access-security.ps1` script:
- [x] Static audit of AuthController & RateLimitingMiddleware rules.
- [x] Correct lockout tracking property definitions on the `User` entity.
- [x] Cryptographic handling of secrets and recovery codes.
- [x] Rate limiting configuration.
- [x] Audit trails mapping.
