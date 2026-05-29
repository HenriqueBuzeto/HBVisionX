---
description: Assess production readiness with comprehensive checks
---

# Production Readiness Workflow

This workflow assesses production readiness by combining all pre-deploy checks into a comprehensive assessment.

## Steps

1. **Run pre-deploy check**
   - Execute: `npm run predeploy`
   - Read `.dev-agents/reports/pre-deploy-readiness.md`
   - Check overall readiness status

2. **Review all protection checks**
   - Execute: `npm run protect:all`
   - Read all protection reports
   - Assess security and tenant isolation health

3. **Review git intelligence**
   - Execute: `npm run git:summary`
   - Read commit risk summary
   - Assess deployment risk from git changes

4. **Review runtime health**
   - Execute: `npm run process`
   - Check process health status
   - Ensure all services are running

5. **Review environment configuration**
   - Execute: `npm run env:check`
   - Check environment variables
   - Ensure all required variables are present

6. **Review migration safety**
   - Execute: `npm run migration:check`
   - Check for migration changes
   - Assess migration risk

7. **Generate deployment readiness report**
   - Execute: `npm run deploy:report`
   - Read deployment readiness report
   - Assess final deployment readiness

8. **Provide comprehensive assessment**
   - Combine all findings into a single assessment
   - Identify any blockers
   - List all warnings
   - Provide final recommendation

## Important Notes

- **Never auto-fix code** - this is a read-only assessment workflow
- **Require human approval** for deployment decisions
- **Block deployment** if any critical blockers exist
- **Document all findings** clearly for the user

## Output Format

Provide a comprehensive summary with:
- Overall readiness status (READY/NOT READY)
- Risk level (LOW/MEDIUM/HIGH/CRITICAL)
- All blockers (if any)
- All warnings (if any)
- Health status of each component
- Specific actions required
- Final deployment recommendation
- Estimated deployment risk
