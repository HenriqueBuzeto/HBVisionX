const { generateCommitRiskSummary } = require('../git-intelligence/commit-risk-summary');
const { runTenantLeakageCheck } = require('../protection/tenant-leakage-check');
const { runRBACCheck } = require('../protection/rbac-check');
const { runDangerousPatternsCheck } = require('../protection/dangerous-patterns-check');
const { runPreDeployCheck } = require('../pre-deploy/pre-deploy-check');
const { calculateSystemRisk } = require('../intelligence/risk-score-engine');
const fs = require('fs');
const path = require('path');

// Get repository root
const repoRoot = path.join(__dirname, '../../');
const qualityGatesPath = path.join(repoRoot, '.dev-agents/quality-gates');
const analyticsPath = path.join(repoRoot, '.dev-agents/analytics');
const logsPath = path.join(repoRoot, '.dev-agents/logs');

// Load gate rules
function loadGateRules() {
  const rulesPath = path.join(qualityGatesPath, 'gate-rules.json');
  
  if (!fs.existsSync(rulesPath)) {
    return getDefaultRules();
  }
  
  return JSON.parse(fs.readFileSync(rulesPath, 'utf8'));
}

// Get default gate rules
function getDefaultRules() {
  return {
    criticalRisk: {
      level: 'blocked',
      threshold: 70,
      message: 'Critical risk level detected'
    },
    tenantLeakage: {
      level: 'blocked',
      threshold: 1,
      message: 'Tenant leakage detected'
    },
    rbacIssues: {
      level: 'blocked',
      threshold: 1,
      message: 'RBAC issues detected'
    },
    buildFailure: {
      level: 'blocked',
      threshold: 1,
      message: 'Build is failing'
    },
    fiscalCriticalError: {
      level: 'blocked',
      threshold: 1,
      message: 'Fiscal module has critical errors'
    },
    financeiroCriticalError: {
      level: 'blocked',
      threshold: 1,
      message: 'Financeiro module has critical errors'
    },
    envVarsMissing: {
      level: 'blocked',
      threshold: 1,
      message: 'Required environment variables missing'
    },
    warnings: {
      level: 'warning',
      message: 'Warnings detected, review recommended'
    }
  };
}

// Run quality gate check
function runQualityGate() {
  const rules = loadGateRules();
  
  const gate = {
    timestamp: new Date().toISOString(),
    passed: true,
    level: 'passed',
    blockers: [],
    warnings: [],
    recommendedActions: [],
    recommendedWorkflows: [],
    checks: {}
  };
  
  // 1. Git risk check
  try {
    const gitSummary = generateCommitRiskSummary();
    gate.checks.git = gitSummary;
    
    if (gitSummary.overall.riskScore >= rules.criticalRisk.threshold) {
      gate.passed = false;
      gate.level = 'blocked';
      gate.blockers.push({
        check: 'git-risk',
        severity: 'critical',
        message: rules.criticalRisk.message,
        value: gitSummary.overall.riskScore
      });
    }
  } catch (error) {
    gate.checks.git = { error: error.message };
  }
  
  // 2. Tenant leakage check
  try {
    const tenantLeakage = runTenantLeakageCheck();
    gate.checks.tenantLeakage = tenantLeakage;
    
    if (tenantLeakage.summary.critical > 0) {
      gate.passed = false;
      gate.level = 'blocked';
      gate.blockers.push({
        check: 'tenant-leakage',
        severity: 'critical',
        message: rules.tenantLeakage.message,
        value: tenantLeakage.summary.critical
      });
    }
    
    if (tenantLeakage.summary.high > 0) {
      gate.warnings.push({
        check: 'tenant-leakage',
        severity: 'high',
        message: 'High risk tenant leakage issues',
        value: tenantLeakage.summary.high
      });
    }
  } catch (error) {
    gate.checks.tenantLeakage = { error: error.message };
  }
  
  // 3. RBAC check
  try {
    const rbac = runRBACCheck();
    gate.checks.rbac = rbac;
    
    if (rbac.summary.critical > 0) {
      gate.passed = false;
      gate.level = 'blocked';
      gate.blockers.push({
        check: 'rbac',
        severity: 'critical',
        message: rules.rbacIssues.message,
        value: rbac.summary.critical
      });
    }
    
    if (rbac.summary.high > 0) {
      gate.warnings.push({
        check: 'rbac',
        severity: 'high',
        message: 'High risk RBAC issues',
        value: rbac.summary.high
      });
    }
  } catch (error) {
    gate.checks.rbac = { error: error.message };
  }
  
  // 4. Dangerous patterns check
  try {
    const dangerousPatterns = runDangerousPatternsCheck();
    gate.checks.dangerousPatterns = dangerousPatterns;
    
    if (dangerousPatterns.summary.critical > 0) {
      gate.passed = false;
      gate.level = 'blocked';
      gate.blockers.push({
        check: 'dangerous-patterns',
        severity: 'critical',
        message: 'Critical dangerous patterns detected',
        value: dangerousPatterns.summary.critical
      });
    }
  } catch (error) {
    gate.checks.dangerousPatterns = { error: error.message };
  }
  
  // 5. Pre-deploy check
  try {
    const predeploy = runPreDeployCheck();
    gate.checks.predeploy = predeploy;
    
    if (!predeploy.overall.ready) {
      gate.passed = false;
      gate.level = 'blocked';
      gate.blockers.push({
        check: 'predeploy',
        severity: 'critical',
        message: 'Pre-deploy check failed',
        value: predeploy.overall.blockers.length
      });
    }
  } catch (error) {
    gate.checks.predeploy = { error: error.message };
  }
  
  // 6. System risk check
  try {
    const eventsPath = path.join(logsPath, 'events.jsonl');
    if (fs.existsSync(eventsPath)) {
      const eventsText = fs.readFileSync(eventsPath, 'utf8');
      const events = eventsText.trim().split('\n').map(line => {
        try {
          return JSON.parse(line);
        } catch (e) {
          return null;
        }
      }).filter(e => e !== null);
      
      const riskScore = calculateSystemRisk(events);
      gate.checks.systemRisk = riskScore;
      
      if (riskScore.hasCriticalRisk) {
        gate.passed = false;
        gate.level = 'blocked';
        gate.blockers.push({
          check: 'system-risk',
          severity: 'critical',
          message: 'System has critical risk',
          value: riskScore.riskScore
        });
      }
    }
  } catch (error) {
    gate.checks.systemRisk = { error: error.message };
  }
  
  // Determine final level
  if (gate.passed) {
    gate.level = 'passed';
  } else if (gate.blockers.length > 0) {
    gate.level = 'blocked';
  } else if (gate.warnings.length > 0) {
    gate.level = 'warning';
  }
  
  // Generate recommended actions
  if (gate.level === 'blocked') {
    gate.recommendedActions.push('Resolve all blockers before proceeding');
    gate.recommendedActions.push('Run specific protection checks to identify issues');
  }
  if (gate.level === 'warning') {
    gate.recommendedActions.push('Review warnings before proceeding');
  }
  if (gate.level === 'passed') {
    gate.recommendedActions.push('Safe to proceed with deployment');
  }
  
  // Generate recommended workflows
  if (gate.level === 'blocked') {
    gate.recommendedWorkflows.push('/saas-protection-check');
    gate.recommendedWorkflows.push('/git-risk-review');
  } else if (gate.level === 'warning') {
    gate.recommendedWorkflows.push('/git-risk-review');
  }
  
  return gate;
}

