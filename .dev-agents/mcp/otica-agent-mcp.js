/**
 * Otica Agent MCP Server
 * 
 * Model Context Protocol (MCP) server for the Otica Agent Command Center.
 * This is a skeleton/initial implementation that provides a safe, read-only interface.
 * 
 * SECURITY PRINCIPLES:
 * - Never auto-fix code
 * - Never make destructive changes
 * - Require human approval for actions
 * - Expose only analysis and reporting capabilities
 * - No direct database access
 * - No secret/key exposure
 */

const fs = require('fs');
const path = require('path');

// Get repository root
const repoRoot = path.join(__dirname, '../../');
const logsPath = path.join(repoRoot, '.dev-agents/logs');
const reportsPath = path.join(repoRoot, '.dev-agents/reports');
const analyticsPath = path.join(repoRoot, '.dev-agents/analytics');
const snapshotsPath = path.join(repoRoot, '.dev-agents/snapshots');

// Tool definitions
const TOOLS = {
  get_latest_error: {
    name: 'get_latest_error',
    description: 'Get the latest error from the system logs',
    parameters: {
      type: 'object',
      properties: {},
      required: []
    }
  },
  get_agent_events: {
    name: 'get_agent_events',
    description: 'Get recent agent events',
    parameters: {
      type: 'object',
      properties: {
        limit: {
          type: 'number',
          description: 'Maximum number of events to return',
          default: 10
        }
      },
      required: []
    }
  },
  get_last_report: {
    name: 'get_last_report',
    description: 'Get the last generated report',
    parameters: {
      type: 'object',
      properties: {
        reportType: {
          type: 'string',
          description: 'Type of report (e.g., latest-report, git-diff-analysis)',
          default: 'latest-report'
        }
      },
      required: []
    }
  },
  run_health_check: {
    name: 'run_health_check',
    description: 'Run a health check on the system',
    parameters: {
      type: 'object',
      properties: {},
      required: []
    }
  },
  run_risk_score: {
    name: 'run_risk_score',
    description: 'Calculate the current system risk score',
    parameters: {
      type: 'object',
      properties: {},
      required: []
    }
  },
  run_git_diff_analysis: {
    name: 'run_git_diff_analysis',
    description: 'Analyze the current git diff',
    parameters: {
      type: 'object',
      properties: {},
      required: []
    }
  },
  run_pre_deploy_check: {
    name: 'run_pre_deploy_check',
    description: 'Run pre-deployment validation checks',
    parameters: {
      type: 'object',
      properties: {},
      required: []
    }
  },
  get_recommended_workflow: {
    name: 'get_recommended_workflow',
    description: 'Get the recommended workflow for the current situation',
    parameters: {
      type: 'object',
      properties: {},
      required: []
    }
  }
};

