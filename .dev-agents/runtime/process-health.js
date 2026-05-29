const { execSync } = require('child_process');
const path = require('path');

// Get repository root
const repoRoot = path.join(__dirname, '../../');

// Check if a process is running
function isProcessRunning(processName) {
  try {
    // Windows
    if (process.platform === 'win32') {
      const result = execSync(`tasklist /FI "IMAGENAME eq ${processName}"`, { encoding: 'utf8' });
      return result.includes(processName);
    } else {
      // Unix-like
      const result = execSync(`pgrep -x "${processName}"`, { encoding: 'utf8' });
      return result.trim().length > 0;
    }
  } catch (error) {
    return false;
  }
}

// Check if a port is in use
function isPortInUse(port) {
  try {
    if (process.platform === 'win32') {
      const result = execSync(`netstat -ano | findstr :${port}`, { encoding: 'utf8' });
      return result.includes(`:${port}`);
    } else {
      const result = execSync(`lsof -i :${port}`, { encoding: 'utf8' });
      return result.includes(`:${port}`);
    }
  } catch (error) {
    return false;
  }
}

// Check health of main processes
function checkProcessHealth() {
  const health = {
    timestamp: new Date().toISOString(),
    processes: {
      frontend: {
        name: 'Frontend Dev Server',
        port: 3000,
        running: isPortInUse(3000)
      },
      backend: {
        name: 'Backend Server',
        port: 5000,
        running: isPortInUse(5000)
      },
      dashboard: {
        name: 'Dashboard',
        port: 8080,
        running: isPortInUse(8080)
      }
    },
    summary: {
      total: 3,
      running: 0,
      stopped: 0
    }
  };
  
  Object.values(health.processes).forEach(proc => {
    if (proc.running) {
      health.summary.running++;
    } else {
      health.summary.stopped++;
    }
  });
  
  health.summary.health = health.summary.running === health.summary.total ? 'healthy' : 
                           health.summary.running > 0 ? 'partial' : 'offline';
  
  return health;
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node process-health.js [options]');
    console.log('Options:');
    console.log('  --check      Check process health');
    console.log('  --help       Show this help');
    process.exit(0);
  }

  if (args.includes('--check')) {
    console.log('[Process Health Check]');
    console.log('='.repeat(50));
    
    const health = checkProcessHealth();
    
    Object.entries(health.processes).forEach(([key, proc]) => {
      const status = proc.running ? '✅ Running' : '❌ Stopped';
      console.log(`${proc.name}: ${status} (port ${proc.port})`);
    });
    
    console.log(`\nSummary: ${health.summary.running}/${health.summary.total} running`);
    console.log(`Health: ${health.summary.health.toUpperCase()}`);
  }
}

module.exports = { isProcessRunning, isPortInUse, checkProcessHealth };
