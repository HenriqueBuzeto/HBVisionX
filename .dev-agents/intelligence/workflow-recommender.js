const fs = require('fs');
const path = require('path');

// Get repository root
const repoRoot = path.join(__dirname, '../../');
const analyticsPath = path.join(repoRoot, 'analytics');

// Workflow recommendations based on problem type
const WORKFLOW_RULES = [
  {
    name: 'fix-current-error',
    triggers: ['runtime', 'type', 'build', 'compilation'],
    priority: 1,
    description: 'Fix detected error'
  },
  {
    name: 'security-check',
    triggers: ['tenant', 'branch', 'unauthorized', 'forbidden', 'leakage', 'rbac', 'permission'],
    priority: 1,
    description: 'Check security issues'
  },
  {
    name: 'fiscal-check',
    triggers: ['nfe', 'nfce', 'sefaz', 'focus', 'csc', 'fiscal', 'preflight'],
    priority: 1,
    description: 'Check fiscal issues'
  },
  {
    name: 'finance-check',
    triggers: ['payment', 'billing', 'subscription', 'asaas', 'invoice', 'trial', 'grace'],
    priority: 1,
    description: 'Check financial issues'
  },
  {
    name: 'architecture-check',
    triggers: ['controller', 'service', 'architecture', 'duplicate', 'coupling'],
    priority: 2,
    description: 'Check architecture issues'
  },
  {
    name: 'business-rules-check',
    triggers: ['discount', 'approval', 'caixa', 'estoque', 'comissão', 'convênio'],
    priority: 2,
    description: 'Check business rules'
  },
  {
    name: 'migration-check',
    triggers: ['migration', 'import', 'staging', 'mapping', 'dedup'],
    priority: 2,
    description: 'Check migration issues'
  },
  {
    name: 'health-check',
    triggers: ['build', 'typecheck', 'route', 'proxy'],
    priority: 3,
    description: 'Run health check'
  },
  {
    name: 'review-last-changes',
    triggers: [],
    priority: 4,
    description: 'Review recent changes',
    default: true
  }
];

// Load workflow history
function loadWorkflowHistory() {
  const historyPath = path.join(analyticsPath, 'workflow-history.json');
  
  if (!fs.existsSync(historyPath)) {
    return { recommendations: [] };
  }
  
  return JSON.parse(fs.readFileSync(historyPath, 'utf8'));
}

// Save workflow history
function saveWorkflowHistory(history) {
  const historyPath = path.join(analyticsPath, 'workflow-history.json');
  fs.writeFileSync(historyPath, JSON.stringify(history, null, 2));
}

// Recommend workflow based on event
function recommendWorkflow(event, systemRisk = null) {
  const messageLower = event.message.toLowerCase();
  const moduleLower = (event.module || '').toLowerCase();
  
  // Check for critical system risks first
  if (systemRisk && systemRisk.hasCriticalRisk) {
    // Check what type of critical risk
    for (const factor of systemRisk.factors) {
      if (factor.type === 'system_risk') {
        const criticalWorkflow = WORKFLOW_RULES.find(w => 
          w.triggers.some(t => factor.value.includes(t))
        );
        
        if (criticalWorkflow) {
          return {
            workflow: criticalWorkflow.name,
            reason: `Critical system risk detected: ${factor.value}`,
            priority: 0,
            confidence: 0.95
          };
        }
      }
    }
  }
  
  // Check module-specific triggers
  for (const rule of WORKFLOW_RULES) {
    if (rule.triggers.length === 0) continue;
    
    // Check if any trigger matches message or module
    const matches = rule.triggers.filter(trigger => 
      messageLower.includes(trigger) || moduleLower.includes(trigger)
    );
    
    if (matches.length > 0) {
      return {
        workflow: rule.name,
        reason: `Matched triggers: ${matches.join(', ')}`,
        priority: rule.priority,
        confidence: 0.85
      };
    }
  }
  
  // Default to review-last-changes
  const defaultRule = WORKFLOW_RULES.find(w => w.default);
  
  return {
    workflow: defaultRule.name,
    reason: 'No specific triggers matched, using default',
    priority: defaultRule.priority,
    confidence: 0.5
  };
}

