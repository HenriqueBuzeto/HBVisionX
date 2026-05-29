const { execSync } = require('child_process');
const fs = require('fs');
const path = require('path');

// Get repository root
const repoRoot = path.join(__dirname, '../../');
const reportsPath = path.join(repoRoot, '.dev-agents/reports');
const snapshotsPath = path.join(repoRoot, '.dev-agents/snapshots');

// Risk factors by module
const MODULE_RISKS = {
  'Fiscal': { weight: 30, critical: true },
  'Financeiro': { weight: 30, critical: true },
  'RBAC': { weight: 25, critical: true },
  'MultiTenant': { weight: 25, critical: true },
  'PDV': { weight: 20, critical: false },
  'Migração': { weight: 20, critical: false },
  'General': { weight: 5, critical: false }
};

// File path to module mapping
function getModuleFromPath(filePath) {
  if (filePath.includes('fiscal') || filePath.includes('nfe') || filePath.includes('nfce')) return 'Fiscal';
  if (filePath.includes('finance') || filePath.includes('payment') || filePath.includes('asaas') || filePath.includes('billing')) return 'Financeiro';
  if (filePath.includes('rbac') || filePath.includes('permission') || filePath.includes('role') || filePath.includes('auth')) return 'RBAC';
  if (filePath.includes('tenant') || filePath.includes('branch') || filePath.includes('multi-tenant')) return 'MultiTenant';
  if (filePath.includes('pdv') || filePath.includes('caixa') || filePath.includes('sale')) return 'PDV';
  if (filePath.includes('migration') || filePath.includes('import') || filePath.includes('staging')) return 'Migração';
  return 'General';
}

// Execute git command safely
function execGit(cmd) {
  try {
    return execSync(cmd, { encoding: 'utf8', cwd: repoRoot }).trim();
  } catch (error) {
    return null;
  }
}

// Analyze git diff
function analyzeGitDiff() {
  const analysis = {
    timestamp: new Date().toISOString(),
    files: [],
    summary: {
      totalFiles: 0,
      totalAdditions: 0,
      totalDeletions: 0,
      modules: new Set(),
      criticalChanges: [],
      riskScore: 0
    }
  };

  // Get changed files
  const changedFiles = execGit('git diff --name-only');
  if (!changedFiles) {
    return { ...analysis, summary: { ...analysis.summary, totalFiles: 0 } };
  }

  const files = changedFiles.split('\n').filter(f => f.trim());
  analysis.summary.totalFiles = files.length;

  // Get diff stats
  const diffStat = execGit('git diff --stat');
  if (diffStat) {
    const lines = diffStat.split('\n');
    lines.forEach(line => {
      const match = line.match(/(\d+) insertions?\(\+\), (\d+) deletions?\(-\)/);
      if (match) {
        analysis.summary.totalAdditions += parseInt(match[1]);
        analysis.summary.totalDeletions += parseInt(match[2]);
      }
    });
  }

  // Analyze each file
  files.forEach(filePath => {
    const module = getModuleFromPath(filePath);
    const moduleRisk = MODULE_RISKS[module];
    
    const fileAnalysis = {
      path: filePath,
      module,
      riskWeight: moduleRisk.weight,
      critical: moduleRisk.critical,
      changes: {
        additions: 0,
        deletions: 0
      }
    };

    // Get file-specific diff
    const fileDiff = execGit(`git diff --stat "${filePath}"`);
    if (fileDiff) {
      const match = fileDiff.match(/(\d+) insertions?\(\+\), (\d+) deletions?\(-\)/);
      if (match) {
        fileAnalysis.changes.additions = parseInt(match[1]);
        fileAnalysis.changes.deletions = parseInt(match[2]);
      }
    }

    // Check for critical patterns
    const diffContent = execGit(`git diff "${filePath}"`);
    if (diffContent) {
      if (diffContent.includes('DROP TABLE') || diffContent.includes('TRUNCATE')) {
        fileAnalysis.critical = true;
        fileAnalysis.riskWeight += 20;
        analysis.summary.criticalChanges.push(`${filePath}: Destructive SQL detected`);
      }
      if (diffContent.includes('tenant_id') && diffContent.includes('WHERE')) {
        fileAnalysis.critical = true;
        analysis.summary.criticalChanges.push(`${filePath}: Tenant filter modification`);
      }
    }

    analysis.files.push(fileAnalysis);
    analysis.summary.modules.add(module);
    analysis.summary.riskScore += fileAnalysis.riskWeight;
  });

  analysis.summary.modules = Array.from(analysis.summary.modules);
  
  // Normalize risk score
  analysis.summary.riskScore = Math.min(analysis.summary.riskScore, 100);

  return analysis;
}

