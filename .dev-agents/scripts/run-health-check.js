const fs = require('fs');
const path = require('path');
const { execSync } = require('child_process');

// Get repository root (assumes scripts is in .dev-agents/scripts)
const repoRoot = path.join(__dirname, '../../');
const configPath = path.join(__dirname, '../config/agents.config.json');
const config = JSON.parse(fs.readFileSync(configPath, 'utf8'));

const writeEvent = require('./write-event');

function runCommand(command, cwd) {
  try {
    const output = execSync(command, {
      cwd: cwd || process.cwd(),
      encoding: 'utf8',
      stdio: 'pipe'
    });
    return { success: true, output };
  } catch (error) {
    return { 
      success: false, 
      error: error.message,
      output: error.stdout || ''
    };
  }
}

function runHealthCheck() {
  console.log('[Health Check Started]');
  console.log('='.repeat(50));

  const results = [];
  const projectRoot = path.join(__dirname, '../../');

  // Frontend typecheck
  console.log('\n[1/3] Running frontend typecheck...');
  const typecheckResult = runCommand(config.validationCommands.frontend, projectRoot);
  results.push({
    name: 'Frontend Typecheck',
    ...typecheckResult
  });
  console.log(typecheckResult.success ? '[✓] Passed' : '[✗] Failed');

  // Frontend build
  console.log('\n[2/3] Running frontend build...');
  const buildResult = runCommand(config.validationCommands.frontendBuild, projectRoot);
  results.push({
    name: 'Frontend Build',
    ...buildResult
  });
  console.log(buildResult.success ? '[✓] Passed' : '[✗] Failed');

  // Backend build
  console.log('\n[3/3] Running backend build...');
  const backendPath = path.join(projectRoot, 'backend');
  const backendResult = runCommand(config.validationCommands.backend, backendPath);
  results.push({
    name: 'Backend Build',
    ...backendResult
  });
  console.log(backendResult.success ? '[✓] Passed' : '[✗] Failed');

  // Generate report (resolve relative to repo root)
  const timestamp = new Date().toLocaleString('pt-BR');
  const reportPath = path.join(repoRoot, 'reports/latest-report.md');
  
  let report = `# Health Check Report - ${timestamp}\n\n`;
  report += `## Summary\n\n`;
  const passedCount = results.filter(r => r.success).length;
  const totalCount = results.length;
  report += `- **Passed**: ${passedCount}/${totalCount}\n`;
  report += `- **Failed**: ${totalCount - passedCount}/${totalCount}\n\n`;
  
  report += `## Details\n\n`;
  for (const result of results) {
    report += `### ${result.name}\n`;
    report += `- **Status**: ${result.success ? '✓ Passed' : '✗ Failed'}\n`;
    if (!result.success) {
      report += `- **Error**: \`\`\`${result.error}\`\`\`\n`;
      if (result.output) {
        report += `- **Output**: \`\`\`${result.output.substring(0, 500)}...\`\`\`\n`;
      }
    }
    report += '\n';
  }

  fs.writeFileSync(reportPath, report);
  console.log(`\n[Report saved] ${reportPath}`);

  // Write event
  const overallSuccess = passedCount === totalCount;
  writeEvent({
    agent: 'health',
    severity: overallSuccess ? 'low' : 'high',
    module: 'Health',
    message: `Health check: ${passedCount}/${totalCount} passed`,
    source: 'health-check'
  });

  console.log('\n[Health Check Completed]');
  return results;
}

// CLI usage
if (require.main === module) {
  runHealthCheck();
}

module.exports = runHealthCheck;
