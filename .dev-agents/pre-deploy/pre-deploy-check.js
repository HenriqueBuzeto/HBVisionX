const { generateCommitRiskSummary } = require('../git-intelligence/commit-risk-summary');
const { runTenantLeakageCheck } = require('../protection/tenant-leakage-check');
const { runRBACCheck } = require('../protection/rbac-check');
const { runDangerousPatternsCheck } = require('../protection/dangerous-patterns-check');
const { checkProcessHealth } = require('../runtime/process-health');
const { calculateSystemRisk } = require('../intelligence/risk-score-engine');
const fs = require('fs');
const path = require('path');

const repoRoot = path.join(__dirname, '../../');
const snapshotsPath = path.join(repoRoot, '.dev-agents/snapshots');
const reportsPath = path.join(repoRoot, '.dev-agents/reports');
const logsPath = path.join(repoRoot, '.dev-agents/logs');
const analyticsPath = path.join(repoRoot, '.dev-agents/analytics');

function runPreDeployCheck() {
  const check = {
    timestamp: new Date().toISOString(),
    checks: {},
    overall: {
      ready: false,
      riskLevel: 'low',
      blockers: [],
      warnings: [],
      recommendedWorkflows: []
    }
  };
  
  try {
    check.checks.git = generateCommitRiskSummary();
    check.overall.riskLevel = check.checks.git.overallRisk.level;
    
    if (check.checks.git.overallRisk.blockers.length > 0) {
      check.overall.blockers.push(...check.checks.git.overallRisk.blockers);
    }
    if (check.checks.git.overallRisk.warnings.length > 0) {
      check.overall.warnings.push(...check.checks.git.overallRisk.warnings);
    }
  } catch (error) {
    check.checks.git = { error: error.message };
  }
  
  try {
    check.checks.protection = {
      tenantLeakage: runTenantLeakageCheck(),
      rbac: runRBACCheck(),
      dangerousPatterns: runDangerousPatternsCheck()
    };
    
    if (check.checks.protection.tenantLeakage.summary.critical > 0) {
      check.overall.blockers.push('Critical tenant leakage issues found');
    }
    if (check.checks.protection.rbac.summary.critical > 0) {
      check.overall.blockers.push('Critical RBAC issues found');
    }
    if (check.checks.protection.dangerousPatterns.summary.critical > 0) {
      check.overall.blockers.push('Critical dangerous patterns found');
    }
    
    if (check.checks.protection.tenantLeakage.summary.high > 0) {
      check.overall.warnings.push('High risk tenant leakage issues');
    }
    if (check.checks.protection.rbac.summary.high > 0) {
      check.overall.warnings.push('High risk RBAC issues');
    }
  } catch (error) {
    check.checks.protection = { error: error.message };
  }
  
  try {
    check.checks.processHealth = checkProcessHealth();
    if (check.checks.processHealth.summary.health === 'offline') {
      check.overall.warnings.push('No processes running - system offline');
    }
  } catch (error) {
    check.checks.processHealth = { error: error.message };
  }
  
  try {
    const eventsPath = path.join(logsPath, 'events.jsonl');
    if (fs.existsSync(eventsPath)) {
      const eventsText = fs.readFileSync(eventsPath, 'utf8');
      const events = eventsText.trim().split('\n').map(line => {
        try { return JSON.parse(line); } catch (e) { return null; }
      }).filter(e => e !== null);
      
      check.checks.systemRisk = calculateSystemRisk(events);
      if (check.checks.systemRisk.hasCriticalRisk) {
        check.overall.blockers.push('Critical system risk detected');
      }
    }
  } catch (error) {
    check.checks.systemRisk = { error: error.message };
  }
  
  check.overall.ready = check.overall.blockers.length === 0;
  
  if (check.overall.blockers.length > 0) {
    check.overall.riskLevel = 'critical';
  } else if (check.overall.warnings.length > 5) {
    check.overall.riskLevel = 'high';
  } else if (check.overall.warnings.length > 0) {
    check.overall.riskLevel = 'medium';
  }
  
  if (check.overall.riskLevel === 'critical') {
    check.overall.recommendedWorkflows.push('/git-risk-review');
    check.overall.recommendedWorkflows.push('/saas-protection-check');
  } else if (check.overall.riskLevel === 'high') {
    check.overall.recommendedWorkflows.push('/git-risk-review');
  }
  
  return check;
}

