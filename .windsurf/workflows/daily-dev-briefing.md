---
description: Review daily briefing and plan the day's work
---

# Daily Dev Briefing Workflow

This workflow reviews the daily briefing and suggests a work plan for the day.

## Steps

1. **Read daily briefing**
   - Read `.dev-agents/daily/daily-summary.md`
   - Review overall system status
   - Check risk level and build status
   - Identify modules needing attention

2. **Review incidents**
   - Check recent incidents in the briefing
   - Review recurring errors
   - Identify critical issues requiring immediate attention

3. **Review unstable modules**
   - Check which modules are unstable
   - Assess error rates
   - Prioritize module stabilization

4. **Review recommendations**
   - Check recommendations for today
   - Review suggested workflows
   - Assess priority of each recommendation

5. **Generate work plan**
   - Prioritize critical incidents
   - Allocate time for module stabilization
   - Plan development tasks
   - Schedule time for review and testing

6. **Provide recommendations**
   - List tasks in priority order
   - Estimate time for each task
   - Suggest checkpoints for the day
   - Recommend when to run quality gate

## Important Notes

- **Never auto-fix code** - this is a read-only planning workflow
- **Focus on planning**, not execution
- **Prioritize by severity and business impact**
- **Consider dependencies between tasks**
- **Leave buffer for unexpected issues**

## Output Format

Provide a clear daily work plan with:
- Top 3 priorities for the day
- Estimated time for each task
- Recommended checkpoints
- When to run quality gate
- Backup plan if tasks take longer than expected
