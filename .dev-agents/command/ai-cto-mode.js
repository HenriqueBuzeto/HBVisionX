const { generateDailyBriefing } = require('../daily/daily-briefing');
const { runIncidentInbox } = require('../inbox/incident-inbox');
const { runQualityGate } = require('../quality-gates/quality-gate');
const { checkProcessHealth } = require('../runtime/process-health');
const { generateCommitRiskSummary } = require('../git-intelligence/commit-risk-summary');
const fs = require('fs');
const path = require('path');

const repoRoot = path.join(__dirname, '../../');
const analyticsPath = path.join(repoRoot, '.dev-agents/analytics');
const snapshotsPath = path.join(repoRoot, '.dev-agents/snapshots');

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

function loadRecurringErrors() {
  const recurringPath = path.join(analyticsPath, 'recurring-errors.json');
  if (!fs.existsSync(recurringPath)) return [];
  return JSON.parse(fs.readFileSync(recurringPath, 'utf8'));
}

function generateAICTOSummary() {
  const briefing = generateDailyBriefing();
  const inbox = runIncidentInbox();
  const gate = runQualityGate();
  const health = checkProcessHealth();
  const gitRisk = generateCommitRiskSummary();
  const riskScores = loadRiskScores();
  const recurringErrors = loadRecurringErrors();
  const moduleHealth = loadModuleHealth();
  
  const latestRisk = riskScores.length > 0 ? riskScores[riskScores.length - 1] : null;
  
  const summary = {
    timestamp: new Date().toISOString(),
    date: new Date().toLocaleDateString('pt-BR'),
    situation: {
      build: health.summary.health,
      risk: briefing.overall.riskLevel.toUpperCase(),
      instability: identifyUnstableModules(moduleHealth),
      regressions: countRegressions(recurringErrors),
      rbacWarning: checkRBACWarning(gate),
      fiscalRisk: checkFiscalRisk(moduleHealth)
    },
    metrics: {
      errorsToday: inbox.summary.total,
      criticalIncidents: inbox.summary.criticalPriority,
      highPriorityIncidents: inbox.summary.highPriority,
      blockers: gate.blockers.length,
      warnings: gate.warnings.length,
      gitRiskScore: gitRisk.overallRisk.score
    },
    recommendations: generateRecommendations(briefing, inbox, gate, moduleHealth),
    priority: determineDailyPriority(briefing, inbox, gate, moduleHealth)
  };
  
  return summary;
}

function identifyUnstableModules(moduleHealth) {
  const unstable = [];
  for (const [module, health] of Object.entries(moduleHealth)) {
    if (health && health.errorRate > 0.1) {
      unstable.push(module + ' (taxa de erro: ' + (health.errorRate * 100).toFixed(1) + '%)');
    }
  }
  return unstable;
}

function countRegressions(recurringErrors) {
  return recurringErrors.length;
}

function checkRBACWarning(gate) {
  if (gate.checks.protection && gate.checks.protection.rbac) {
    return gate.checks.protection.rbac.summary.critical > 0 ? 'CRITICAL' : 
           gate.checks.protection.rbac.summary.high > 0 ? 'WARNING' : 'OK';
  }
  return 'UNKNOWN';
}

function checkFiscalRisk(moduleHealth) {
  if (moduleHealth.Fiscal) {
    return moduleHealth.Fiscal.errorRate > 0.1 ? 'HIGH' : 'LOW';
  }
  return 'UNKNOWN';
}

function generateRecommendations(briefing, inbox, gate, moduleHealth) {
  const recommendations = [];
  
  if (briefing.overall.riskLevel === 'critical') {
    recommendations.push('Investigar risco crítico do sistema imediatamente');
  }
  
  if (gate.blockers.length > 0) {
    recommendations.push('Resolver blockers de quality gate antes de deploy');
    const blockerText = gate.blockers.map(b => typeof b === 'string' ? b : b.check || b.message || JSON.stringify(b)).join(', ');
    recommendations.push('Revisar: ' + blockerText);
  }
  
  if (inbox.summary.criticalPriority > 0) {
    recommendations.push('Priorizar incidentes críticos: ' + inbox.summary.criticalPriority);
  }
  
  if (moduleHealth.Fiscal && moduleHealth.Fiscal.errorRate > 0.1) {
    recommendations.push('Revisar estabilidade do módulo Fiscal');
  }
  
  if (moduleHealth.Financeiro && moduleHealth.Financeiro.errorRate > 0.1) {
    recommendations.push('Revisar estabilidade do módulo Financeiro');
  }
  
  if (gate.checks.protection && gate.checks.protection.rbac && gate.checks.protection.rbac.summary.critical > 0) {
    recommendations.push('Corrigir RBAC issues críticos urgentemente');
  }
  
  if (recommendations.length === 0) {
    recommendations.push('Sistema estável, prosseguir com desenvolvimento normal');
  }
  
  return recommendations;
}

