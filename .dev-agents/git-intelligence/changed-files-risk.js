const { analyzeGitDiff, getModuleFromPath, MODULE_RISKS } = require('./git-diff-analyzer');
const fs = require('fs');
const path = require('path');

// Get repository root
const repoRoot = path.join(__dirname, '../../');
const reportsPath = path.join(repoRoot, '.dev-agents/reports');

// Calculate risk score for changed files
function calculateChangedFilesRisk(diffAnalysis) {
  const riskAnalysis = {
    timestamp: new Date().toISOString(),
    files: [],
    summary: {
      totalRisk: 0,
      highRiskFiles: 0,
      mediumRiskFiles: 0,
      lowRiskFiles: 0,
      criticalFiles: 0
    }
  };

  diffAnalysis.files.forEach(file => {
    let riskScore = file.riskWeight;
    
    // Adjust risk based on change size
    const totalChanges = file.changes.additions + file.changes.deletions;
    if (totalChanges > 100) riskScore += 10;
    if (totalChanges > 500) riskScore += 20;
    
    // Adjust risk based on file type
    if (file.path.endsWith('.cs')) riskScore += 5; // Backend changes
    if (file.path.endsWith('.sql') || file.path.includes('migration')) riskScore += 15;
    if (file.path.includes('controller') || file.path.includes('Controller')) riskScore += 10;
    
    // Normalize score
    riskScore = Math.min(riskScore, 100);
    
    let riskLevel;
    if (riskScore >= 70) riskLevel = 'critical';
    else if (riskScore >= 50) riskLevel = 'high';
    else if (riskScore >= 30) riskLevel = 'medium';
    else riskLevel = 'low';

    const fileRisk = {
      path: file.path,
      module: file.module,
      riskScore,
      riskLevel,
      critical: file.critical,
      changes: file.changes
    };

    riskAnalysis.files.push(fileRisk);
    riskAnalysis.summary.totalRisk += riskScore;
    
    if (riskLevel === 'critical') riskAnalysis.summary.criticalFiles++;
    else if (riskLevel === 'high') riskAnalysis.summary.highRiskFiles++;
    else if (riskLevel === 'medium') riskAnalysis.summary.mediumRiskFiles++;
    else riskAnalysis.summary.lowRiskFiles++;
  });

  // Normalize total risk
  riskAnalysis.summary.totalRisk = Math.min(riskAnalysis.summary.totalRisk, 100);

  return riskAnalysis;
}

// Save risk analysis
function saveRiskAnalysis(riskAnalysis) {
  const reportPath = path.join(reportsPath, 'changed-files-risk.md');
  
  let md = '# Changed Files Risk Analysis\n\n';
  md += `**Generated:** ${new Date(riskAnalysis.timestamp).toLocaleString('pt-BR')}\n\n`;
  
  md += '## Summary\n\n';
  md += `- **Total Risk Score:** ${riskAnalysis.summary.totalRisk}/100\n`;
  md += `- **Critical Files:** ${riskAnalysis.summary.criticalFiles}\n`;
  md += `- **High Risk Files:** ${riskAnalysis.summary.highRiskFiles}\n`;
  md += `- **Medium Risk Files:** ${riskAnalysis.summary.mediumRiskFiles}\n`;
  md += `- **Low Risk Files:** ${riskAnalysis.summary.lowRiskFiles}\n\n`;

  md += '## Files by Risk Level\n\n';
  
  const critical = riskAnalysis.files.filter(f => f.riskLevel === 'critical');
  const high = riskAnalysis.files.filter(f => f.riskLevel === 'high');
  const medium = riskAnalysis.files.filter(f => f.riskLevel === 'medium');
  const low = riskAnalysis.files.filter(f => f.riskLevel === 'low');

  if (critical.length > 0) {
    md += '### 🔴 Critical\n';
    critical.forEach(f => {
      md += `- ${f.path} (${f.riskScore}/100)\n`;
    });
    md += '\n';
  }

  if (high.length > 0) {
    md += '### 🟠 High Risk\n';
    high.forEach(f => {
      md += `- ${f.path} (${f.riskScore}/100)\n`;
    });
    md += '\n';
  }

  if (medium.length > 0) {
    md += '### 🟡 Medium Risk\n';
    medium.forEach(f => {
      md += `- ${f.path} (${f.riskScore}/100)\n`;
    });
    md += '\n';
  }

  if (low.length > 0) {
    md += '### 🟢 Low Risk\n';
    low.forEach(f => {
      md += `- ${f.path} (${f.riskScore}/100)\n`;
    });
    md += '\n';
  }

  fs.writeFileSync(reportPath, md);
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node changed-files-risk.js [options]');
    console.log('Options:');
    console.log('  --analyze    Calculate risk for changed files');
    console.log('  --help       Show this help');
    process.exit(0);
  }

  if (args.includes('--analyze')) {
    console.log('[Changed Files Risk Analysis]');
    console.log('='.repeat(50));
    
    const diffAnalysis = analyzeGitDiff();
    const riskAnalysis = calculateChangedFilesRisk(diffAnalysis);
    
    console.log(`Total Risk Score: ${riskAnalysis.summary.totalRisk}/100`);
    console.log(`Critical Files: ${riskAnalysis.summary.criticalFiles}`);
    console.log(`High Risk Files: ${riskAnalysis.summary.highRiskFiles}`);
    console.log(`Medium Risk Files: ${riskAnalysis.summary.mediumRiskFiles}`);
    console.log(`Low Risk Files: ${riskAnalysis.summary.lowRiskFiles}`);
    
    saveRiskAnalysis(riskAnalysis);
    console.log(`\nReport saved to: .dev-agents/reports/changed-files-risk.md`);
  }
}

module.exports = { calculateChangedFilesRisk, saveRiskAnalysis };
