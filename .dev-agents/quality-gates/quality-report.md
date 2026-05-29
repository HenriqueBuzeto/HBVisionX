# Quality Gate Report

**Generated:** 28/05/2026, 10:30:02

## Result

**Status:** ❌ BLOCKED

## 🚫 Blockers

- **tenant-leakage**: Tenant leakage detected
  - Severity: critical
  - Value: 33
- **rbac**: RBAC issues detected
  - Severity: critical
  - Value: 28
- **dangerous-patterns**: Critical dangerous patterns detected
  - Severity: critical
  - Value: 8
- **predeploy**: Pre-deploy check failed
  - Severity: critical
  - Value: 3

## ⚠️ Warnings

- **tenant-leakage**: High risk tenant leakage issues
  - Severity: high
  - Value: 16
- **rbac**: High risk RBAC issues
  - Severity: high
  - Value: 2

## Recommended Actions

- Resolve all blockers before proceeding
- Run specific protection checks to identify issues

## Recommended Workflows

- /saas-protection-check
- /git-risk-review

## Check Details

### git
Error: Cannot read properties of undefined (reading 'riskScore')

### tenantLeakage
Total: 49
Critical: 33
High: 16

### rbac
Total: 30
Critical: 28
High: 2

### dangerousPatterns
Total: 11
Critical: 8

### predeploy
Risk: critical (undefined)

### systemRisk

