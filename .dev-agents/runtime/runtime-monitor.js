const os = require('os');
const fs = require('fs');
const path = require('path');

// Get repository root
const repoRoot = path.join(__dirname, '../../');
const analyticsPath = path.join(repoRoot, '.dev-agents/analytics');

// Get system metrics
function getSystemMetrics() {
  return {
    timestamp: new Date().toISOString(),
    platform: os.platform(),
    arch: os.arch(),
    uptime: os.uptime(),
    totalMemory: Math.round(os.totalmem() / 1024 / 1024), // MB
    freeMemory: Math.round(os.freemem() / 1024 / 1024), // MB
    usedMemory: Math.round((os.totalmem() - os.freemem()) / 1024 / 1024), // MB
    memoryUsagePercent: Math.round(((os.totalmem() - os.freemem()) / os.totalmem()) * 100),
    cpuCount: os.cpus().length,
    loadAverage: os.loadavg(),
    hostname: os.hostname()
  };
}

// Get Node.js process metrics
function getProcessMetrics() {
  const memUsage = process.memoryUsage();
  
  return {
    timestamp: new Date().toISOString(),
    pid: process.pid,
    memory: {
      rss: Math.round(memUsage.rss / 1024 / 1024), // MB
      heapTotal: Math.round(memUsage.heapTotal / 1024 / 1024), // MB
      heapUsed: Math.round(memUsage.heapUsed / 1024 / 1024), // MB
      external: Math.round(memUsage.external / 1024 / 1024) // MB
    },
    uptime: process.uptime(),
    cpuUsage: process.cpuUsage()
  };
}

// Save runtime metrics
function saveRuntimeMetrics(metrics) {
  const runtimeHistoryPath = path.join(analyticsPath, 'runtime-history.json');
  
  let history = { metrics: [] };
  if (fs.existsSync(runtimeHistoryPath)) {
    history = JSON.parse(fs.readFileSync(runtimeHistoryPath, 'utf8'));
  }
  
  history.metrics.push(metrics);
  
  // Keep only last 100 entries
  if (history.metrics.length > 100) {
    history.metrics = history.metrics.slice(-100);
  }
  
  fs.writeFileSync(runtimeHistoryPath, JSON.stringify(history, null, 2));
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node runtime-monitor.js [options]');
    console.log('Options:');
    console.log('  --monitor    Monitor runtime metrics');
    console.log('  --help       Show this help');
    process.exit(0);
  }

  if (args.includes('--monitor')) {
    console.log('[Runtime Monitor]');
    console.log('='.repeat(50));
    
    const systemMetrics = getSystemMetrics();
    const processMetrics = getProcessMetrics();
    
    console.log(`Platform: ${systemMetrics.platform} (${systemMetrics.arch})`);
    console.log(`Memory: ${systemMetrics.usedMemory}MB / ${systemMetrics.totalMemory}MB (${systemMetrics.memoryUsagePercent}%)`);
    console.log(`Free Memory: ${systemMetrics.freeMemory}MB`);
    console.log(`CPU Count: ${systemMetrics.cpuCount}`);
    console.log(`Load Average: ${systemMetrics.loadAverage.map(l => l.toFixed(2)).join(', ')}`);
    console.log(`Process Memory: ${processMetrics.memory.heapUsed}MB / ${processMetrics.memory.heapTotal}MB`);
    console.log(`Process Uptime: ${Math.round(processMetrics.uptime)}s`);
    
    saveRuntimeMetrics({ system: systemMetrics, process: processMetrics });
    console.log(`\nMetrics saved to: .dev-agents/analytics/runtime-history.json`);
  }
}

module.exports = { getSystemMetrics, getProcessMetrics, saveRuntimeMetrics };