function savePreDeployCheck(check) {
  if (!fs.existsSync(snapshotsPath)) {
    fs.mkdirSync(snapshotsPath, { recursive: true });
  }
  
  const snapshotPath = path.join(snapshotsPath, 'last-pre-deploy-check.json');
  fs.writeFileSync(snapshotPath, JSON.stringify(check, null, 2));
  
  const reportPath = path.join(reportsPath, 'pre-deploy-readiness.md');
  const markdown = generateMarkdownReport(check);
  fs.writeFileSync(reportPath, markdown);
}

function generateMarkdownReport(check) {
  let md = '# Pre-Deploy Readiness Report\n\n';
  md += '**Generated:** ' + new Date(check.timestamp).toLocaleString('pt-BR') + '\n\n';
  
  md += '## Overall Status\n\n';
  md += '**Ready:** ' + (check.overall.ready ? 'YES' : 'NO') + '\n';
  md += '**Risk Level:** ' + check.overall.riskLevel.toUpperCase() + '\n\n';
  
  if (check.overall.blockers.length > 0) {
    md += '## Blockers\n\n';
    check.overall.blockers.forEach(blocker => {
      md += '- ' + blocker + '\n';
    });
    md += '\n';
  }
  
  if (check.overall.warnings.length > 0) {
    md += '## Warnings\n\n';
    check.overall.warnings.forEach(warning => {
      md += '- ' + warning + '\n';
    });
    md += '\n';
  }
  
  if (check.overall.recommendedWorkflows.length > 0) {
    md += '## Recommended Workflows\n\n';
    check.overall.recommendedWorkflows.forEach(workflow => {
      md += '- ' + workflow + '\n';
    });
    md += '\n';
  }
  
  md += '## Check Details\n\n';
  
  if (check.checks.git) {
    md += '### Git Analysis\n';
    md += '- Risk Score: ' + check.checks.git.overallRisk.score + '/100\n';
    md += '- Risk Level: ' + check.checks.git.overallRisk.level.toUpperCase() + '\n\n';
  }
  
  if (check.checks.protection) {
    md += '### Protection Checks\n';
    if (check.checks.protection.tenantLeakage) {
      md += '- Tenant Leakage: ' + check.checks.protection.tenantLeakage.summary.total + ' findings\n';
    }
    if (check.checks.protection.rbac) {
      md += '- RBAC: ' + check.checks.protection.rbac.summary.total + ' findings\n';
    }
    if (check.checks.protection.dangerousPatterns) {
      md += '- Dangerous Patterns: ' + check.checks.protection.dangerousPatterns.summary.total + ' findings\n';
    }
    md += '\n';
  }
  
  if (check.checks.processHealth) {
    md += '### Process Health\n';
    md += '- Status: ' + check.checks.processHealth.summary.health.toUpperCase() + '\n';
    md += '- Running: ' + check.checks.processHealth.summary.running + '/' + check.checks.processHealth.summary.total + '\n\n';
  }
  
  return md;
}

if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node pre-deploy-check.js [options]');
    console.log('Options:');
    console.log('  --check      Run pre-deploy check');
    console.log('  --help       Show this help');
    process.exit(0);
  }

  if (args.includes('--check')) {
    console.log('[Pre-Deploy Check]');
    console.log('='.repeat(50));
    
    const check = runPreDeployCheck();
    
    console.log('Ready: ' + (check.overall.ready ? 'YES' : 'NO'));
    console.log('Risk Level: ' + check.overall.riskLevel.toUpperCase());
    console.log('Blockers: ' + check.overall.blockers.length);
    console.log('Warnings: ' + check.overall.warnings.length);
    
    if (check.overall.recommendedWorkflows.length > 0) {
      console.log('\nRecommended Workflows:');
      check.overall.recommendedWorkflows.forEach(workflow => {
        console.log('  ' + workflow);
      });
    }
    
    savePreDeployCheck(check);
    console.log('\nReport saved to: .dev-agents/reports/pre-deploy-readiness.md');
  }
}

module.exports = { runPreDeployCheck, savePreDeployCheck };
