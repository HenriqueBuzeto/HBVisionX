const fs = require('fs');
const path = require('path');

const repoRoot = path.join(__dirname, '../../');
const logsPath = path.join(repoRoot, '.dev-agents/logs');
const analyticsPath = path.join(repoRoot, '.dev-agents/analytics');
const reportsPath = path.join(repoRoot, '.dev-agents/reports');

const focusModules = {
  'fiscal': ['Fiscal', 'NFe', 'NFSe', 'CFe', 'SAT'],
  'financeiro': ['Financeiro', 'Payments', 'Billing', 'Invoicing'],
  'pdv': ['PDV', 'PointOfSale', 'Sales', 'Checkout'],
  'general': []
};

function loadEvents() {
  const eventsPath = path.join(logsPath, 'events.jsonl');
  if (!fs.existsSync(eventsPath)) return [];
  
  const eventsText = fs.readFileSync(eventsPath, 'utf8');
  return eventsText.trim().split('\n').map(line => {
    try { return JSON.parse(line); } catch (e) { return null; }
  }).filter(e => e !== null);
}

function filterEventsByModule(events, focus) {
  if (focus === 'general') return events;
  
  const moduleKeywords = focusModules[focus] || [];
  
  return events.filter(event => {
    if (!event.module) return false;
    
    const moduleLower = event.module.toLowerCase();
    return moduleKeywords.some(keyword => 
      moduleLower.includes(keyword.toLowerCase())
    );
  });
}

function loadModuleHealth() {
  const modulePath = path.join(analyticsPath, 'module-health.json');
  if (!fs.existsSync(modulePath)) return {};
  return JSON.parse(fs.readFileSync(modulePath, 'utf8'));
}

function filterModuleHealth(moduleHealth, focus) {
  if (focus === 'general') return moduleHealth;
  
  const moduleKeywords = focusModules[focus] || [];
  const filtered = {};
  
  for (const [module, health] of Object.entries(moduleHealth)) {
    const moduleLower = module.toLowerCase();
    const matches = moduleKeywords.some(keyword => 
      moduleLower.includes(keyword.toLowerCase())
    );
    
    if (matches) {
      filtered[module] = health;
    }
  }
  
  return filtered;
}

function generateFocusReport(focus) {
  const events = loadEvents();
  const filteredEvents = filterEventsByModule(events, focus);
  const moduleHealth = loadModuleHealth();
  const filteredModuleHealth = filterModuleHealth(moduleHealth, focus);
  
  const criticalEvents = filteredEvents.filter(e => e.severity === 'critical');
  const highEvents = filteredEvents.filter(e => e.severity === 'high');
  const errorEvents = filteredEvents.filter(e => e.type === 'error');
  
  const unstableModules = [];
  for (const [module, health] of Object.entries(filteredModuleHealth)) {
    if (health && health.errorRate > 0.1) {
      unstableModules.push({ module, health });
    }
  }
  
  const report = {
    timestamp: new Date().toISOString(),
    focus: focus,
    summary: {
      totalEvents: filteredEvents.length,
      criticalEvents: criticalEvents.length,
      highEvents: highEvents.length,
      errorEvents: errorEvents.length,
      unstableModules: unstableModules.length
    },
    moduleHealth: filteredModuleHealth,
    recentEvents: filteredEvents.slice(-10),
    recommendedWorkflows: getRecommendedWorkflowsForFocus(focus, criticalEvents, unstableModules)
  };
  
  return report;
}

function getRecommendedWorkflowsForFocus(focus, criticalEvents, unstableModules) {
  const workflows = [];
  
  if (focus === 'fiscal') {
    workflows.push('/fiscal-check');
    workflows.push('/nfe-validation');
    if (criticalEvents.length > 0) {
      workflows.push('/incident-triage');
    }
  } else if (focus === 'financeiro') {
    workflows.push('/payments-check');
    workflows.push('/billing-validation');
    if (criticalEvents.length > 0) {
      workflows.push('/incident-triage');
    }
  } else if (focus === 'pdv') {
    workflows.push('/pdv-health-check');
    workflows.push('/sales-validation');
    if (criticalEvents.length > 0) {
      workflows.push('/incident-triage');
    }
  } else {
    if (criticalEvents.length > 0) {
      workflows.push('/incident-triage');
    }
    if (unstableModules.length > 0) {
      workflows.push('/quality-gate-review');
    }
  }
  
  return workflows;
}

