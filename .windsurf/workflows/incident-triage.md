---
description: Triage incidents and suggest resolution order
---

# Incident Triage Workflow

This workflow reviews the incident inbox and suggests the order of incident resolution.

## Steps

1. **Read incident inbox**
   - Read `.dev-agents/inbox/triage-report.md`
   - Review incident summary
   - Check total incidents by status
   - Identify critical and high priority incidents

2. **Review critical priority incidents**
   - List all critical priority incidents
   - Assess severity and impact
   - Determine if any require immediate action
   - Check if any are blocking development

3. **Review high priority incidents**
   - List all high priority incidents
   - Assess urgency and business impact
   - Determine if any should be escalated
   - Check dependencies with critical incidents

4. **Review medium and low priority incidents**
   - List medium and low priority incidents
   - Assess if any can be deferred
   - Check if any are becoming more frequent
   - Identify if any are quick wins

5. **Generate resolution order**
   - Prioritize by priority level
   - Consider business impact
   - Consider dependencies
   - Consider effort required
   - Consider recurrence rate

6. **Provide recommendations**
   - List incidents in recommended resolution order
   - Suggest approach for each incident
   - Estimate time for each resolution
   - Recommend when to update incident status

## Important Notes

- **Never auto-fix code** - this is a read-only triage workflow
- **Prioritize by severity and business impact**
- **Consider quick wins for momentum**
- **Document resolution approach for each incident**
- **Update incident status after resolution**

## Output Format

Provide a clear resolution order with:
- Incidents grouped by priority
- Recommended resolution order
- Approach for each incident
- Estimated time for each resolution
- When to update incident status
- Total estimated time for all incidents
