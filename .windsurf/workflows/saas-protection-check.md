---
description: Run SaaS protection checks for security and tenant isolation
---

# SaaS Protection Check Workflow

This workflow runs comprehensive SaaS protection checks to ensure security and tenant isolation.

## Steps

1. **Review tenant leakage check**
   - Read `.dev-agents/reports/protection/tenant-leakage-check.md`
   - Identify any queries without tenant filters
   - Check for direct DbContext usage without tenant context
   - Flag critical tenant leakage issues

2. **Review RBAC check**
   - Read `.dev-agents/reports/protection/rbac-check.md`
   - Identify controllers without Authorize attributes
   - Check for admin routes without permission checks
   - Flag critical RBAC issues

3. **Review dangerous patterns check**
   - Read `.dev-agents/reports/protection/dangerous-patterns-check.md`
   - Identify destructive SQL statements
   - Check for hardcoded credentials
   - Flag critical security issues

4. **Review duplicate logic check**
   - Read `.dev-agents/reports/protection/duplicate-logic-check.md`
   - Identify duplicate function signatures
   - Flag potential code duplication

5. **Review race condition check**
   - Read `.dev-agents/reports/protection/race-condition-check.md`
   - Identify payment processing without idempotency
   - Check for fiscal jobs without locking
   - Flag critical race condition risks

6. **Assess overall protection status**
   - Count critical findings
   - Count high-risk findings
   - Determine overall protection health

7. **Provide security recommendations**
   - List critical issues requiring immediate attention
   - List high-risk issues requiring review
   - Recommend specific fixes or reviews

## Important Notes

- **Never auto-fix code** - this is a read-only analysis workflow
- **Focus on security assessment**, not code changes
- **Flag critical security issues** for immediate attention
- **Require human approval** for any security-related changes

## Output Format

Provide a clear summary with:
- Overall protection health (HEALTHY/WARNING/CRITICAL)
- Critical issues count
- High-risk issues count
- Specific security concerns
- Recommended actions
- Whether deployment should proceed