// Save analysis
function saveAnalysis(analysis) {
  // Ensure directories exist
  if (!fs.existsSync(reportsPath)) {
    fs.mkdirSync(reportsPath, { recursive: true });
  }
  if (!fs.existsSync(snapshotsPath)) {
    fs.mkdirSync(snapshotsPath, { recursive: true });
  }

  // Save JSON snapshot
  const snapshotPath = path.join(snapshotsPath, 'last-git-diff.json');
  fs.writeFileSync(snapshotPath, JSON.stringify(analysis, null, 2));

  // Save markdown report
  const reportPath = path.join(reportsPath, 'git-diff-analysis.md');
  const markdown = generateMarkdownReport(analysis);
  fs.writeFileSync(reportPath, markdown);
}

// Generate markdown report
function generateMarkdownReport(analysis) {
  let md = '# Git Diff Analysis\n\n';
  md += `**Generated:** ${new Date(analysis.timestamp).toLocaleString('pt-BR')}\n\n`;
  
  md += '## Summary\n\n';
  md += `- **Total Files Changed:** ${analysis.summary.totalFiles}\n`;
  md += `- **Total Additions:** ${analysis.summary.totalAdditions}\n`;
  md += `- **Total Deletions:** ${analysis.summary.totalDeletions}\n`;
  md += `- **Modules Affected:** ${analysis.summary.modules.join(', ')}\n`;
  md += `- **Risk Score:** ${analysis.summary.riskScore}/100\n\n`;

  if (analysis.summary.criticalChanges.length > 0) {
    md += '## ⚠️ Critical Changes\n\n';
    analysis.summary.criticalChanges.forEach(change => {
      md += `- ${change}\n`;
    });
    md += '\n';
  }

  md += '## Changed Files\n\n';
  analysis.files.forEach(file => {
    md += `### ${file.path}\n`;
    md += `- **Module:** ${file.module}\n`;
    md += `- **Risk Weight:** ${file.riskWeight}\n`;
    md += `- **Critical:** ${file.critical ? 'YES' : 'NO'}\n`;
    md += `- **Additions:** ${file.changes.additions}\n`;
    md += `- **Deletions:** ${file.changes.deletions}\n\n`;
  });

  return md;
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node git-diff-analyzer.js [options]');
    console.log('Options:');
    console.log('  --analyze    Analyze git diff');
    console.log('  --help       Show this help');
    process.exit(0);
  }

  if (args.includes('--analyze')) {
    console.log('[Git Diff Analysis]');
    console.log('='.repeat(50));
    
    const analysis = analyzeGitDiff();
    
    console.log(`Total Files: ${analysis.summary.totalFiles}`);
    console.log(`Risk Score: ${analysis.summary.riskScore}/100`);
    console.log(`Modules: ${analysis.summary.modules.join(', ')}`);
    
    if (analysis.summary.criticalChanges.length > 0) {
      console.log(`\nCritical Changes: ${analysis.summary.criticalChanges.length}`);
      analysis.summary.criticalChanges.forEach(change => {
        console.log(`  - ${change}`);
      });
    }

    saveAnalysis(analysis);
    console.log(`\nReport saved to: .dev-agents/reports/git-diff-analysis.md`);
    console.log(`Snapshot saved to: .dev-agents/snapshots/last-git-diff.json`);
  }
}

module.exports = { analyzeGitDiff, getModuleFromPath, MODULE_RISKS };