// Save gate result
function saveGateResult(gate) {
  const resultPath = path.join(qualityGatesPath, 'gate-result.json');
  fs.writeFileSync(resultPath, JSON.stringify(gate, null, 2));
  
  const reportPath = path.join(qualityGatesPath, 'quality-report.md');
  const markdown = generateMarkdownReport(gate);
  fs.writeFileSync(reportPath, markdown);
}

// Generate markdown report
function generateMarkdownReport(gate) {
  let md = '# Quality Gate Report\n\n';
  md += `**Generated:** ${new Date(gate.timestamp).toLocaleString('pt-BR')}\n\n`;
  
  md += '## Result\n\n';
  const statusIcon = gate.passed ? '✅' : '❌';
  md += `**Status:** ${statusIcon} ${gate.level.toUpperCase()}\n\n`;
  
  if (gate.blockers.length > 0) {
    md += '## 🚫 Blockers\n\n';
    gate.blockers.forEach(blocker => {
      md += `- **${blocker.check}**: ${blocker.message}\n`;
      md += `  - Severity: ${blocker.severity}\n`;
      md += `  - Value: ${blocker.value}\n`;
    });
    md += '\n';
  }
  
  if (gate.warnings.length > 0) {
    md += '## ⚠️ Warnings\n\n';
    gate.warnings.forEach(warning => {
      md += `- **${warning.check}**: ${warning.message}\n`;
      md += `  - Severity: ${warning.severity}\n`;
      md += `  - Value: ${warning.value}\n`;
    });
    md += '\n';
  }
  
  if (gate.recommendedActions.length > 0) {
    md += '## Recommended Actions\n\n';
    gate.recommendedActions.forEach(action => {
      md += `- ${action}\n`;
    });
    md += '\n';
  }
  
  if (gate.recommendedWorkflows.length > 0) {
    md += '## Recommended Workflows\n\n';
    gate.recommendedWorkflows.forEach(workflow => {
      md += `- ${workflow}\n`;
    });
    md += '\n';
  }
  
  md += '## Check Details\n\n';
  for (const [key, value] of Object.entries(gate.checks)) {
    md += `### ${key}\n`;
    if (value.error) {
      md += `Error: ${value.error}\n`;
    } else if (value.summary) {
      md += `Total: ${value.summary.total}\n`;
      if (value.summary.critical) md += `Critical: ${value.summary.critical}\n`;
      if (value.summary.high) md += `High: ${value.summary.high}\n`;
    } else if (value.overall) {
      md += `Risk: ${value.overall.riskLevel} (${value.overall.riskScore})\n`;
    }
    md += '\n';
  }
  
  return md;
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node quality-gate.js [options]');
    console.log('Options:');
    console.log('  --check      Run quality gate check');
    console.log('  --help       Show this help');
    process.exit(0);
  }

  if (args.includes('--check')) {
    console.log('[Quality Gate Check]');
    console.log('='.repeat(50));
    
    const gate = runQualityGate();
    
    const statusIcon = gate.passed ? '✅' : '❌';
    console.log(`Status: ${statusIcon} ${gate.level.toUpperCase()}`);
    console.log(`Blockers: ${gate.blockers.length}`);
    console.log(`Warnings: ${gate.warnings.length}`);
    
    if (gate.recommendedActions.length > 0) {
      console.log('\nRecommended Actions:');
      gate.recommendedActions.forEach(action => {
        console.log(`  - ${action}`);
      });
    }
    
    saveGateResult(gate);
    console.log(`\nReport saved to: .dev-agents/quality-gates/quality-report.md`);
  }
}

module.exports = { runQualityGate, saveGateResult, loadGateRules };
