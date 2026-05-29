const fs = require('fs');
const path = require('path');

// Get repository root
const repoRoot = path.join(__dirname, '../../');

// Expected environment variables (without values for security)
const EXPECTED_ENV_VARS = [
  'DATABASE_URL',
  'DATABASE_CONNECTION_STRING',
  'JWT_SECRET',
  'NEXTAUTH_SECRET',
  'ASAAS_API_KEY',
  'FOCUS_API_KEY',
  'SEFAZ_CSC_TOKEN',
  'API_BASE_URL',
  'FRONTEND_URL',
  'BACKEND_URL'
];

// Check environment variables
function checkEnvironmentVariables() {
  const check = {
    timestamp: new Date().toISOString(),
    type: 'env-vars-check',
    present: [],
    missing: [],
    summary: {
      total: EXPECTED_ENV_VARS.length,
      present: 0,
      missing: 0
    }
  };
  
  // Load .env file if exists
  const envPath = path.join(repoRoot, '.env');
  let envVars = {};
  
  if (fs.existsSync(envPath)) {
    const envContent = fs.readFileSync(envPath, 'utf8');
    envContent.split('\n').forEach(line => {
      const [key, value] = line.split('=');
      if (key && value) {
        envVars[key.trim()] = value.trim();
      }
    });
  }
  
  // Check each expected variable
  EXPECTED_ENV_VARS.forEach(varName => {
    const isPresent = envVars[varName] !== undefined;
    
    if (isPresent) {
      check.present.push(varName);
      check.summary.present++;
    } else {
      check.missing.push(varName);
      check.summary.missing++;
    }
  });
  
  return check;
}

// Save environment check
function saveEnvironmentCheck(check) {
  const reportsPath = path.join(repoRoot, '.dev-agents/reports');
  
  if (!fs.existsSync(reportsPath)) {
    fs.mkdirSync(reportsPath, { recursive: true });
  }
  
  const reportPath = path.join(reportsPath, 'env-vars-check.json');
  fs.writeFileSync(reportPath, JSON.stringify(check, null, 2));
  
  const mdPath = path.join(reportsPath, 'env-vars-check.md');
  const markdown = generateMarkdownReport(check);
  fs.writeFileSync(mdPath, markdown);
}

// Generate markdown report
function generateMarkdownReport(check) {
  let md = '# Environment Variables Check\n\n';
  md += `**Generated:** ${new Date(check.timestamp).toLocaleString('pt-BR')}\n\n`;
  
  md += '## Summary\n\n';
  md += `- **Total Expected:** ${check.summary.total}\n`;
  md += `- **Present:** ${check.summary.present}\n`;
  md += `- **Missing:** ${check.summary.missing}\n\n`;
  
  if (check.missing.length > 0) {
    md += '## Missing Variables\n\n';
    check.missing.forEach(varName => {
      md += `- ${varName}\n`;
    });
    md += '\n';
  }
  
  if (check.present.length > 0) {
    md += '## Present Variables\n\n';
    check.present.forEach(varName => {
      md += `- ${varName} (value hidden)\n`;
    });
    md += '\n';
  }
  
  if (check.summary.missing > 0) {
    md += '⚠️ **Warning:** Missing environment variables may cause deployment issues.\n\n';
  } else {
    md += '✅ All expected environment variables are present.\n\n';
  }
  
  return md;
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node env-vars-check.js [options]');
    console.log('Options:');
    console.log('  --check      Check environment variables');
    console.log('  --help       Show this help');
    process.exit(0);
  }

  if (args.includes('--check')) {
    console.log('[Environment Variables Check]');
    console.log('='.repeat(50));
    
    const check = checkEnvironmentVariables();
    
    console.log(`Total Expected: ${check.summary.total}`);
    console.log(`Present: ${check.summary.present}`);
    console.log(`Missing: ${check.summary.missing}`);
    
    if (check.missing.length > 0) {
      console.log('\nMissing Variables:');
      check.missing.forEach(varName => {
        console.log(`  - ${varName}`);
      });
    }
    
    saveEnvironmentCheck(check);
    console.log(`\nReport saved to: .dev-agents/reports/env-vars-check.md`);
  }
}

module.exports = { checkEnvironmentVariables, saveEnvironmentCheck };
