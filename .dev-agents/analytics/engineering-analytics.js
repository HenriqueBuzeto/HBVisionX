const fs = require('fs');
const path = require('path');

const repoRoot = path.join(__dirname, '../../');
const logsPath = path.join(repoRoot, '.dev-agents/logs');
const analyticsPath = path.join(repoRoot, '.dev-agents/analytics');
const timelinePath = path.join(repoRoot, '.dev-agents/timeline');
const engineeringAnalyticsPath = path.join(analyticsPath, 'engineering');

function loadEvents() {
  const eventsPath = path.join(logsPath, 'events.jsonl');
  if (!fs.existsSync(eventsPath)) return [];
  
  const eventsText = fs.readFileSync(eventsPath, 'utf8');
  return eventsText.trim().split('\n').map(line => {
    try { return JSON.parse(line); } catch (e) { return null; }
  }).filter(e => e !== null);
}

function loadTimeline() {
  const timelineJsonPath = path.join(timelinePath, 'timeline.jsonl');
  if (!fs.existsSync(timelineJsonPath)) return [];
  
  const timelineText = fs.readFileSync(timelineJsonPath, 'utf8');
  return timelineText.trim().split('\n').map(line => {
    try { return JSON.parse(line); } catch (e) { return null; }
  }).filter(e => e !== null);
}

function loadModuleHealth() {
  const modulePath = path.join(analyticsPath, 'module-health.json');
  if (!fs.existsSync(modulePath)) return {};
  return JSON.parse(fs.readFileSync(modulePath, 'utf8'));
}

function loadRiskScores() {
  const riskPath = path.join(analyticsPath, 'risk-scores.json');
  if (!fs.existsSync(riskPath)) return { scores: [] };
  return JSON.parse(fs.readFileSync(riskPath, 'utf8'));
}

function calculateEngineeringMetrics() {
  const events = loadEvents();
  const timeline = loadTimeline();
  const moduleHealth = loadModuleHealth();
  const riskScores = loadRiskScores();
  
  const metrics = {
    timestamp: new Date().toISOString(),
    date: new Date().toLocaleDateString('pt-BR'),
    errorsPerDay: calculateErrorsPerDay(events),
    mostUnstableModules: identifyMostUnstableModules(moduleHealth),
    averageResolutionTime: calculateAverageResolutionTime(timeline),
    buildFailures: countBuildFailures(timeline),
    mostUsedWorkflows: identifyMostUsedWorkflows(timeline),
    regressionsPerWeek: calculateRegressionsPerWeek(events),
    riskTrend: calculateRiskTrend(riskScores),
    moduleErrorRates: calculateModuleErrorRates(events),
    incidentSeverityDistribution: calculateSeverityDistribution(events)
  };
  
  return metrics;
}

function calculateErrorsPerDay(events) {
  const errorsByDate = {};
  
  events.forEach(event => {
    if (event.type === 'error' || event.severity === 'critical' || event.severity === 'high') {
      const date = new Date(event.timestamp).toDateString();
      errorsByDate[date] = (errorsByDate[date] || 0) + 1;
    }
  });
  
  const dates = Object.keys(errorsByDate);
  if (dates.length === 0) return 0;
  
  const totalErrors = Object.values(errorsByDate).reduce((a, b) => a + b, 0);
  return (totalErrors / dates.length).toFixed(1);
}

function identifyMostUnstableModules(moduleHealth) {
  const unstable = [];
  
  for (const [module, health] of Object.entries(moduleHealth)) {
    if (health && health.errorRate) {
      unstable.push({
        module: module,
        errorRate: health.errorRate,
        status: health.status
      });
    }
  }
  
  unstable.sort((a, b) => b.errorRate - a.errorRate);
  return unstable.slice(0, 5);
}

function calculateAverageResolutionTime(timeline) {
  const incidentEntries = timeline.filter(entry => entry.type === 'incident');
  
  if (incidentEntries.length < 2) return 'N/A';
  
  let totalTime = 0;
  let count = 0;
  
  for (let i = 1; i < incidentEntries.length; i++) {
    const current = new Date(incidentEntries[i].timestamp);
    const previous = new Date(incidentEntries[i - 1].timestamp);
    const diff = (current - previous) / (1000 * 60);
    
    if (diff > 0 && diff < 1440) {
      totalTime += diff;
      count++;
    }
  }
  
  if (count === 0) return 'N/A';
  return (totalTime / count).toFixed(0) + ' minutes';
}

