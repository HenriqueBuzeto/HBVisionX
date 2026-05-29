const { analyzeGitDiff } = require('./git-diff-analyzer');
const { calculateChangedFilesRisk } = require('./changed-files-risk');
const { analyzeGitLog } = require('./git-log-correlator');
const fs = require('fs');
const path = require('path');

// Get repository root
const repoRoot = path.join(__dirname, '../../');
const reportsPath = path.join(repoRoot, '.dev-agents/reports');

// Generate commit risk summary
function generateCommitRiskSummary() {
  const diffAnalysis = analyzeGitDiff();
  const riskAnalysis = calculateChangedFilesRisk(diffAnalysis);
  const logAnalysis = analyzeGitLog();

  const summary = {
    timestamp: new Date().toISOString(),
    diffAnalysis,
    riskAnalysis,
    logAnalysis,
    overallRisk: {
      score: 0,
      level: 'low',
      blockers: [],
      warnings: [],
      recommendedActions: []
    }
  };

  // Calculate overall risk
  summary.overallRisk.score = Math.max(
    diffAnalysis.summary.riskScore,
    riskAnalysis.summary.totalRisk,
    logAnalysis.summary.correlatedIncidents * 10
  );

  // Determine risk level
  if (summary.overallRisk.score >= 70) {
    summary.overallRisk.level = 'critical';
  } else if (summary.overallRisk.score >= 50) {
    summary.overallRisk.level = 'high';
  } else if (summary.overallRisk.score >= 30) {
    summary.overallRisk.level = 'medium';
  } else {
    summary.overallRisk.level = 'low';
  }

  // Identify blockers
  if (riskAnalysis.summary.criticalFiles > 0) {
    summary.overallRisk.blockers.push('Critical files changed - requires immediate review');
  }
  if (diffAnalysis.summary.criticalChanges.length > 0) {
    summary.overallRisk.blockers.push('Critical changes detected (destructive SQL, tenant filter modification)');
  }
  if (logAnalysis.summary.correlatedIncidents > 0) {
    summary.overallRisk.blockers.push('Recent commits correlated with incidents');
  }

  // Identify warnings
  if (riskAnalysis.summary.highRiskFiles > 0) {
    summary.overallRisk.warnings.push('High risk files changed');
  }
  if (diffAnalysis.summary.modules.includes('Fiscal')) {
    summary.overallRisk.warnings.push('Fiscal module affected - requires careful review');
  }
  if (diffAnalysis.summary.modules.includes('Financeiro')) {
    summary.overallRisk.warnings.push('Financeiro module affected - requires careful review');
  }

  // Recommended actions
  if (summary.overallRisk.level === 'critical') {
    summary.overallRisk.recommendedActions.push('Do not deploy without full review');
    summary.overallRisk.recommendedActions.push('Run pre-deploy check');
    summary.overallRisk.recommendedActions.push('Review all critical files');
  } else if (summary.overallRisk.level === 'high') {
    summary.overallRisk.recommendedActions.push('Review high risk files before deploy');
    summary.overallRisk.recommendedActions.push('Consider running protection checks');
  } else {
    summary.overallRisk.recommendedActions.push('Standard review recommended');
  }

  return summary;
}

// Save summary
function saveCommitRiskSummary(summary) {
  const reportPath = path.join(reportsPath, 'commit-risk-summary.md');
  
  let md = '# Commit Risk Summary\n\n';
  md += `**Generated:** ${new Date(summary.timestamp).toLocaleString('pt-BR')}\n\n`;
  
  md += '## Overall Risk\n\n';
  md += `**Risk Score:** ${summary.overallRisk.score}/100\n`;
  md += `**Risk Level:** ${summary.overallRisk.level.toUpperCase()}\n\n`;

  if (summary.overallRisk.blockers.length > 0) {
    md += '## 🚫 Blockers\n\n';
    summary.overallRisk.blockers.forEach(blocker => {
      md += `- ${blocker}\n`;
    });
    md += '\n';
  }

  if (summary.overallRisk.warnings.length > 0) {
    md += '## ⚠️ Warnings\n\n';
    summary.overallRisk.warnings.forEach(warning => {
      md += `- ${warning}\n`;
    });
    md += '\n';
  }

  md += '## ✅ Recommended Actions\n\n';
  summary.overallRisk.recommendedActions.forEach(action => {
    md += `- ${action}\n`;
  });
  md += '\n';

  md += '## Details\n\n';
  md += `**Files Changed:** ${summary.diffAnalysis.summary.totalFiles}\n`;
  md += `**Modules Affected:** ${summary.diffAnalysis.summary.modules.join(', ')}\n`;
  md += `**Critical Files:** ${summary.riskAnalysis.summary.criticalFiles}\n`;
  md += `**High Risk Files:** ${summary.riskAnalysis.summary.highRiskFiles}\n`;
  md += `**Correlated Incidents:** ${summary.logAnalysis.summary.correlatedIncidents}\n\n`;

  fs.writeFileSync(reportPath, md);
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node commit-risk-summary.js [options]');
    console.log('Options:');
    console.log('  --analyze    Generate commit risk summary');
    console.log('  --help       Show this help');
    process.exit(0);
  }

  if (args.includes('--analyze')) {
    console.log('[Commit Risk Summary]');
    console.log('='.repeat(50));
    
    const summary = generateCommitRiskSummary();
    
    console.log(`Overall Risk Score: ${summary.overallRisk.score}/100`);
    console.log(`Risk Level: ${summary.overallRisk.level.toUpperCase()}`);
    
    if (summary.overallRisk.blockers.length > 0) {
      console.log(`\nBlockers: ${summary.overallRisk.blockers.length}`);
      summary.overallRisk.blockers.forEach(blocker => {
        console.log(`  - ${blocker}`);
      });
    }
    
    if (summary.overallRisk.warnings.length > 0) {
      console.log(`\nWarnings: ${summary.overallRisk.warnings.length}`);
      summary.overallRisk.warnings.forEach(warning => {
        console.log(`  - ${warning}`);
      });
    }

    saveCommitRiskSummary(summary);
    console.log(`\nSummary saved to: .dev-agents/reports/commit-risk-summary.md`);
  }
}

module.exports = { generateCommitRiskSummary, saveCommitRiskSummary };