function generateFocusMarkdown(report) {
  let md = '# Focus Mode Report\n\n';
  md += '**Focus:** ' + report.focus.toUpperCase() + '\n';
  md += '**Generated:** ' + new Date(report.timestamp).toLocaleString('pt-BR') + '\n\n';
  
  md += '## Summary\n\n';
  md += '- **Total Events:** ' + report.summary.totalEvents + '\n';
  md += '- **Critical Events:** ' + report.summary.criticalEvents + '\n';
  md += '- **High Events:** ' + report.summary.highEvents + '\n';
  md += '- **Error Events:** ' + report.summary.errorEvents + '\n';
  md += '- **Unstable Modules:** ' + report.summary.unstableModules + '\n\n';
  
  if (report.summary.criticalEvents > 0) {
    md += '## ⚠️ Critical Events\n\n';
    const criticalEvents = report.recentEvents.filter(e => e.severity === 'critical');
    criticalEvents.forEach(event => {
      md += '- **' + (event.module || 'Unknown') + '**: ' + (event.message || event.type) + '\n';
    });
    md += '\n';
  }
  
  if (Object.keys(report.moduleHealth).length > 0) {
    md += '## Module Health\n\n';
    for (const [module, health] of Object.entries(report.moduleHealth)) {
      const status = health.status || 'unknown';
      const errorRate = health.errorRate ? (health.errorRate * 100).toFixed(1) + '%' : 'N/A';
      md += '- **' + module + '**: ' + status.toUpperCase() + ' (error rate: ' + errorRate + ')\n';
    }
    md += '\n';
  }
  
  if (report.recommendedWorkflows.length > 0) {
    md += '## Recommended Workflows\n\n';
    report.recommendedWorkflows.forEach(workflow => {
      md += '- ' + workflow + '\n';
    });
    md += '\n';
  }
  
  md += '## Recent Events\n\n';
  report.recentEvents.forEach(event => {
    const time = new Date(event.timestamp).toLocaleTimeString('pt-BR');
    const severity = event.severity || 'INFO';
    md += '- [' + time + '] **' + severity + '** ' + (event.module || 'Unknown') + ': ' + (event.message || event.type) + '\n';
  });
  
  return md;
}

function saveFocusReport(report) {
  const reportPath = path.join(reportsPath, 'focus-' + report.focus + '-report.md');
  const markdown = generateFocusMarkdown(report);
  fs.writeFileSync(reportPath, markdown);
}

function saveFocusContext(focus) {
  const contextPath = path.join(analyticsPath, 'focus-context.json');
  const context = {
    currentFocus: focus,
    timestamp: new Date().toISOString()
  };
  fs.writeFileSync(contextPath, JSON.stringify(context, null, 2));
}

if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node focus-mode.js [options]');
    console.log('Options:');
    console.log('  --focus <module>  Set focus mode (fiscal, financeiro, pdv, general)');
    console.log('  --help            Show this help');
    console.log('');
    console.log('Examples:');
    console.log('  npm run focus:fiscal');
    console.log('  npm run focus:financeiro');
    console.log('  npm run focus:pdv');
    process.exit(0);
  }

  if (args.includes('--focus')) {
    const focusIndex = args.indexOf('--focus') + 1;
    
    if (focusIndex < args.length) {
      const focus = args[focusIndex];
      
      if (!focusModules[focus]) {
        console.error('Invalid focus mode. Available: fiscal, financeiro, pdv, general');
        process.exit(1);
      }
      
      console.log('[Focus Mode]');
      console.log('='.repeat(50));
      console.log('Focus: ' + focus.toUpperCase());
      console.log('');
      
      const report = generateFocusReport(focus);
      
      console.log('SUMMARY');
      console.log('Total Events: ' + report.summary.totalEvents);
      console.log('Critical Events: ' + report.summary.criticalEvents);
      console.log('High Events: ' + report.summary.highEvents);
      console.log('Unstable Modules: ' + report.summary.unstableModules);
      console.log('');
      
      console.log('RECOMMENDED WORKFLOWS');
      report.recommendedWorkflows.forEach(workflow => {
        console.log('- ' + workflow);
      });
      
      saveFocusReport(report);
      saveFocusContext(focus);
      
      console.log('');
      console.log('Report saved to: .dev-agents/reports/focus-' + focus + '-report.md');
      console.log('Focus context saved to: .dev-agents/analytics/focus-context.json');
    } else {
      console.error('Missing focus mode');
      process.exit(1);
    }
  }
}

module.exports = { generateFocusReport, filterEventsByModule, saveFocusContext };