function countBuildFailures(timeline) {
  return timeline.filter(entry => entry.type === 'build' && entry.data.status === 'failed').length;
}

function identifyMostUsedWorkflows(timeline) {
  const workflowCounts = {};
  
  timeline.forEach(entry => {
    if (entry.type === 'workflow' && entry.data.workflow) {
      workflowCounts[entry.data.workflow] = (workflowCounts[entry.data.workflow] || 0) + 1;
    }
  });
  
  const sorted = Object.entries(workflowCounts).sort((a, b) => b[1] - a[1]);
  return sorted.slice(0, 5).map(([name, count]) => ({ name, count }));
}

function calculateRegressionsPerWeek(events) {
  const oneWeekAgo = new Date(Date.now() - 7 * 24 * 60 * 60 * 1000);
  const recentEvents = events.filter(event => new Date(event.timestamp) > oneWeekAgo);
  
  return recentEvents.filter(event => event.type === 'regression' || event.message && event.message.includes('regression')).length;
}

function calculateRiskTrend(riskScores) {
  if (!riskScores.scores || riskScores.scores.length < 2) return 'insufficient data';
  
  const recent = riskScores.scores.slice(-7);
  const firstHalf = recent.slice(0, Math.floor(recent.length / 2));
  const secondHalf = recent.slice(Math.floor(recent.length / 2));
  
  const firstAvg = firstHalf.reduce((sum, r) => sum + r.score, 0) / firstHalf.length;
  const secondAvg = secondHalf.reduce((sum, r) => sum + r.score, 0) / secondHalf.length;
  
  if (secondAvg > firstAvg + 10) return 'increasing';
  if (secondAvg < firstAvg - 10) return 'decreasing';
  return 'stable';
}

function calculateModuleErrorRates(events) {
  const moduleErrors = {};
  
  events.forEach(event => {
    if (event.module && (event.type === 'error' || event.severity === 'critical' || event.severity === 'high')) {
      moduleErrors[event.module] = (moduleErrors[event.module] || 0) + 1;
    }
  });
  
  const totalEvents = events.length;
  const rates = {};
  
  for (const [module, count] of Object.entries(moduleErrors)) {
    rates[module] = ((count / totalEvents) * 100).toFixed(1) + '%';
  }
  
  return rates;
}

function calculateSeverityDistribution(events) {
  const distribution = {
    critical: 0,
    high: 0,
    medium: 0,
    low: 0
  };
  
  events.forEach(event => {
    if (event.severity) {
      distribution[event.severity] = (distribution[event.severity] || 0) + 1;
    }
  });
  
  return distribution;
}

function saveEngineeringMetrics(metrics) {
  if (!fs.existsSync(engineeringAnalyticsPath)) {
    fs.mkdirSync(engineeringAnalyticsPath, { recursive: true });
  }
  
  const metricsPath = path.join(engineeringAnalyticsPath, 'engineering-metrics.json');
  fs.writeFileSync(metricsPath, JSON.stringify(metrics, null, 2));
  
  const reportPath = path.join(engineeringAnalyticsPath, 'engineering-analytics-report.md');
  const markdown = generateAnalyticsReport(metrics);
  fs.writeFileSync(reportPath, markdown);
}

