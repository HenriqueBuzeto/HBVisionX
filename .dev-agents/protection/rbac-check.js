const fs = require('fs');
const path = require('path');

// Get repository root
const repoRoot = path.join(__dirname, '../../');
const reportsPath = path.join(repoRoot, '.dev-agents/reports/protection');

// RBAC patterns
const RBAC_PATTERNS = [
  {
    pattern: /\[HttpGet\]/gi,
    description: 'HttpGet without Authorize attribute',
    severity: 'high',
    filePattern: /Controller\.cs$/i
  },
  {
    pattern: /\[HttpPost\]/gi,
    description: 'HttpPost without Authorize attribute',
    severity: 'high',
    filePattern: /Controller\.cs$/i
  },
  {
    pattern: /public async Task<IActionResult> \w+\(/gi,
    description: 'Public action without Authorize',
    severity: 'medium',
    filePattern: /Controller\.cs$/i
  },
  {
    pattern: /\/admin/gi,
    description: 'Admin route without explicit permission check',
    severity: 'critical',
    filePattern: /\.(cs|tsx?)$/i
  },
  {
    pattern: /\/api/gi,
    description: 'API endpoint without Authorize',
    severity: 'high',
    filePattern: /\.cs$/i
  }
];

// Check if file has Authorize attribute
function hasAuthorize(content) {
  return /\[Authorize\]/gi.test(content) || 
         /\[Authorize\(/gi.test(content) ||
         /RequireAuthorization\(\)/gi.test(content);
}

// Scan files for RBAC issues
function scanForRBACIssues(directory) {
  const findings = [];
  
  if (!fs.existsSync(directory)) {
    return findings;
  }
  
  const files = getAllFiles(directory, ['.cs', '.tsx', '.ts']);
  
  for (const file of files) {
    const content = fs.readFileSync(file, 'utf8');
    const relativePath = path.relative(repoRoot, file);
    
    for (const { pattern, description, severity, filePattern } of RBAC_PATTERNS) {
      if (filePattern && !filePattern.test(file)) continue;
      
      const matches = content.match(pattern);
      if (matches) {
        // Check if it has Authorize
        if (!hasAuthorize(content)) {
          findings.push({
            file: relativePath,
            pattern: description,
            severity,
            count: matches.length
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

// Run RBAC check
function runRBACCheck() {
  const backendDir = path.join(repoRoot, 'backend/src');
  const appDir = path.join(repoRoot, 'app');
  
  const backendFindings = scanForRBACIssues(backendDir);
  const appFindings = scanForRBACIssues(appDir);
  
  const findings = [...backendFindings, ...appFindings];
  
  const report = {
    timestamp: new Date().toISOString(),
    type: 'rbac-check',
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
      md += `   - Issue: ${finding.pattern}\n`;
      md += `   - Severity: ${finding.severity}\n`;
      md += `   - Count: ${finding.count}\n\n`;
    });
  } else {
    md += '✅ No RBAC issues found.\n\n';
  }

  return md;
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node rbac-check.js [options]');
    console.log('Options:');
    console.log('  --check      Run RBAC check');
    console.log('  --help       Show this help');
    process.exit(0);
  }

  if (args.includes('--check')) {
    console.log('[RBAC Check]');
    console.log('='.repeat(50));
    
    const report = runRBACCheck();
    
    console.log(`Total Findings: ${report.summary.total}`);
    console.log(`Critical: ${report.summary.critical}`);
    console.log(`High: ${report.summary.high}`);
    
    saveProtectionReport(report);
    console.log(`\nReport saved to: .dev-agents/reports/protection/rbac-check.md`);
  }
}

module.exports = { runRBACCheck, saveProtectionReport };
