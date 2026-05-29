const fs = require('fs');
const path = require('path');

// Get repository root
const repoRoot = path.join(__dirname, '../../');
const reportsPath = path.join(repoRoot, '.dev-agents/reports/protection');

// Race condition patterns
const RACE_CONDITION_PATTERNS = [
  {
    pattern: /payment.*process/gi,
    description: 'Payment processing without idempotency check',
    severity: 'critical',
    context: ['idempotency', 'idempotent', 'unique']
  },
  {
    pattern: /fiscal.*job/gi,
    description: 'Fiscal job without locking',
    severity: 'critical',
    context: ['lock', 'mutex', 'semaphore']
  },
  {
    pattern: /series.*number/gi,
    description: 'Series number generation without atomic operation',
    severity: 'critical',
    context: ['atomic', 'transaction', 'sequence']
  },
  {
    pattern: /cash.*session/gi,
    description: 'Cash session update without locking',
    severity: 'high',
    context: ['lock', 'transaction', 'version']
  },
  {
    pattern: /stock.*movement/gi,
    description: 'Stock movement without transaction',
    severity: 'high',
    context: ['transaction', 'lock', 'isolation']
  },
  {
    pattern: /\.Add\(/gi,
    description: 'Database Add without transaction context',
    severity: 'medium',
    context: ['transaction', 'scope']
  },
  {
    pattern: /\.Update\(/gi,
    description: 'Database Update without transaction context',
    severity: 'medium',
    context: ['transaction', 'scope']
  }
];

// Scan for race condition risks
function scanForRaceConditions(directory) {
  const findings = [];
  
  if (!fs.existsSync(directory)) {
    return findings;
  }
  
  const files = getAllFiles(directory, ['.cs', '.ts', '.tsx', '.js', '.jsx']);
  
  for (const file of files) {
    const content = fs.readFileSync(file, 'utf8');
    const relativePath = path.relative(repoRoot, file);
    
    for (const { pattern, description, severity, context } of RACE_CONDITION_PATTERNS) {
      const matches = content.match(pattern);
      if (matches) {
        // Check if context keywords are present
        const hasContext = context.some(keyword => content.toLowerCase().includes(keyword));
        
        if (!hasContext) {
          findings.push({
            file: relativePath,
            pattern: description,
            severity,
            count: matches.length,
            missingContext: context
          });
        }
      }
    }
  }
  
  return findings;
}

// Helper to get all files
function getAllFiles(dir, extensions) {
  const files = [];
  
  if (!fs.existsSync(dir)) {
    return files;
  }
  
  const items = fs.readdirSync(dir, { withFileTypes: true });
  
  for (const item of items) {
    const fullPath = path.join(dir, item.name);
    
    if (item.isDirectory()) {
      files.push(...getAllFiles(fullPath, extensions));
    } else if (item.isFile()) {
      const ext = path.extname(item.name);
      if (extensions.includes(ext)) {
        files.push(fullPath);
      }
    }
  }
  
  return files;
}

// Run race condition check
function runRaceConditionCheck() {
  const backendDir = path.join(repoRoot, 'backend/src');
  const appDir = path.join(repoRoot, 'app');
  
  const backendFindings = scanForRaceConditions(backendDir);
  const appFindings = scanForRaceConditions(appDir);
  
  const findings = [...backendFindings, ...appFindings];
  
  const report = {
    timestamp: new Date().toISOString(),
    type: 'race-condition-check',
    findings,
    summary: {
      total: findings.length,
      critical: findings.filter(f => f.severity === 'critical').length,
      high: findings.filter(f => f.severity === 'high').length,
      medium: findings.filter(f => f.severity === 'medium').length
    }
  };
  
  return report;
}

// Save report
function saveProtectionReport(report) {
  if (!fs.existsSync(reportsPath)) {
    fs.mkdirSync(reportsPath, { recursive: true });
  }
  
  const reportPath = path.join(reportsPath, `${report.type}.json`);
  fs.writeFileSync(reportPath, JSON.stringify(report, null, 2));
  
  const mdPath = path.join(reportsPath, `${report.type}.md`);
  const markdown = generateMarkdownReport(report);
  fs.writeFileSync(mdPath, markdown);
}

// Generate markdown report
function generateMarkdownReport(report) {
  let md = `# ${report.type.replace(/-/g, ' ').toUpperCase()}\n\n`;
  md += `**Generated:** ${new Date(report.timestamp).toLocaleString('pt-BR')}\n\n`;
  
  md += '## Summary\n\n';
  md += `- **Total Findings:** ${report.summary.total}\n`;
  md += `- **Critical:** ${report.summary.critical}\n`;
  md += `- **High:** ${report.summary.high}\n`;
  md += `- **Medium:** ${report.summary.medium}\n\n`;

  if (report.findings.length > 0) {
    md += '## Findings\n\n';
    report.findings.forEach((finding, i) => {
      const severityIcon = finding.severity === 'critical' ? '🔴' : finding.severity === 'high' ? '🟠' : '🟡';
      md += `${severityIcon} **${finding.file}**\n`;
      md += `   - Issue: ${finding.pattern}\n`;
      md += `   - Severity: ${finding.severity}\n`;
      md += `   - Missing Context: ${finding.missingContext.join(', ')}\n\n`;
    });
  } else {
    md += '✅ No race condition risks found.\n\n';
  }

  return md;
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node race-condition-check.js [options]');
    console.log('Options:');
    console.log('  --check      Run race condition check');
    console.log('  --help       Show this help');
    process.exit(0);
  }

  if (args.includes('--check')) {
    console.log('[Race Condition Check]');
    console.log('='.repeat(50));
    
    const report = runRaceConditionCheck();
    
    console.log(`Total Findings: ${report.summary.total}`);
    console.log(`Critical: ${report.summary.critical}`);
    console.log(`High: ${report.summary.high}`);
    
    saveProtectionReport(report);
    console.log(`\nReport saved to: .dev-agents/reports/protection/race-condition-check.md`);
  }
}

module.exports = { runRaceConditionCheck, saveProtectionReport };
