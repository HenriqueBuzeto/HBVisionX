const fs = require('fs');
const path = require('path');
const { execSync } = require('child_process');

// Get repository root
const repoRoot = path.join(__dirname, '../../');
const reportsPath = path.join(repoRoot, '.dev-agents/reports/protection');

// Tenant leakage patterns
const TENANT_PATTERNS = [
  {
    pattern: /\.Where\(.*\)\.ToListAsync\(\)/gi,
    description: 'Query without tenant filter',
    severity: 'critical'
  },
  {
    pattern: /\.FirstOrDefault\(\)/gi,
    description: 'FirstOrDefault without tenant context',
    severity: 'high'
  },
  {
    pattern: /DbContext\.\w+\.Add\(/gi,
    description: 'Direct DbContext usage without tenant',
    severity: 'critical'
  },
  {
    pattern: /SELECT \* FROM/gi,
    description: 'SELECT * without tenant filter',
    severity: 'critical'
  },
  {
    pattern: /FROM \w+ WHERE/gi,
    description: 'Query without tenant_id in WHERE clause',
    severity: 'high'
  }
];

// Scan files for tenant leakage
function scanForTenantLeakage(directory) {
  const findings = [];
  
  if (!fs.existsSync(directory)) {
    return findings;
  }
  
  const files = getAllFiles(directory, ['.cs', '.sql']);
  
  for (const file of files) {
    const content = fs.readFileSync(file, 'utf8');
    const relativePath = path.relative(repoRoot, file);
    
    for (const { pattern, description, severity } of TENANT_PATTERNS) {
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

// Run tenant leakage check
function runTenantLeakageCheck() {
  const backendDir = path.join(repoRoot, 'backend/src');
  const findings = scanForTenantLeakage(backendDir);
  
  const report = {
    timestamp: new Date().toISOString(),
    type: 'tenant-leakage-check',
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
    md += '✅ No tenant leakage issues found.\n\n';
  }

  return md;
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node tenant-leakage-check.js [options]');
    console.log('Options:');
    console.log('  --check      Run tenant leakage check');
    console.log('  --help       Show this help');
    process.exit(0);
  }

  if (args.includes('--check')) {
    console.log('[Tenant Leakage Check]');
    console.log('='.repeat(50));
    
    const report = runTenantLeakageCheck();
    
    console.log(`Total Findings: ${report.summary.total}`);
    console.log(`Critical: ${report.summary.critical}`);
    console.log(`High: ${report.summary.high}`);
    
    saveProtectionReport(report);
    console.log(`\nReport saved to: .dev-agents/reports/protection/tenant-leakage-check.md`);
  }
}

module.exports = { runTenantLeakageCheck, saveProtectionReport };
