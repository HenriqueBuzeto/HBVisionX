---
description: Review quality gate results before commit/deploy
---

# Quality Gate Review Workflow

This workflow reviews quality gate results and determines if it's safe to proceed with commit/deploy.

## Steps

1. **Read quality gate report**
   - Read `.dev-agents/quality-gates/quality-report.md`
   - Check overall status (passed/warning/blocked)
   - Identify blockers if any
   - Review warnings if any

2. **Review blockers**
   - If status is BLOCKED:
     - List all blockers
     - Assess severity of each blocker
     - Determine if blockers are critical or can be deferred
     - Recommend specific fixes for each blocker

3. **Review warnings**
   - If warnings exist:
     - List all warnings
     - Assess risk level of each warning
     - Determine if warnings can be ignored or should be addressed
     - Recommend actions for each warning

4. **Review check details**
   - Review git risk check results
   - Review protection check results
   - Review predeploy check results
   - Review system risk check results

5. **Assess deployment readiness**
   - If PASSED: Approve commit/deploy
   - If WARNING: Recommend review before proceeding
   - If BLOCKED: Block commit/deploy until resolved

6. **Provide recommendation**
   - Clear recommendation (APPROVE/REVIEW REQUIRED/DO NOT DEPLOY)
   - List specific actions needed if not approved
   - Suggest recommended workflows to resolve issues
   - Estimate time to resolve if blocked

## Important Notes

- **Never auto-fix code** - this is a read-only review workflow
- **Block deployment** if critical blockers exist
- **Require human approval** for deployment decisions
- **Document all findings** clearly for the user
- **Conservative approach**: when in doubt, block

## Output Format

Provide a clear recommendation with:
- Overall status (APPROVE/REVIEW REQUIRED/DO NOT DEPLOY)
- All blockers (if any)
- All warnings (if any)
- Specific actions required before proceeding
- Recommended workflows to resolve issues
- Estimated time to resolve if blocked
- Final deployment decision