function generateAnalyticsReport(metrics) {
  let md = '# Engineering Analytics Report\n\n';
  md += '**Generated:** ' + new Date(metrics.timestamp).toLocaleString('pt-BR') + '\n';
  md += '**Date:** ' + metrics.date + '\n\n';
  
  md += '## Key Metrics\n\n';
  md += '- **Errors per Day:** ' + metrics.errorsPerDay + '\n';
  md += '- **Average Resolution Time:** ' + metrics.averageResolutionTime + '\n';
  md += '- **Build Failures:** ' + metrics.buildFailures + '\n';
  md += '- **Regressions per Week:** ' + metrics.regressionsPerWeek + '\n';
  md += '- **Risk Trend:** ' + metrics.riskTrend + '\n\n';
  
  md += '## Most Unstable Modules\n\n';
  if (metrics.mostUnstableModules.length > 0) {
    metrics.mostUnstableModules.forEach((mod, index) => {
      md += (index + 1) + '. **' + mod.module + '** - ' + (mod.errorRate * 100).toFixed(1) + '% error rate (' + mod.status + ')\n';
    });
  } else {
    md += 'No unstable modules detected.\n';
  }
  md += '\n';
  
  md += '## Most Used Workflows\n\n';
  if (metrics.mostUsedWorkflows.length > 0) {
    metrics.mostUsedWorkflows.forEach((wf, index) => {
      md += (index + 1) + '. **' + wf.name + '** - ' + wf.count + ' uses\n';
    });
  } else {
    md += 'No workflow usage data available.\n';
  }
  md += '\n';
  
  md += '## Module Error Rates\n\n';
  if (Object.keys(metrics.moduleErrorRates).length > 0) {
    for (const [module, rate] of Object.entries(metrics.moduleErrorRates)) {
      md += '- **' + module + '**: ' + rate + '\n';
    }
  } else {
    md += 'No module error rate data available.\n';
  }
  md += '\n';
  
  md += '## Incident Severity Distribution\n\n';
  md += '- **Critical:** ' + metrics.incidentSeverityDistribution.critical + '\n';
  md += '- **High:** ' + metrics.incidentSeverityDistribution.high + '\n';
  md += '- **Medium:** ' + metrics.incidentSeverityDistribution.medium + '\n';
  md += '- **Low:** ' + metrics.incidentSeverityDistribution.low + '\n\n';
  
  md += '## Recommendations\n\n';
  
  if (metrics.errorsPerDay > 5) {
    md += '- ⚠️ High error rate detected. Consider code review process improvement.\n';
  }
  
  if (metrics.buildFailures > 3) {
    md += '- 🔨 Frequent build failures. Review build process and dependencies.\n';
  }
  
  if (metrics.riskTrend === 'increasing') {
    md += '- 📈 Risk trend is increasing. Review recent changes.\n';
  }
  
  if (metrics.mostUnstableModules.length > 0 && metrics.mostUnstableModules[0].errorRate > 0.2) {
    md += '- 🐛 ' + metrics.mostUnstableModules[0].module + ' is highly unstable. Prioritize stabilization.\n';
  }
  
  if (metrics.averageResolutionTime !== 'N/A' && parseFloat(metrics.averageResolutionTime) > 120) {
    md += '- ⏱️ Average resolution time is high. Consider improving debugging process.\n';
  }
  
  if (metrics.regressionsPerWeek > 2) {
    md += '- 🔄 High regression rate. Improve testing coverage.\n';
  }
  
  return md;
}

if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node engineering-analytics.js [options]');
    console.log('Options:');
    console.log('  --analytics  Calculate engineering metrics');
    console.log('  --help       Show this help');
    process.exit(0);
  }

  if (args.includes('--analytics')) {
    console.log('[Engineering Analytics]');
    console.log('='.repeat(50));
    
    const metrics = calculateEngineeringMetrics();
    
    console.log('\nKEY METRICS');
    console.log('Errors per Day: ' + metrics.errorsPerDay);
    console.log('Average Resolution Time: ' + metrics.averageResolutionTime);
    console.log('Build Failures: ' + metrics.buildFailures);
    console.log('Regressions per Week: ' + metrics.regressionsPerWeek);
    console.log('Risk Trend: ' + metrics.riskTrend);
    
    console.log('\nMOST UNSTABLE MODULES');
    metrics.mostUnstableModules.forEach((mod, index) => {
      console.log((index + 1) + '. ' + mod.module + ' - ' + (mod.errorRate * 100).toFixed(1) + '%');
    });
    
    saveEngineeringMetrics(metrics);
    console.log('\nReport saved to: .dev-agents/analytics/engineering/engineering-analytics-report.md');
  }
}

module.exports = { calculateEngineeringMetrics, saveEngineeringMetrics };
