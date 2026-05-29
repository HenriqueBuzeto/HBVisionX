const fs = require('fs');
const path = require('path');

const repoRoot = path.join(__dirname, '../../');
const logsPath = path.join(repoRoot, '.dev-agents/logs');
const analyticsPath = path.join(repoRoot, '.dev-agents/analytics');
const snapshotsPath = path.join(repoRoot, '.dev-agents/snapshots');
const dailyPath = path.join(repoRoot, '.dev-agents/daily');

function loadRecentEvents(limit = 20) {
  const eventsPath = path.join(logsPath, 'events.jsonl');
  if (!fs.existsSync(eventsPath)) return [];
  
  const eventsText = fs.readFileSync(eventsPath, 'utf8');
  const events = eventsText.trim().split('\n').map(line => {
    try { return JSON.parse(line); } catch (e) { return null; }
  }).filter(e => e !== null);
  
  return events.slice(-limit);
}

function loadRecurringErrors() {
  const recurringPath = path.join(analyticsPath, 'recurring-errors.json');
  if (!fs.existsSync(recurringPath)) return [];
  return JSON.parse(fs.readFileSync(recurringPath, 'utf8'));
}

function loadLastHealthCheck() {
  const healthPath = path.join(snapshotsPath, 'last-health-check.json');
  if (!fs.existsSync(healthPath)) return null;
  return JSON.parse(fs.readFileSync(healthPath, 'utf8'));
}

function loadLastPredeploy() {
  const predeployPath = path.join(snapshotsPath, 'last-pre-deploy-check.json');
  if (!fs.existsSync(predeployPath)) return null;
  return JSON.parse(fs.readFileSync(predeployPath, 'utf8'));
}

function loadModuleHealth() {
  const modulePath = path.join(analyticsPath, 'module-health.json');
  if (!fs.existsSync(modulePath)) return {};
  return JSON.parse(fs.readFileSync(modulePath, 'utf8'));
}

function loadRiskScores() {
  const riskPath = path.join(analyticsPath, 'risk-scores.json');
  if (!fs.existsSync(riskPath)) return [];
  const data = JSON.parse(fs.readFileSync(riskPath, 'utf8'));
  return data.scores || [];
}

function getRecommendedWorkflows(events) {
  try {
    const { recommendWorkflows } = require('../intelligence/workflow-recommender');
    return recommendWorkflows(events);
  } catch (error) {
    return [];
  }
}

function generateDailyBriefing() {
  const events = loadRecentEvents();
  const recurringErrors = loadRecurringErrors();
  const healthCheck = loadLastHealthCheck();
  const predeploy = loadLastPredeploy();
  const moduleHealth = loadModuleHealth();
  const riskScores = loadRiskScores();
  const recommendedWorkflows = getRecommendedWorkflows(events);
  
  const latestRisk = riskScores.length > 0 ? riskScores[riskScores.length - 1] : null;
  
  const unstableModules = [];
  for (const [module, health] of Object.entries(moduleHealth)) {
    if (health && (health.errorRate > 0.1 || health.status === 'critical')) {
      unstableModules.push({ module, health });
    }
  }
  
  const recentIncidents = events.filter(e => e.severity === 'critical' || e.severity === 'high').slice(-5);
  
  const briefing = {
    timestamp: new Date().toISOString(),
    date: new Date().toLocaleDateString('pt-BR'),
    overall: {
      riskLevel: latestRisk ? latestRisk.level : 'unknown',
      riskScore: latestRisk ? latestRisk.score : 0,
      buildStatus: healthCheck ? healthCheck.buildStatus : 'unknown',
      backendStatus: healthCheck ? healthCheck.services?.backend : 'unknown',
      frontendStatus: healthCheck ? healthCheck.services?.frontend : 'unknown',
      dashboardStatus: healthCheck ? healthCheck.services?.dashboard : 'unknown'
    },
    incidents: {
      recent: recentIncidents,
      recurring: recurringErrors
    },
    modules: {
      unstable: unstableModules,
      health: moduleHealth
    },
    predeploy: predeploy,
    workflows: recommendedWorkflows
  };
  
  return briefing;
}

