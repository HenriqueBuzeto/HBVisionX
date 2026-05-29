const fs = require('fs');
const path = require('path');

// Get repository root
const repoRoot = path.join(__dirname, '../../');
const reportsPath = path.join(repoRoot, '.dev-agents/reports/protection');

// Scan for duplicate logic by function/method names
function scanForDuplicateLogic(directory) {
  const findings = [];
  const functionSignatures = {};
  
  if (!fs.existsSync(directory)) {
    return findings;
  }
  
  const files = getAllFiles(directory, ['.cs', '.ts', '.tsx', '.js', '.jsx']);
  
  for (const file of files) {
    const content = fs.readFileSync(file, 'utf8');
    const relativePath = path.relative(repoRoot, file);
    
    // Extract function/method signatures
    const patterns = [
      /public\s+\w+\s+\w+\s*\([^)]*\)/g,  // C# public method
      /private\s+\w+\s+\w+\s*\([^)]*\)/g, // C# private method
      /public\s+async\s+Task\w*\s+\w+\s*\([^)]*\)/g,  // C# async method
      /function\s+\w+\s*\([^)]*\)/g,  // JS function
      /const\s+\w+\s*=\s*\([^)]*\)\s*=>/g,  // JS arrow function
      /\w+\s*\([^)]*\)\s*{/g  // Generic function call
    ];
    
    for (const pattern of patterns) {
      const matches = content.match(pattern);
      if (matches) {
        matches.forEach(match => {
          const normalized = match.replace(/\s+/g, ' ').trim();
          
          if (!functionSignatures[normalized]) {
            functionSignatures[normalized] = [];
          }
          
          functionSignatures[normalized].push(relativePath);
        });
      }
    }
  }
  
  // Find duplicates
  for (const [signature, files] of Object.entries(functionSignatures)) {
    if (files.length > 1) {
      findings.push({
        signature,
        files,
        count: files.length
      });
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

// Run duplicate logic check
function runDuplicateLogicCheck() {
  const backendDir = path.join(repoRoot, 'backend/src');
  const appDir = path.join(repoRoot, 'app');
  
  const backendFindings = scanForDuplicateLogic(backendDir);
  const appFindings = scanForDuplicateLogic(appDir);
  
  const findings = [...backendFindings, ...appFindings];
  
  const report = {
    timestamp: new Date().toISOString(),
    type: 'duplicate-logic-check',
    findings,
    summary: {
      total: findings.length,
      high: findings.filter(f => f.count >= 3).length,
      medium: findings.filter(f => f.count === 2).length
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
  md += `- **Total Duplicates:** ${report.summary.total}\n`;
  md += `- **High (3+ occurrences):** ${report.summary.high}\n`;
  md += `- **Medium (2 occurrences):** ${report.summary.medium}\n\n`;

  if (report.findings.length > 0) {
    md += '## Duplicates\n\n';
    report.findings.forEach((finding, i) => {
      md += `### ${finding.signature}\n`;
      md += `**Count:** ${finding.count}\n\n`;
      finding.files.forEach(file => {
        md += `- ${file}\n`;
      });
      md += '\n';
    });
  } else {
    md += '✅ No duplicate logic found.\n\n';
  }

  return md;
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node duplicate-logic-check.js [options]');
    console.log('Options:');
    console.log('  --check      Run duplicate logic check');
    console.log('  --help       Show this help');
    process.exit(0);
  }

  if (args.includes('--check')) {
    console.log('[Duplicate Logic Check]');
    console.log('='.repeat(50));
    
    const report = runDuplicateLogicCheck();
    
    console.log(`Total Duplicates: ${report.summary.total}`);
    console.log(`High (3+): ${report.summary.high}`);
    console.log(`Medium (2): ${report.summary.medium}`);
    
    saveProtectionReport(report);
    console.log(`\nReport saved to: .dev-agents/reports/protection/duplicate-logic-check.md`);
  }
}

module.exports = { runDuplicateLogicCheck, saveProtectionReport };
