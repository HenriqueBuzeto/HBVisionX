const fs = require('fs');
const path = require('path');
const { spawn } = require('child_process');

// Get repository root (assumes scripts is in .dev-agents/scripts)
const repoRoot = path.join(__dirname, '../../');
const configPath = path.join(__dirname, '../config/agents.config.json');
const config = JSON.parse(fs.readFileSync(configPath, 'utf8'));

const { startWatching } = require('./watch-logs');

function startDashboard() {
  const dashboardPath = path.join(__dirname, '../dashboard');
  const indexPath = path.join(dashboardPath, 'index.html');

  if (!fs.existsSync(indexPath)) {
    console.log('[Dashboard not found] Please build the dashboard first');
    console.log('Run: cd .dev-agents/dashboard && npm start');
    return null;
  }

  // Try different ports if 8080 is occupied
  const ports = [8080, 8081, 8082, 8083];
  let server = null;
  let port = null;

  for (const tryPort of ports) {
    try {
      server = spawn('python', ['-m', 'http.server', tryPort.toString()], {
        cwd: dashboardPath,
        stdio: 'inherit',
        detached: true
      });
      port = tryPort;
      break;
    } catch (err) {
      console.log(`[Port ${tryPort} occupied, trying next...]`);
    }
  }

  if (!server) {
    console.log('[Error] Could not start dashboard - all ports occupied');
    return null;
  }

  console.log(`[Dashboard started] http://localhost:${port}`);
  return { server, port };
}

function startCommandCenter() {
  console.log('='.repeat(60));
  console.log('  Otica Agent Command Center');
  console.log('='.repeat(60));
  console.log(`\nProject: ${config.projectName}`);
  console.log(`Mode: ${config.mode}`);
  console.log(`Approval Required: ${config.approvalRequired}\n`);

  console.log('Active Agents:');
  for (const [agent, active] of Object.entries(config.agents)) {
    if (active) {
      console.log(`  ✓ ${agent}`);
    }
  }

  console.log('\n' + '='.repeat(60));
  console.log('Starting services...\n');

  // Start log watcher
  startWatching();

  // Start dashboard
  const dashboardServer = startDashboard();

  console.log('\n' + '='.repeat(60));
  console.log('Command Center is now running!');
  console.log('='.repeat(60));
  console.log('\nInstructions:');
  console.log(`1. Open http://localhost:${dashboardServer?.port || 8080} in another monitor`);
  console.log('2. Redirect frontend/backend logs to:');
  console.log(`   - Frontend: ${config.logs.frontend}`);
  console.log(`   - Backend: ${config.logs.backend}`);
  console.log('3. When errors occur, prompts will be generated automatically');
  console.log('4. Use Windsurf workflows to fix issues');
  console.log('\nQuick commands:');
  console.log('  - Simulate error: node .dev-agents/scripts/simulate-error.js');
  console.log('  - Generate prompt: node .dev-agents/scripts/generate-prompt.js "<error>"');
  console.log('  - Health check: node .dev-agents/scripts/run-health-check.js');
  console.log('\nPress Ctrl+C to stop\n');

  // Handle shutdown
  process.on('SIGINT', () => {
    console.log('\n[Shutting down Command Center]');
    if (dashboardServer) {
      const server = dashboardServer.server;
      if (server) {
        // Kill the process group
        try {
          process.kill(-server.pid);
        } catch (err) {
          server.kill();
        }
      }
    }
    stopWatching();
    process.exit(0);
  });
}

// CLI usage
if (require.main === module) {
  startCommandCenter();
}

module.exports = startCommandCenter;
