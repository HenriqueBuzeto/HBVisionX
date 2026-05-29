const { execSync } = require('child_process');
const fs = require('fs');
const path = require('path');

// Get repository root
const repoRoot = path.join(__dirname, '../../');
const backendDir = path.join(repoRoot, 'backend');
const reportsPath = path.join(repoRoot, '.dev-agents/reports');

// Execute git command safely
function execGit(cmd) {
  try {
    return execSync(cmd, { encoding: 'utf8', cwd: repoRoot }).trim();
  } catch (error) {
    return null;
  }
}

// Check for new migrations
function checkForNewMigrations() {
  const check = {
    timestamp: new Date().toISOString(),
    type: 'migration-safety-check',
    newMigrations: [],
    modifiedMigrations: [],
    summary: {
      totalChanges: 0,
      riskLevel: 'low'
    }
  };
  
  // Get changed files
  const changedFiles = execGit('git diff --name-only');
  if (!changedFiles) {
    return check;
  }
  
  const files = changedFiles.split('\n').filter(f => f.trim());
  
  // Check for migration files
  files.forEach(file => {
    if (file.includes('Migration') && file.endsWith('.cs')) {
      const isAdded = execGit(`git status ${file} --porcelain`);
      if (isAdded && isAdded.startsWith('A')) {
        check.newMigrations.push(file);
      } else {
        check.modifiedMigrations.push(file);
      }
    }
  });
  
  check.summary.totalChanges = check.newMigrations.length + check.modifiedMigrations.length;
  
  // Determine risk level
  if (check.newMigrations.length > 0) {
    check.summary.riskLevel = 'high';
  }
  if (check.modifiedMigrations.length > 0) {
    check.summary.riskLevel = 'critical';
  }
  
  return check;
}

// Save migration check
function saveMigrationCheck(check) {
  if (!fs.existsSync(reportsPath)) {
    fs.mkdirSync(reportsPath, { recursive: true });
  }
  
  const reportPath = path.join(reportsPath, 'migration-safety-check.json');
  fs.writeFileSync(reportPath, JSON.stringify(check, null, 2));
  
  const mdPath = path.join(reportsPath, 'migration-safety-check.md');
  const markdown = generateMarkdownReport(check);
  fs.writeFileSync(mdPath, markdown);
}

// Generate markdown report
function generateMarkdownReport(check) {
  let md = '# Migration Safety Check\n\n';
  md += `**Generated:** ${new Date(check.timestamp).toLocaleString('pt-BR')}\n\n`;
  
  md += '## Summary\n\n';
  md += `- **Total Changes:** ${check.summary.totalChanges}\n`;
  md += `- **New Migrations:** ${check.newMigrations.length}\n`;
  md += `- **Modified Migrations:** ${check.modifiedMigrations.length}\n`;
  md += `- **Risk Level:** ${check.summary.riskLevel.toUpperCase()}\n\n`;
  
  if (check.newMigrations.length > 0) {
    md += '## New Migrations\n\n';
    check.newMigrations.forEach(migration => {
      md += `- ${migration}\n`;
    });
    md += '\n⚠️ **Warning:** New migrations require careful review before deployment.\n\n';
  }
  
  if (check.modifiedMigrations.length > 0) {
    md += '## Modified Migrations\n\n';
    check.modifiedMigrations.forEach(migration => {
      md += `- ${migration}\n`;
    });
    md += '\n🔴 **Critical:** Modifying existing migrations is dangerous. Consider creating a new migration instead.\n\n';
  }
  
  if (check.summary.totalChanges === 0) {
    md += '✅ No migration changes detected.\n\n';
  }
  
  return md;
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node migration-safety-check.js [options]');
    console.log('Options:');
    console.log('  --check      Check migration safety');
    console.log('  --help       Show this help');
    process.exit(0);
  }

  if (args.includes('--check')) {
    console.log('[Migration Safety Check]');
    console.log('='.repeat(50));
    
    const check = checkForNewMigrations();
    
    console.log(`Total Changes: ${check.summary.totalChanges}`);
    console.log(`New Migrations: ${check.newMigrations.length}`);
    console.log(`Modified Migrations: ${check.modifiedMigrations.length}`);
    console.log(`Risk Level: ${check.summary.riskLevel.toUpperCase()}`);
    
    if (check.newMigrations.length > 0) {
      console.log('\nNew Migrations:');
      check.newMigrations.forEach(migration => {
        console.log(`  - ${migration}`);
      });
    }
    
    if (check.modifiedMigrations.length > 0) {
      console.log('\nModified Migrations:');
      check.modifiedMigrations.forEach(migration => {
        console.log(`  - ${migration}`);
      });
    }
    
    saveMigrationCheck(check);
    console.log(`\nReport saved to: .dev-agents/reports/migration-safety-check.md`);
  }
}

module.exports = { checkForNewMigrations, saveMigrationCheck };
