const fs = require('fs');
const path = require('path');

// Get repository root
const repoRoot = path.join(__dirname, '../../');
const reportsPath = path.join(repoRoot, '.dev-agents/reports/protection');

// Dangerous patterns
const DANGEROUS_PATTERNS = [
  {
    pattern: /DROP TABLE/gi,
    description: 'DROP TABLE statement',
    severity: 'critical'
  },
  {
    pattern: /TRUNCATE TABLE/gi,
    description: 'TRUNCATE TABLE statement',
    severity: 'critical'
  },
  {
    pattern: /DELETE FROM \w+$/gi,
    description: 'DELETE without WHERE clause',
    severity: 'critical'
  },
  {
    pattern: /DELETE FROM \w+\s*$/gi,
    description: 'DELETE without WHERE clause (variant)',
    severity: 'critical'
  },
  {
    pattern: /TODO.*critical/gi,
    description: 'Critical TODO comment',
    severity: 'high'
  },
  {
    pattern: /TODO.*security/gi,
    description: 'Security TODO comment',
    severity: 'high'
  },
  {
    pattern: /TODO.*fix/gi,
    description: 'Fix TODO comment',
    severity: 'medium'
  },
  {
    pattern: /HACK/gi,
    description: 'HACK comment',
    severity: 'high'
  },
  {
    pattern: /FIXME/gi,
    description: 'FIXME comment',
    severity: 'high'
  },
  {
    pattern: /\/\/.*mock/gi,
    description: 'Mock comment in production code',
    severity: 'medium'
  },
  {
    pattern: /password\s*=\s*["\'][^"\']+["\']/gi,
    description: 'Hardcoded password',
    severity: 'critical'
  },
  {
    pattern: /api_key\s*=\s*["\'][^"\']+["\']/gi,
    description: 'Hardcoded API key',
    severity: 'critical'
  },
  {
    pattern: /secret\s*=\s*["\'][^"\']+["\']/gi,
    description: 'Hardcoded secret',
    severity: 'critical'
  },
  {
    pattern: /token\s*=\s*["\'][^"\']+["\']/gi,
    description: 'Hardcoded token',
    severity: 'critical'
  },
  {
    pattern: /\/\/.*bypass/gi,
    description: 'Bypass comment',
    severity: 'critical'
  },
  {
    pattern: /\/\/.*skip.*auth/gi,
    description: 'Skip authentication comment',
    severity: 'critical'
  }
];

// Scan files for dangerous patterns
function scanForDangerousPatterns(directory) {
  const findings = [];
  
  if (!fs.existsSync(directory)) {
    return findings;
  }
  
  const files = getAllFiles(directory, ['.cs', '.ts', '.tsx', '.js', '.jsx', '.sql']);
  
  for (const file of files) {
    const content = fs.readFileSync(file, 'utf8');
    const relativePath = path.relative(repoRoot, file);
    
    for (const { pattern, description, severity } of DANGEROUS_PATTERNS) {
      const matches = content.match(pattern);
      if (matches) {
        findings.push({
          file: relativePath,
          pattern: description,
          severity,
          count: matches.length
        });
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

// Run dangerous patterns check
function runDangerousPatternsCheck() {
  const backendDir = path.join(repoRoot, 'backend/src');
  const appDir = path.join(repoRoot, 'app');
  
  const backendFindings = scanForDangerousPatterns(backendDir);
  const appFindings = scanForDangerousPatterns(appDir);
  
  const findings = [...backendFindings, ...appFindings];
  
  const report = {
    timestamp: new Date().toISOString(),
    type: 'dangerous-patterns-check',
    findings,
    summary: {
      total: findings.length,
      critical: findings.filter(f => f.severity === 'critical').length,
      high: findings.filter(f => f.severity === 'high').length,
      medium: findings.filter(f => f.severity === 'medium').length,
      low: findings.filter(f => f.severity === 'low').length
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
  md += `- **Medium:** ${report.summary.medium}\n`;
  md += `- **Low:** ${report.summary.low}\n\n`;

  if (report.findings.length > 0) {
    md += '## Findings\n\n';
    report.findings.forEach((finding, i) => {
      const severityIcon = finding.severity === 'critical' ? '🔴' : finding.severity === 'high' ? '🟠' : '🟡';
      md += `${severityIcon} **${finding.file}**\n`;
      md += `   - Pattern: ${finding.pattern}\n`;
      md += `   - Severity: ${finding.severity}\n`;
      md += `   - Count: ${finding.count}\n\n`;
    });
  } else {
    md += '✅ No dangerous patterns found.\n\n';
  }

  return md;
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node dangerous-patterns-check.js [options]');
    console.log('Options:');
    console.log('  --check      Run dangerous patterns check');
    console.log('  --help       Show this help');
    process.exit(0);
  }

  if (args.includes('--check')) {
    console.log('[Dangerous Patterns Check]');
    console.log('='.repeat(50));
    
    const report = runDangerousPatternsCheck();
    
    console.log(`Total Findings: ${report.summary.total}`);
    console.log(`Critical: ${report.summary.critical}`);
    console.log(`High: ${report.summary.high}`);
    
    saveProtectionReport(report);
    console.log(`\nReport saved to: .dev-agents/reports/protection/dangerous-patterns-check.md`);
  }
}

module.exports = { runDangerousPatternsCheck, saveProtectionReport };
