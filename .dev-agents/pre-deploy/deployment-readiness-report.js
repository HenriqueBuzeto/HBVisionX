const { runPreDeployCheck } = require('./pre-deploy-check');
const fs = require('fs');
const path = require('path');

// Get repository root
const repoRoot = path.join(__dirname, '../../');
const reportsPath = path.join(repoRoot, '.dev-agents/reports');

// Generate deployment readiness report
function generateDeploymentReadinessReport() {
  const preDeployCheck = runPreDeployCheck();
  
  const report = {
    timestamp: new Date().toISOString(),
    type: 'deployment-readiness',
    preDeployCheck,
    summary: {
      ready: preDeployCheck.overall.ready,
      riskLevel: preDeployCheck.overall.riskLevel,
      blockersCount: preDeployCheck.overall.blockers.length,
      warningsCount: preDeployCheck.overall.warnings.length,
      recommendation: preDeployCheck.overall.ready ? 'READY FOR DEPLOY' : 'NOT READY FOR DEPLOY'
    }
  };
  
  return report;
}

// Save deployment readiness report
function saveDeploymentReadinessReport(report) {
  const reportPath = path.join(reportsPath, 'deployment-readiness.json');
  fs.writeFileSync(reportPath, JSON.stringify(report, null, 2));
  
  const mdPath = path.join(reportsPath, 'deployment-readiness.md');
  const markdown = generateMarkdownReport(report);
  fs.writeFileSync(mdPath, markdown);
}

// Generate markdown report
function generateMarkdownReport(report) {
  let md = '# Deployment Readiness Report\n\n';
  md += `**Generated:** ${new Date(report.timestamp).toLocaleString('pt-BR')}\n\n`;
  
  md += '## Summary\n\n';
  md += `**Status:** ${report.summary.recommendation}\n`;
  md += `**Risk Level:** ${report.summary.riskLevel.toUpperCase()}\n`;
  md += `**Blockers:** ${report.summary.blockersCount}\n`;
  md += `**Warnings:** ${report.summary.warningsCount}\n\n`;
  
  md += '## Recommendation\n\n';
  if (report.summary.ready) {
    md += '✅ System is ready for deployment. Proceed with standard deployment process.\n\n';
  } else {
    md += '❌ System is NOT ready for deployment. Address blockers before deploying.\n\n';
  }
  
  md += '## Details\n\n';
  md += 'See pre-deploy-readiness.md for full details.\n';
  
  return md;
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node deployment-readiness-report.js [options]');
    console.log('Options:');
    console.log('  --generate   Generate deployment readiness report');
    console.log('  --help       Show this help');
    process.exit(0);
  }

  if (args.includes('--generate')) {
    console.log('[Deployment Readiness Report]');
    console.log('='.repeat(50));
    
    const report = generateDeploymentReadinessReport();
    
    console.log(`Status: ${report.summary.recommendation}`);
    console.log(`Risk Level: ${report.summary.riskLevel.toUpperCase()}`);
    
    saveDeploymentReadinessReport(report);
    console.log(`\nReport saved to: .dev-agents/reports/deployment-readiness.md`);
  }
}

module.exports = { generateDeploymentReadinessReport, saveDeploymentReadinessReport };
