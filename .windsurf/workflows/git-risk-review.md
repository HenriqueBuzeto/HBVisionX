---
description: Review git changes and assess deployment risk
---

# Git Risk Review Workflow

This workflow reviews git changes and assesses the risk level of deploying those changes.

## Steps

1. **Read git diff analysis**
   - Read `.dev-agents/reports/git-diff-analysis.md`
   - Identify all changed files
   - Determine which modules are affected
   - Calculate risk score based on modules affected

2. **Review changed files risk**
   - Read `.dev-agents/reports/changed-files-risk.md`
   - Identify high-risk and critical files
   - Check for files in critical modules (Fiscal, Financeiro, RBAC, MultiTenant)
   - Assess change size and complexity

3. **Review commit risk summary**
   - Read `.dev-agents/reports/commit-risk-summary.md`
   - Check for blockers
   - Check for warnings
   - Review recommended actions

4. **Correlate with incidents**
   - Read `.dev-agents/analytics/incident-history.json`
   - Check if recent commits correlate with incidents
   - Identify if any recent changes caused issues

5. **Assess module-specific risks**
   - **Fiscal changes**: High risk - requires careful review
   - **Financeiro changes**: High risk - requires careful review
   - **RBAC changes**: Critical - requires security review
   - **MultiTenant changes**: Critical - requires tenant isolation review
   - **Migration changes**: High risk - requires migration safety check

6. **Provide risk assessment**
   - Calculate overall risk level
   - Identify specific areas of concern
   - Recommend additional checks if needed

## Important Notes

- **Never auto-fix code** - this is a read-only analysis workflow
- **Focus on risk assessment**, not code changes
- **Flag critical modules** for special attention
- **Recommend workflows** based on risk level

## Output Format

Provide a clear summary with:
- Overall risk level (LOW/MEDIUM/HIGH/CRITICAL)
- Modules affected
- Critical files identified
- Recommended additional workflows
- Specific areas requiring attention
