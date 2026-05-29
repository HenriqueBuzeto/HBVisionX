const { execSync } = require('child_process');
const fs = require('fs');
const path = require('path');

// Get repository root
const repoRoot = path.join(__dirname, '../../');
const analyticsPath = path.join(repoRoot, '.dev-agents/analytics');

// Load build history
function loadBuildHistory() {
  const buildHistoryPath = path.join(analyticsPath, 'build-history.jsonl');
  
  if (!fs.existsSync(buildHistoryPath)) {
    return [];
  }
  
  const historyText = fs.readFileSync(buildHistoryPath, 'utf8');
  return historyText.trim().split('\n').map(line => {
    try {
      return JSON.parse(line);
    } catch (e) {
      return null;
    }
  }).filter(e => e !== null);
}

// Save build record
function saveBuildRecord(record) {
  const buildHistoryPath = path.join(analyticsPath, 'build-history.jsonl');
  
  if (!fs.existsSync(analyticsPath)) {
    fs.mkdirSync(analyticsPath, { recursive: true });
  }
  
  const line = JSON.stringify(record);
  fs.appendFileSync(buildHistoryPath, line + '\n');
}

// Track build time
function trackBuild(buildType, command) {
  const startTime = Date.now();
  let success = false;
  let error = null;
  
  try {
    execSync(command, { encoding: 'utf8', cwd: repoRoot, stdio: 'pipe' });
    success = true;
  } catch (e) {
    success = false;
    error = e.message;
  }
  
  const endTime = Date.now();
  const duration = endTime - startTime;
  
  const record = {
    timestamp: new Date().toISOString(),
    buildType,
    command,
    duration,
    success,
    error
  };
  
  saveBuildRecord(record);
  
  return record;
}

// Get build statistics
function getBuildStatistics() {
  const history = loadBuildHistory();
  
  if (history.length === 0) {
    return null;
  }
  
  const stats = {
    totalBuilds: history.length,
    successfulBuilds: history.filter(b => b.success).length,
    failedBuilds: history.filter(b => !b.success).length,
    averageDuration: 0,
    byType: {}
  };
  
  // Calculate average duration
  const totalDuration = history.reduce((sum, b) => sum + b.duration, 0);
  stats.averageDuration = Math.round(totalDuration / history.length);
  
  // Group by type
  history.forEach(build => {
    if (!stats.byType[build.buildType]) {
      stats.byType[build.buildType] = {
        count: 0,
        successful: 0,
        averageDuration: 0
      };
    }
    stats.byType[build.buildType].count++;
    if (build.success) {
      stats.byType[build.buildType].successful++;
    }
  });
  
  // Calculate average duration per type
  Object.keys(stats.byType).forEach(type => {
    const typeBuilds = history.filter(b => b.buildType === type);
    const typeTotalDuration = typeBuilds.reduce((sum, b) => sum + b.duration, 0);
    stats.byType[type].averageDuration = Math.round(typeTotalDuration / typeBuilds.length);
  });
  
  return stats;
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node build-time-tracker.js [options]');
    console.log('Options:');
    console.log('  --track type "command"   Track build time for a command');
    console.log('  --stats                 Show build statistics');
    console.log('  --help                  Show this help');
    process.exit(0);
  }

  if (args.includes('--track')) {
    const typeIndex = args.indexOf('--track');
    const buildType = args[typeIndex + 1];
    const command = args[typeIndex + 2];
    
    if (!buildType || !command) {
      console.log('[Error] Usage: --track type "command"');
      process.exit(1);
    }
    
    console.log(`[Tracking Build: ${buildType}]`);
    console.log('='.repeat(50));
    
    const record = trackBuild(buildType, command);
    
    console.log(`Duration: ${record.duration}ms`);
    console.log(`Success: ${record.success ? 'YES' : 'NO'}`);
    if (record.error) {
      console.log(`Error: ${record.error}`);
    }
  }
  
  if (args.includes('--stats')) {
    console.log('[Build Statistics]');
    console.log('='.repeat(50));
    
    const stats = getBuildStatistics();
    
    if (!stats) {
      console.log('No build history found');
      process.exit(0);
    }
    
    console.log(`Total Builds: ${stats.totalBuilds}`);
    console.log(`Successful: ${stats.successfulBuilds}`);
    console.log(`Failed: ${stats.failedBuilds}`);
    console.log(`Average Duration: ${stats.averageDuration}ms`);
    
    console.log('\nBy Type:');
    Object.entries(stats.byType).forEach(([type, data]) => {
      console.log(`  ${type}:`);
      console.log(`    Count: ${data.count}`);
      console.log(`    Success Rate: ${Math.round((data.successful / data.count) * 100)}%`);
      console.log(`    Avg Duration: ${data.averageDuration}ms`);
    });
  }
}

module.exports = { trackBuild, getBuildStatistics, saveBuildRecord };
