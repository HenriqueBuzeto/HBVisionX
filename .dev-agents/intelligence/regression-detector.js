const fs = require('fs');
const path = require('path');

// Get repository root (assumes intelligence is in .dev-agents/intelligence)
const repoRoot = path.join(__dirname, '../../');
const analyticsPath = path.join(repoRoot, '.dev-agents/analytics');
const snapshotsPath = path.join(repoRoot, '.dev-agents/snapshots');

// Load snapshots
function loadSnapshot(snapshotName) {
  const snapshotPath = path.join(snapshotsPath, snapshotName);
  
  if (!fs.existsSync(snapshotPath)) {
    return null;
  }
  
  return JSON.parse(fs.readFileSync(snapshotPath, 'utf8'));
}

// Save snapshot
function saveSnapshot(snapshotName, data) {
  const snapshotPath = path.join(snapshotsPath, snapshotName);
  
  // Ensure directory exists
  if (!fs.existsSync(snapshotsPath)) {
    fs.mkdirSync(snapshotsPath, { recursive: true });
  }
  
  fs.writeFileSync(snapshotPath, JSON.stringify(data, null, 2));
}

// Load regression history
function loadRegressionHistory() {
  const regressionHistoryPath = path.join(analyticsPath, 'regression-history.json');
  
  if (!fs.existsSync(regressionHistoryPath)) {
    return { regressions: [] };
  }
  
  return JSON.parse(fs.readFileSync(regressionHistoryPath, 'utf8'));
}

// Save regression history
function saveRegressionHistory(history) {
  const regressionHistoryPath = path.join(analyticsPath, 'regression-history.json');
  
  // Ensure directory exists
  if (!fs.existsSync(analyticsPath)) {
    fs.mkdirSync(analyticsPath, { recursive: true });
  }
  
  fs.writeFileSync(regressionHistoryPath, JSON.stringify(history, null, 2));
}

// Detect if error has returned (regression)
function detectRegression(currentError, errorHistory) {
  // Check if this error was previously fixed
  const previousOccurrences = errorHistory.filter(e => 
    e.message.includes(currentError.message.substring(0, 50)) &&
    e.status === 'fixed'
  );
  
  if (previousOccurrences.length > 0) {
    return {
      isRegression: true,
      previousFixDate: previousOccurrences[previousOccurrences.length - 1].fixedAt,
      timesOccurred: previousOccurrences.length + 1
    };
  }
  
  return {
    isRegression: false
  };
}

// Detect build regression
function detectBuildRegression(currentBuildStatus) {
  const lastBuildStatus = loadSnapshot('last-build-status.json');
  
  if (!lastBuildStatus) {
    // First build, save as baseline
    saveSnapshot('last-build-status.json', currentBuildStatus);
    return { isRegression: false, reason: 'Baseline established' };
  }
  
  // Check if build started failing after being successful
  if (lastBuildStatus.success && !currentBuildStatus.success) {
    return {
      isRegression: true,
      reason: 'Build started failing after being successful',
      lastSuccessDate: lastBuildStatus.timestamp,
      currentFailure: currentBuildStatus.error
    };
  }
  
  // Update snapshot
  saveSnapshot('last-build-status.json', currentBuildStatus);
  
  return { isRegression: false };
}

// Detect endpoint regression
function detectEndpointRegression(currentEndpointStatus, endpointHistory) {
  const lastKnownGood = endpointHistory.filter(e => e.status === 'healthy');
  
  if (lastKnownGood.length === 0) {
    return { isRegression: false, reason: 'No healthy baseline' };
  }
  
  // Check if endpoint was healthy and now is failing
  const lastHealthy = lastKnownGood[lastKnownGood.length - 1];
  
  if (lastHealthy.status === 'healthy' && currentEndpointStatus.status !== 'healthy') {
    return {
      isRegression: true,
      endpoint: currentEndpointStatus.endpoint,
      lastHealthyDate: lastHealthy.timestamp,
      currentIssue: currentEndpointStatus.error
    };
  }
  
  return { isRegression: false };
}

// Run full regression detection
function runRegressionDetection(events, buildStatus, endpointStatuses = []) {
  const regressionHistory = loadRegressionHistory();
  const detectedRegressions = [];
  
  // Detect error regressions
  for (const event of events) {
    const regression = detectRegression(event, regressionHistory.regressions);
    
    if (regression.isRegression) {
      detectedRegressions.push({
        type: 'error',
        error: event.message,
        previousFixDate: regression.previousFixDate,
        timesOccurred: regression.timesOccurred,
        detectedAt: new Date().toISOString()
      });
    }
  }
  
  // Detect build regression
  if (buildStatus) {
    const buildRegression = detectBuildRegression(buildStatus);
    
    if (buildRegression.isRegression) {
      detectedRegressions.push({
        type: 'build',
        reason: buildRegression.reason,
        lastSuccessDate: buildRegression.lastSuccessDate,
        currentFailure: buildRegression.currentFailure,
        detectedAt: new Date().toISOString()
      });
    }
  }
  
  // Detect endpoint regressions
  for (const endpoint of endpointStatuses) {
    const endpointRegression = detectEndpointRegression(endpoint, regressionHistory.regressions);
    
    if (endpointRegression.isRegression) {
      detectedRegressions.push({
        type: 'endpoint',
        endpoint: endpointRegression.endpoint,
        lastHealthyDate: endpointRegression.lastHealthyDate,
        currentIssue: endpointRegression.currentIssue,
        detectedAt: new Date().toISOString()
      });
    }
  }
  
  // Save new regressions to history
  if (detectedRegressions.length > 0) {
    regressionHistory.regressions.push(...detectedRegressions);
    
    // Keep only last 50 regressions
    if (regressionHistory.regressions.length > 50) {
      regressionHistory.regressions = regressionHistory.regressions.slice(-50);
    }
    
    saveRegressionHistory(regressionHistory);
  }
  
  return {
    regressionsDetected: detectedRegressions.length,
    regressions: detectedRegressions
  };
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node regression-detector.js [options]');
    console.log('Options:');
    console.log('  --check-build  Check for build regression');
    console.log('  --help        Show this help');
    process.exit(0);
  }
  
  if (args.includes('--check-build')) {
    // Simulate build status check
    const buildStatus = {
      success: false,
      error: 'Build failed: TS compilation error',
      timestamp: new Date().toISOString()
    };
    
    const result = detectBuildRegression(buildStatus);
    
    console.log('[Build Regression Detection]');
    console.log('='.repeat(50));
    console.log(`Regression Detected: ${result.isRegression}`);
    
    if (result.isRegression) {
      console.log(`Reason: ${result.reason}`);
      console.log(`Last Success: ${result.lastSuccessDate}`);
      console.log(`Current Failure: ${result.currentFailure}`);
    }
  }
}

module.exports = {
  detectRegression,
  detectBuildRegression,
  detectEndpointRegression,
  runRegressionDetection
};