// Recommend multiple workflows for complex situations
function recommendWorkflows(events, systemRisk = null) {
  const recommendations = [];
  const seenWorkflows = new Set();
  
  for (const event of events.slice(-10)) { // Last 10 events
    const recommendation = recommendWorkflow(event, systemRisk);
    
    if (!seenWorkflows.has(recommendation.workflow)) {
      recommendations.push(recommendation);
      seenWorkflows.add(recommendation.workflow);
    }
  }
  
  // Sort by priority
  recommendations.sort((a, b) => a.priority - b.priority);
  
  return recommendations;
}

// Get most used workflows
function getMostUsedWorkflows() {
  const history = loadWorkflowHistory();
  const workflowCounts = {};
  
  for (const rec of history.recommendations) {
    if (!workflowCounts[rec.workflow]) {
      workflowCounts[rec.workflow] = 0;
    }
    workflowCounts[rec.workflow]++;
  }
  
  return Object.entries(workflowCounts)
    .map(([workflow, count]) => ({ workflow, count }))
    .sort((a, b) => b.count - a.count);
}

// Save recommendation to history
function saveRecommendation(recommendation, context = {}) {
  const history = loadWorkflowHistory();
  
  history.recommendations.push({
    ...recommendation,
    context,
    timestamp: new Date().toISOString()
  });
  
  // Keep only last 200 recommendations
  if (history.recommendations.length > 200) {
    history.recommendations = history.recommendations.slice(-200);
  }
  
  // Ensure directory exists
  if (!fs.existsSync(analyticsPath)) {
    fs.mkdirSync(analyticsPath, { recursive: true });
  }
  
  saveWorkflowHistory(history);
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  // Define paths for CLI usage
  const repoRoot = path.join(__dirname, '../../');
  const logsPath = path.join(repoRoot, '.dev-agents/logs');
  const analyticsPath = path.join(repoRoot, '.dev-agents/analytics');
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node workflow-recommender.js [options]');
    console.log('Options:');
    console.log('  --analyze     Analyze events and recommend workflows');
    console.log('  --stats       Show workflow usage statistics');
    console.log('  --help        Show this help');
    process.exit(0);
  }
  
  if (args.includes('--analyze')) {
    const eventsPath = path.join(logsPath, 'events.jsonl');
    
    if (!fs.existsSync(eventsPath)) {
      console.log('[Error] events.jsonl not found');
      process.exit(1);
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
    
    console.log('[Workflow Recommendations]');
    console.log('='.repeat(50));
    
    recommendations.forEach((rec, i) => {
      console.log(`\n${i + 1}. /${rec.workflow}`);
      console.log(`   Reason: ${rec.reason}`);
      console.log(`   Priority: ${rec.priority}`);
      console.log(`   Confidence: ${(rec.confidence * 100).toFixed(0)}%`);
    });
    
    // Save top recommendation
    if (recommendations.length > 0) {
      saveRecommendation(recommendations[0], { eventCount: events.length });
      console.log(`\nTop recommendation saved to history`);
    }
  }
  
  if (args.includes('--stats')) {
    const stats = getMostUsedWorkflows();
    
    console.log('[Workflow Usage Statistics]');
    console.log('='.repeat(50));
    
    if (stats.length === 0) {
      console.log('No workflow history yet');
    } else {
      stats.forEach((stat, i) => {
        console.log(`${i + 1}. /${stat.workflow}: ${stat.count} times`);
      });
    }
  }
}

module.exports = {
  recommendWorkflow,
  recommendWorkflows,
  getMostUsedWorkflows,
  saveRecommendation,
  WORKFLOW_RULES
};
