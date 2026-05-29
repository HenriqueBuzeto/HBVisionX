---
description: Run comprehensive pre-deployment validation checks
---

# Pre-Deploy Check Workflow

This workflow runs comprehensive pre-deployment validation checks before deploying code to production.

## Steps

1. **Read the pre-deploy readiness report**
   - Read `.dev-agents/reports/pre-deploy-readiness.md`
   - Check if the system is ready for deployment
   - Identify any blockers or warnings

2. **Review git diff analysis**
   - Read `.dev-agents/reports/git-diff-analysis.md`
   - Identify which files have changed
   - Check for critical changes (destructive SQL, tenant filter modifications)
   - Assess risk level of changes

3. **Review protection checks**
   - Read `.dev-agents/reports/protection/tenant-leakage-check.md`
   - Read `.dev-agents/reports/protection/rbac-check.md`
   - Read `.dev-agents/reports/protection/dangerous-patterns-check.md`
   - Identify any critical security or tenant leakage issues

4. **Review migration safety**
   - Read `.dev-agents/reports/migration-safety-check.md`
   - Check for new or modified migrations
   - Assess migration risk level

5. **Review environment variables**
   - Read `.dev-agents/reports/env-vars-check.md`
   - Ensure all required environment variables are present

6. **Assess overall readiness**
   - If blockers exist: DO NOT approve deployment
   - If warnings exist: Review with user before approving
   - If no issues: Approve deployment with standard process

7. **Provide recommendation**
   - Summarize findings
   - Provide clear recommendation (APPROVE/REVIEW REQUIRED/DO NOT DEPLOY)
   - List specific actions needed if any

## Important Notes

- **Never auto-fix code** - this is a read-only analysis workflow
- **Require human approval** for any deployment decision
- **Block deployment** if critical blockers exist
- **Alert user** to review warnings before proceeding
- **Document all findings** in the response

## Output Format

Provide a clear summary with:
- Overall readiness status (READY/NOT READY)
- Risk level (LOW/MEDIUM/HIGH/CRITICAL)
- Blockers (if any)
- Warnings (if any)
- Recommended actions
- Final recommendation