function saveDailySummary(briefing) {
  const summaryPath = path.join(dailyPath, 'daily-summary.md');
  
  let md = '# Daily Dev Briefing - Otica SaaS\n\n';
  md += '**Data:** ' + briefing.date + '\n';
  md += '**Gerado:** ' + new Date(briefing.timestamp).toLocaleString('pt-BR') + '\n\n';
  
  md += '## Status Geral\n\n';
  md += '- **Risco Atual:** ' + briefing.overall.riskLevel.toUpperCase() + ' (' + briefing.overall.riskScore + '/100)\n';
  md += '- **Build:** ' + briefing.overall.buildStatus + '\n';
  md += '- **Backend:** ' + briefing.overall.backendStatus + '\n';
  md += '- **Frontend:** ' + briefing.overall.frontendStatus + '\n';
  md += '- **Dashboard:** ' + briefing.overall.dashboardStatus + '\n\n';
  
  if (briefing.modules.unstable.length > 0) {
    md += '**Módulos em Atenção:**\n';
    briefing.modules.unstable.forEach(m => {
      md += '- ' + m.module + ' (taxa de erro: ' + (m.health.errorRate * 100).toFixed(1) + '%)\n';
    });
    md += '\n';
  } else {
    md += '**Módulos em Atenção:** Nenhum\n\n';
  }
  
  md += '## Incidentes Recentes\n\n';
  if (briefing.incidents.recent.length > 0) {
    briefing.incidents.recent.forEach(incident => {
      md += '- **' + (incident.module || 'Unknown') + '**: ' + incident.message + ' (' + incident.severity + ')\n';
    });
  } else {
    md += 'Nenhum incidente recente.\n';
  }
  md += '\n';
  
  md += '## Erros Recorrentes\n\n';
  if (briefing.incidents.recurring.length > 0) {
    briefing.incidents.recurring.forEach(error => {
      md += '- **' + error.pattern + '**: ' + error.count + ' ocorrências\n';
    });
  } else {
    md += 'Nenhum erro recorrente detectado.\n';
  }
  md += '\n';
  
  md += '## Recomendações para Hoje\n\n';
  
  if (briefing.overall.riskLevel === 'critical') {
    md += '- PRIORIDADE ALTA: Investigar risco crítico do sistema\n';
  }
  if (briefing.modules.unstable.length > 0) {
    md += '- Revisar módulos instáveis: ' + briefing.modules.unstable.map(m => m.module).join(', ') + '\n';
  }
  if (briefing.incidents.recent.length > 0) {
    md += '- Investigar ' + briefing.incidents.recent.length + ' incidentes recentes\n';
  }
  if (briefing.incidents.recurring.length > 0) {
    md += '- Corrigir ' + briefing.incidents.recurring.length + ' erros recorrentes\n';
  }
  if (briefing.predeploy && !briefing.predeploy.overall.ready) {
    md += '- Resolver blockers de pré-deploy\n';
  }
  md += '\n';
  
  md += '## Workflows Sugeridos\n\n';
  if (briefing.workflows.length > 0) {
    briefing.workflows.forEach(workflow => {
      md += '- /' + workflow.workflow + ': ' + workflow.reason + ' (confiança: ' + (workflow.confidence * 100).toFixed(0) + '%)\n';
    });
  } else {
    md += 'Nenhum workflow específico sugerido no momento.\n';
  }
  md += '\n';
  
  fs.writeFileSync(summaryPath, md);
}

function saveDailyHistory(briefing) {
  const historyPath = path.join(dailyPath, 'daily-history.jsonl');
  const line = JSON.stringify(briefing);
  fs.appendFileSync(historyPath, line + '\n');
}

if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node daily-briefing.js [options]');
    console.log('Options:');
    console.log('  --briefing   Generate daily briefing');
    console.log('  --help       Show this help');
    process.exit(0);
  }

  if (args.includes('--briefing')) {
    console.log('[Daily Dev Briefing]');
    console.log('='.repeat(50));
    
    const briefing = generateDailyBriefing();
    
    console.log('Data: ' + briefing.date);
    console.log('Risco: ' + briefing.overall.riskLevel.toUpperCase() + ' (' + briefing.overall.riskScore + '/100)');
    console.log('Build: ' + briefing.overall.buildStatus);
    console.log('Incidentes Recentes: ' + briefing.incidents.recent.length);
    console.log('Erros Recorrentes: ' + briefing.incidents.recurring.length);
    console.log('Módulos Instáveis: ' + briefing.modules.unstable.length);
    console.log('Workflows Sugeridos: ' + briefing.workflows.length);
    
    saveDailySummary(briefing);
    saveDailyHistory(briefing);
    console.log('\nSummary saved to: .dev-agents/daily/daily-summary.md');
  }
}

module.exports = { generateDailyBriefing, saveDailySummary, saveDailyHistory };