// Tool implementations
const TOOL_IMPLEMENTATIONS = {
  get_latest_error: () => {
    const eventsPath = path.join(logsPath, 'events.jsonl');
    
    if (!fs.existsSync(eventsPath)) {
      return { error: 'No events found' };
    }
    
    const eventsText = fs.readFileSync(eventsPath, 'utf8');
    const events = eventsText.trim().split('\n').map(line => {
      try {
        return JSON.parse(line);
      } catch (e) {
        return null;
      }
    }).filter(e => e !== null);
    
    const errorEvents = events.filter(e => e.severity === 'critical' || e.severity === 'high');
    
    if (errorEvents.length === 0) {
      return { message: 'No critical or high severity errors found' };
    }
    
    return errorEvents[errorEvents.length - 1];
  },
  
  get_agent_events: (params) => {
    const limit = params.limit || 10;
    const eventsPath = path.join(logsPath, 'events.jsonl');
    
    if (!fs.existsSync(eventsPath)) {
      return { events: [] };
    }
    
    const eventsText = fs.readFileSync(eventsPath, 'utf8');
    const events = eventsText.trim().split('\n').map(line => {
      try {
        return JSON.parse(line);
      } catch (e) {
        return null;
      }
    }).filter(e => e !== null);
    
    return {
      events: events.slice(-limit),
      total: events.length
    };
  },
  
  get_last_report: (params) => {
    const reportType = params.reportType || 'latest-report';
    
    if (reportType === 'latest-report') {
      const reportPath = path.join(reportsPath, 'latest-report.md');
      if (fs.existsSync(reportPath)) {
        return {
          type: 'markdown',
          content: fs.readFileSync(reportPath, 'utf8')
        };
      }
    }
    
    return { error: 'Report not found' };
  },
  
  run_health_check: () => {
    const { runHealthCheck } = require('../scripts/run-health-check');
    
    try {
      const result = runHealthCheck();
      return {
        success: true,
        result
      };
    } catch (error) {
      return {
        success: false,
        error: error.message
      };
    }
  },
  
  run_risk_score: () => {
    const { calculateSystemRisk } = require('../intelligence/risk-score-engine');
    
    try {
      const eventsPath = path.join(logsPath, 'events.jsonl');
      if (!fs.existsSync(eventsPath)) {
        return { error: 'No events found' };
      }
      
      const eventsText = fs.readFileSync(eventsPath, 'utf8');
      const events = eventsText.trim().split('\n').map(line => {
        try {
          return JSON.parse(line);
        } catch (e) {
          return null;
        }
      }).filter(e => e !== null);
      
      const riskScore = calculateSystemRisk(events);
      
      return {
        success: true,
        riskScore
      };
    } catch (error) {
      return {
        success: false,
        error: error.message
      };
    }
  },
  
  run_git_diff_analysis: () => {
    const { analyzeGitDiff } = require('../git-intelligence/git-diff-analyzer');
    
    try {
      const analysis = analyzeGitDiff();
      
      return {
        success: true,
        analysis
      };
    } catch (error) {
      return {
        success: false,
        error: error.message
      };
    }
  },
  
  run_pre_deploy_check: () => {
    const { runPreDeployCheck } = require('../pre-deploy/pre-deploy-check');
    
    try {
      const check = runPreDeployCheck();
      
      return {
        success: true,
        check
      };
    } catch (error) {
      return {
        success: false,
        error: error.message
      };
    }
  },
  
  get_recommended_workflow: () => {
    const { recommendWorkflows } = require('../intelligence/workflow-recommender');
    
    try {
      const eventsPath = path.join(logsPath, 'events.jsonl');
      if (!fs.existsSync(eventsPath)) {
        return { workflow: '/review-last-changes', reason: 'No events found' };
      }
      
      const eventsText = fs.readFileSync(eventsPath, 'utf8');
      const events = eventsText.trim().split('\n').map(line => {
        try {
          return JSON.parse(line);
        } catch (e) {
          return null;
        }
      }).filter(e => e !== null);
      
      const recommendations = recommendWorkflows(events);
      
      if (recommendations.length > 0) {
        return {
          workflow: `/${recommendations[0].workflow}`,
          reason: recommendations[0].reason,
          confidence: recommendations[0].confidence
        };
      }
      
      return { workflow: '/review-last-changes', reason: 'No specific triggers matched' };
    } catch (error) {
      return {
        workflow: '/review-last-changes',
        reason: 'Error determining workflow'
      };
    }
  }
};

// Execute tool
function executeTool(toolName, params) {
  const tool = TOOLS[toolName];
  
  if (!tool) {
    return {
      error: `Tool not found: ${toolName}`
    };
  }
  
  const implementation = TOOL_IMPLEMENTATIONS[toolName];
  
  if (!implementation) {
    return {
      error: `Tool not implemented: ${toolName}`
    };
  }
  
  try {
    const result = implementation(params || {});
    
    // Log tool invocation for audit
    console.log(`[MCP] Tool executed: ${toolName}`, JSON.stringify(params || {}));
    
    return {
      success: true,
      result
    };
  } catch (error) {
    return {
      success: false,
      error: error.message
    };
  }
}

// List available tools
function listTools() {
  return Object.keys(TOOLS).map(key => ({
    name: TOOLS[key].name,
    description: TOOLS[key].description,
    parameters: TOOLS[key].parameters
  }));
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Otica Agent MCP Server');
    console.log('='.repeat(50));
    console.log('\nAvailable Tools:');
    const tools = listTools();
    tools.forEach(tool => {
      console.log(`\n${tool.name}`);
      console.log(`  ${tool.description}`);
    });
    console.log('\nUsage:');
    console.log('  node otica-agent-mcp.js --list-tools');
    console.log('  node otica-agent-mcp.js --execute <tool-name>');
    process.exit(0);
  }
  
  if (args.includes('--list-tools')) {
    const tools = listTools();
    console.log(JSON.stringify(tools, null, 2));
    process.exit(0);
  }
  
  if (args.includes('--execute')) {
    const toolIndex = args.indexOf('--execute');
    const toolName = args[toolIndex + 1];
    
    if (!toolName) {
      console.log('[Error] Usage: --execute <tool-name>');
      process.exit(1);
    }
    
    const result = executeTool(toolName);
    console.log(JSON.stringify(result, null, 2));
    process.exit(0);
  }
  
  console.log('[MCP] Otica Agent MCP Server');
  console.log('Use --help for usage information');
}

module.exports = {
  TOOLS,
  TOOL_IMPLEMENTATIONS,
  executeTool,
  listTools
};
