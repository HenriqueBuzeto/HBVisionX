const fs = require('fs');
const path = require('path');

const repoRoot = path.join(__dirname, '../../');
const logsPath = path.join(repoRoot, '.dev-agents/logs');
const analyticsPath = path.join(repoRoot, '.dev-agents/analytics');

function loadEvents() {
  const eventsPath = path.join(logsPath, 'events.jsonl');
  if (!fs.existsSync(eventsPath)) return [];
  
  const eventsText = fs.readFileSync(eventsPath, 'utf8');
  return eventsText.trim().split('\n').map(line => {
    try { return JSON.parse(line); } catch (e) { return null; }
  }).filter(e => e !== null);
}

function calculatePriorityScore(event) {
  let score = 0;
  
  const severityScores = {
    critical: 100,
    high: 70,
    medium: 40,
    low: 10
  };
  
  if (event.severity) {
    score += severityScores[event.severity] || 0;
  }
  
  if (event.type === 'error') {
    score += 50;
  }
  
  if (event.type === 'incident') {
    score += 60;
  }
  
  const criticalModules = ['Fiscal', 'Financeiro', 'RBAC', 'MultiTenant', 'PDV'];
  if (event.module && criticalModules.includes(event.module)) {
    score += 30;
  }
  
  if (event.message && (
    event.message.includes('tenant') || 
    event.message.includes('leakage') ||
    event.message.includes('RBAC') ||
    event.message.includes('permission') ||
    event.message.includes('fiscal') ||
    event.message.includes('financeiro')
  )) {
    score += 40;
  }
  
  return Math.min(score, 100);
}

function prioritizeEvents(events) {
  return events.map(event => ({
    ...event,
    priorityScore: calculatePriorityScore(event),
    priorityLevel: getPriorityLevel(calculatePriorityScore(event))
  })).sort((a, b) => b.priorityScore - a.priorityScore);
}

function getPriorityLevel(score) {
  if (score >= 80) return 'CRITICAL';
  if (score >= 60) return 'HIGH';
  if (score >= 40) return 'MEDIUM';
  return 'LOW';
}

function filterNoise(events, threshold = 40) {
  return events.filter(event => calculatePriorityScore(event) >= threshold);
}

function generateNoiseReductionReport(events) {
  const prioritized = prioritizeEvents(events);
  const filtered = filterNoise(events);
  
  const report = {
    timestamp: new Date().toISOString(),
    totalEvents: events.length,
    prioritizedEvents: prioritized.length,
    filteredEvents: filtered.length,
    noiseRemoved: events.length - filtered.length,
    byPriorityLevel: {
      critical: prioritized.filter(e => e.priorityLevel === 'CRITICAL').length,
      high: prioritized.filter(e => e.priorityLevel === 'HIGH').length,
      medium: prioritized.filter(e => e.priorityLevel === 'MEDIUM').length,
      low: prioritized.filter(e => e.priorityLevel === 'LOW').length
    },
    topPriorities: prioritized.slice(0, 10)
  };
  
  return report;
}

function saveNoiseReductionReport(report) {
  const reportPath = path.join(analyticsPath, 'noise-reduction-report.json');
  fs.writeFileSync(reportPath, JSON.stringify(report, null, 2));
  
  const markdownPath = path.join(analyticsPath, 'noise-reduction-report.md');
  const markdown = generateMarkdownReport(report);
  fs.writeFileSync(markdownPath, markdown);
}

function generateMarkdownReport(report) {
  let md = '# Noise Reduction Report\n\n';
  md += '**Generated:** ' + new Date(report.timestamp).toLocaleString('pt-BR') + '\n\n';
  
  md += '## Summary\n\n';
  md += '- **Total Events:** ' + report.totalEvents + '\n';
  md += '- **Prioritized Events:** ' + report.prioritizedEvents + '\n';
  md += '- **Filtered Events:** ' + report.filteredEvents + '\n';
  md += '- **Noise Removed:** ' + report.noiseRemoved + '\n';
  md += '- **Noise Reduction:** ' + ((report.noiseRemoved / report.totalEvents) * 100).toFixed(1) + '%\n\n';
  
  md += '## Priority Distribution\n\n';
  md += '- **CRITICAL:** ' + report.byPriorityLevel.critical + '\n';
  md += '- **HIGH:** ' + report.byPriorityLevel.high + '\n';
  md += '- **MEDIUM:** ' + report.byPriorityLevel.medium + '\n';
  md += '- **LOW:** ' + report.byPriorityLevel.low + '\n\n';
  
  md += '## Top 10 Priorities\n\n';
  report.topPriorities.forEach((event, index) => {
    const icon = event.priorityLevel === 'CRITICAL' ? '🔴' :
                 event.priorityLevel === 'HIGH' ? '🟠' :
                 event.priorityLevel === 'MEDIUM' ? '🟡' : '🟢';
    md += icon + ' **' + (event.priorityLevel) + '** (' + event.priorityScore + '/100)\n';
    md += '   - Module: ' + (event.module || 'Unknown') + '\n';
    md += '   - Message: ' + (event.message || event.type) + '\n\n';
  });
  
  md += '## Noise Reduction Rules\n\n';
  md += '**LOW Priority (Hidden):**\n';
  md += '- Simple warnings\n';
  md += '- Low severity events\n';
  md += '- Non-critical modules\n\n';
  
  md += '**HIGH Priority (Shown):**\n';
  md += '- Build failures\n';
  md += '- Tenant leakage\n';
  md += '- RBAC bypass\n';
  md += '- Financial risk\n';
  md += '- Fiscal risk\n';
  md += '- Critical modules (Fiscal, Financeiro, PDV)\n\n';
  
  md += '**CRITICAL Priority (Alert):**\n';
  md += '- Security vulnerabilities\n';
  md += '- Data integrity issues\n';
  md += '- Production incidents\n';
  
  return md;
}

if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node noise-reduction.js [options]');
    console.log('Options:');
    console.log('  --reduce    Apply noise reduction');
    console.log('  --threshold <score>  Set priority threshold (default: 40)');
    console.log('  --help       Show this help');
    process.exit(0);
  }

  if (args.includes('--reduce')) {
    console.log('[Noise Reduction System]');
    console.log('='.repeat(50));
    
    const threshold = args.includes('--threshold') ? 
                    parseInt(args[args.indexOf('--threshold') + 1]) : 40;
    
    const events = loadEvents();
    const report = generateNoiseReductionReport(events);
    
    console.log('\nSUMMARY');
    console.log('Total Events: ' + report.totalEvents);
    console.log('Filtered Events: ' + report.filteredEvents);
    console.log('Noise Removed: ' + report.noiseRemoved);
    console.log('Noise Reduction: ' + ((report.noiseRemoved / report.totalEvents) * 100).toFixed(1) + '%');
    
    console.log('\nPRIORITY DISTRIBUTION');
    console.log('CRITICAL: ' + report.byPriorityLevel.critical);
    console.log('HIGH: ' + report.byPriorityLevel.high);
    console.log('MEDIUM: ' + report.byPriorityLevel.medium);
    console.log('LOW: ' + report.byPriorityLevel.low);
    
    saveNoiseReductionReport(report);
    console.log('\nReport saved to: .dev-agents/analytics/noise-reduction-report.md');
  }
}

module.exports = { prioritizeEvents, filterNoise, generateNoiseReductionReport, saveNoiseReductionReport };
