# Otica Agent MCP Server

Model Context Protocol (MCP) server for the Otica Agent Command Center.

## Purpose

This MCP server provides a standardized interface for Windsurf/Cascade to interact with the Otica Agent Command Center's capabilities, including:

- Git intelligence
- Risk analysis
- Health checks
- Protection checks
- Pre-deploy validation
- Workflow recommendations

## Architecture

The MCP server is designed as a safe, read-only interface that:
- Never auto-fixes code
- Never makes destructive changes
- Requires human approval for any actions
- Exposes only analysis and reporting capabilities

## Tools

The following tools are planned/implemented:

### Implemented
- `get_latest_error` - Get the latest error from logs
- `get_agent_events` - Get recent agent events
- `get_last_report` - Get the last generated report
- `run_health_check` - Run a health check
- `run_risk_score` - Calculate system risk score
- `run_git_diff_analysis` - Analyze git diff
- `run_pre_deploy_check` - Run pre-deploy validation
- `get_recommended_workflow` - Get recommended workflow

### Planned
- `get_incident_history` - Get incident history
- `get_module_health` - Get module health status
- `get_recurring_errors` - Get recurring errors
- `run_git_log_correlation` - Correlate git log with incidents
- `run_protection_checks` - Run all protection checks
- `get_deployment_readiness` - Get deployment readiness status

## Security Considerations

- No auto-fix capabilities
- Read-only access to codebase
- No direct database access
- No secret/key exposure
- All destructive operations require explicit human approval
- Audit logging for all tool invocations

## Usage

The MCP server can be integrated with Windsurf/Cascade to provide:
- Contextual error analysis
- Automated risk assessment
- Pre-deploy validation
- Intelligent workflow recommendations

## Future Enhancements

- Git intelligence integration
- Runtime monitoring hooks
- Production readiness checks
- Custom tool registration
- Event streaming
- Real-time notifications