function determineDailyPriority(briefing, inbox, gate, moduleHealth) {
  if (briefing.overall.riskLevel === 'critical') {
    return 'CRITICAL - Investigar riscos do sistema';
  }
  
  if (gate.blockers.length > 0) {
    return 'HIGH - Resolver blockers de quality gate';
  }
  
  if (inbox.summary.criticalPriority > 0) {
    return 'HIGH - Resolver incidentes críticos';
  }
  
  if (moduleHealth.Fiscal && moduleHealth.Fiscal.errorRate > 0.1) {
    return 'MEDIUM - Estabilizar módulo Fiscal';
  }
  
  if (gate.warnings.length > 5) {
    return 'MEDIUM - Revisar warnings acumuladas';
  }
  
  return 'LOW - Desenvolvimento normal';
}

function generateCTOReport(summary) {
  let md = '# Engineering Executive Summary\n\n';
  md += '**Generated:** ' + new Date(summary.timestamp).toLocaleString('pt-BR') + '\n';
  md += '**Date:** ' + summary.date + '\n\n';
  
  md += '## Situação Atual\n\n';
  md += '- **Build:** ' + summary.situation.build.toUpperCase() + '\n';
  md += '- **Risk:** ' + summary.situation.risk + '\n';
  md += '- **Instabilidade:** ' + (summary.situation.instability.length > 0 ? summary.situation.instability.join(', ') : 'Nenhuma') + '\n';
  md += '- **Regressões:** ' + summary.situation.regressions + ' detectadas\n';
  md += '- **RBAC:** ' + summary.situation.rbacWarning + '\n';
  md += '- **Risco Fiscal:** ' + summary.situation.fiscalRisk + '\n\n';
  
  md += '## Métricas\n\n';
  md += '- **Erros Hoje:** ' + summary.metrics.errorsToday + '\n';
  md += '- **Incidentes Críticos:** ' + summary.metrics.criticalIncidents + '\n';
  md += '- **Incidentes Alta Prioridade:** ' + summary.metrics.highPriorityIncidents + '\n';
  md += '- **Blockers:** ' + summary.metrics.blockers + '\n';
  md += '- **Warnings:** ' + summary.metrics.warnings + '\n';
  md += '- **Git Risk Score:** ' + summary.metrics.gitRiskScore + '/100\n\n';
  
  md += '## Recomendações\n\n';
  summary.recommendations.forEach((rec, index) => {
    md += (index + 1) + '. ' + rec + '\n';
  });
  md += '\n';
  
  md += '## Prioridade do Dia\n\n';
  md += '**' + summary.priority + '**\n\n';
  
  if (summary.priority.includes('CRITICAL')) {
    md += '⚠️ **ALERTA:** Situação crítica requer atenção imediata\n\n';
  }
  
  if (summary.priority.includes('HIGH')) {
    md += '🔴 **ATENÇÃO:** Prioridade alta, resolver antes de continuar\n\n';
  }
  
  md += '## Decisão Sugerida\n\n';
  
  if (summary.priority.includes('CRITICAL') || summary.priority.includes('HIGH')) {
    md += '❌ **NÃO DEPLOYAR HOJE**\n';
    md += 'Resolver issues prioritários antes de considerar deploy\n';
  } else if (summary.priority.includes('MEDIUM')) {
    md += '⚠️ **DEPLOYAR COM CUIDADO**\n';
    md += 'Revisar warnings antes de deploy\n';
  } else {
    md += '✅ **DEPLOYAR NORMALMENTE**\n';
    md += 'Sistema estável, pode prosseguir com deploy\n';
  }
  
  return md;
}

function saveCTOReport(summary) {
  const reportPath = path.join(repoRoot, '.dev-agents/reports/ai-cto-summary.md');
  const markdown = generateCTOReport(summary);
  fs.writeFileSync(reportPath, markdown);
}

if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node ai-cto-mode.js [options]');
    console.log('Options:');
    console.log('  --cto        Generate AI CTO summary');
    console.log('  --help       Show this help');
    process.exit(0);
  }

  if (args.includes('--cto')) {
    console.log('[AI CTO Mode]');
    console.log('='.repeat(50));
    
    const summary = generateAICTOSummary();
    
    console.log('\nSITUAÇÃO ATUAL');
    console.log('Build: ' + summary.situation.build.toUpperCase());
    console.log('Risk: ' + summary.situation.risk);
    console.log('Instabilidade: ' + (summary.situation.instability.length > 0 ? summary.situation.instability.join(', ') : 'Nenhuma'));
    console.log('Regressões: ' + summary.situation.regressions);
    console.log('RBAC: ' + summary.situation.rbacWarning);
    console.log('Risco Fiscal: ' + summary.situation.fiscalRisk);
    
    console.log('\nMÉTRICAS');
    console.log('Erros Hoje: ' + summary.metrics.errorsToday);
    console.log('Incidentes Críticos: ' + summary.metrics.criticalIncidents);
    console.log('Blockers: ' + summary.metrics.blockers);
    console.log('Warnings: ' + summary.metrics.warnings);
    
    console.log('\nPRIORIDADE DO DIA');
    console.log(summary.priority);
    
    console.log('\nRECOMENDAÇÕES');
    summary.recommendations.forEach((rec, index) => {
      console.log((index + 1) + '. ' + rec);
    });
    
    saveCTOReport(summary);
    console.log('\nReport saved to: .dev-agents/reports/ai-cto-summary.md');
  }
}

module.exports = { generateAICTOSummary, saveCTOReport };
