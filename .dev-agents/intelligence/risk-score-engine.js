const fs = require('fs');
const path = require('path');

// Get repository root
const repoRoot = path.join(__dirname, '../../');
const analyticsPath = path.join(repoRoot, 'analytics');

// Risk factors configuration
const RISK_FACTORS = {
  // Module-specific risks
  moduleRisks: {
    'Fiscal': { weight: 30, critical: true },
    'Financeiro': { weight: 30, critical: true },
    'RBAC': { weight: 25, critical: true },
    'MultiTenant': { weight: 25, critical: true },
    'PDV': { weight: 20, critical: false },
    'Migração': { weight: 20, critical: false },
    'General': { weight: 5, critical: false }
  },
  
  // Severity weights
  severityWeights: {
    'critical': 30,
    'high': 20,
    'medium': 10,
    'low': 5
  },
  
  // Frequency penalties
  frequencyPenalties: {
    'first': 0,
    'recurring': 15,
    'frequent': 25
  },
  
  // System-wide risks
  systemRisks: {
    'tenant_leakage': 50,
    'rbac_issue': 40,
    'fiscal_issue': 45,
    'financial_issue': 45,
    'migration_inconsistency': 30,
    'build_failure': 20,
    'migration_failure': 35
  }
};

// Load risk history
function loadRiskHistory() {
  const riskHistoryPath = path.join(analyticsPath, 'risk-scores.json');
  
  if (!fs.existsSync(riskHistoryPath)) {
    return { scores: [] };
  }
  
  return JSON.parse(fs.readFileSync(riskHistoryPath, 'utf8'));
}

// Save risk history
function saveRiskHistory(history) {
  const riskHistoryPath = path.join(analyticsPath, 'risk-scores.json');
  
  // Ensure directory exists
  if (!fs.existsSync(analyticsPath)) {
    fs.mkdirSync(analyticsPath, { recursive: true });
  }
  
  fs.writeFileSync(riskHistoryPath, JSON.stringify(history, null, 2));
}

// Calculate risk score for an event
function calculateEventRisk(event) {
  let score = 0;
  const factors = [];
  
  // Module risk
  const moduleRisk = RISK_FACTORS.moduleRisks[event.module] || RISK_FACTORS.moduleRisks['General'];
  score += moduleRisk.weight;
  factors.push({ type: 'module', value: event.module, weight: moduleRisk.weight });
  
  // Severity risk
  const severityWeight = RISK_FACTORS.severityWeights[event.severity] || RISK_FACTORS.severityWeights['low'];
  score += severityWeight;
  factors.push({ type: 'severity', value: event.severity, weight: severityWeight });
  
  // Check for critical system risks in message
  const messageLower = event.message.toLowerCase();
  
  for (const [risk, weight] of Object.entries(RISK_FACTORS.systemRisks)) {
    if (messageLower.includes(risk.replace('_', ' '))) {
      score += weight;
      factors.push({ type: 'system_risk', value: risk, weight, critical: true });
    }
  }
  
  // Determine risk level
  let riskLevel;
  if (score >= 70) {
    riskLevel = 'critical';
  } else if (score >= 50) {
    riskLevel = 'high';
  } else if (score >= 30) {
    riskLevel = 'medium';
  } else {
    riskLevel = 'low';
  }
  
  return {
    score,
    riskLevel,
    factors,
    isCritical: riskLevel === 'critical' || factors.some(f => f.critical)
  };
}

// Calculate system-wide risk score
function calculateSystemRisk(events, buildStatus = null, architectureAnalysis = null) {
  let totalScore = 0;
  const riskFactors = [];
  
  // Event risks
  for (const event of events) {
    const eventRisk = calculateEventRisk(event);
    totalScore += eventRisk.score;
    riskFactors.push({
      type: 'event',
      event: event.message.substring(0, 50),
      score: eventRisk.score,
      riskLevel: eventRisk.riskLevel
    });
  }
  
  // Build status risk
  if (buildStatus && !buildStatus.success) {
    totalScore += RISK_FACTORS.systemRisks.build_failure;
    riskFactors.push({
      type: 'build',
      status: 'failed',
      score: RISK_FACTORS.systemRisks.build_failure
    });
  }
  
  // Architecture risk
  if (architectureAnalysis) {
    totalScore += architectureAnalysis.riskScore;
    riskFactors.push({
      type: 'architecture',
      score: architectureAnalysis.riskScore,
      riskLevel: architectureAnalysis.riskLevel
    });
  }
  
  // Normalize score (cap at 100)
  const normalizedScore = Math.min(totalScore, 100);
  
  // Determine overall risk level
  let riskLevel;
  if (normalizedScore >= 70) {
    riskLevel = 'critical';
  } else if (normalizedScore >= 50) {
    riskLevel = 'high';
  } else if (normalizedScore >= 30) {
    riskLevel = 'medium';
  } else {
    riskLevel = 'low';
  }
  
  // Check for critical system risks
  const hasCriticalRisk = riskFactors.some(f => 
    f.type === 'event' && f.riskLevel === 'critical' ||
    f.type === 'system_risk'
  );
  
  const systemRisk = {
    timestamp: new Date().toISOString(),
    score: normalizedScore,
    riskLevel,
    hasCriticalRisk,
    factors: riskFactors,
    eventCount: events.length,
    buildFailed: buildStatus ? !buildStatus.success : null
  };
  
  // Save to history
  const history = loadRiskHistory();
  history.scores.push(systemRisk);
  
  // Keep only last 100 scores
  if (history.scores.length > 100) {
    history.scores = history.scores.slice(-100);
  }
  
  saveRiskHistory(history);
  
  return systemRisk;
}

// Get risk trend
function getRiskTrend(days = 7) {
  const history = loadRiskHistory();
  const cutoffDate = new Date();
  cutoffDate.setDate(cutoffDate.getDate() - days);
  
  const recentScores = history.scores.filter(s => 
    new Date(s.timestamp) >= cutoffDate
  );
  
  if (recentScores.length < 2) {
    return { trend: 'insufficient_data', change: 0 };
  }
  
  const latest = recentScores[recentScores.length - 1].score;
  const previous = recentScores[0].score;
  const change = latest - previous;
  
  let trend;
  if (change > 20) {
    trend = 'increasing';
  } else if (change < -20) {
    trend = 'decreasing';
  } else {
    trend = 'stable';
  }
  
  return {
    trend,
    change,
    latest,
    previous,
    average: recentScores.reduce((a, b) => a + b.score, 0) / recentScores.length
  };
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  // Define paths for CLI usage
  const repoRoot = path.join(__dirname, '../../');
  const logsPath = path.join(repoRoot, '.dev-agents/logs');
  const analyticsPath = path.join(repoRoot, '.dev-agents/analytics');
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node risk-score-engine.js [options]');
    console.log('Options:');
    console.log('  --analyze     Analyze events and calculate risk');
    console.log('  --trend       Show risk trend');
    console.log('  --help        Show this help');
    process.exit(0);
  }
  
  if (args.includes('--analyze')) {
    const eventsPath = path.join(logsPath, 'events.jsonl');
    
    if (!fs.existsSync(eventsPath)) {
      console.log('[Error] events.jsonl not found');
      process.exit(1);
    }
    
    const eventsText = fs.readFileSync(eventsPath, 'utf8');
    const events = eventsText.trim().split('\n').map(line => {
      try {
        return JSON.parse(line);
      } catch (e) {
        return null;
      }
    }).filter(e => e !== null);
    
    const systemRisk = calculateSystemRisk(events);
    
    console.log('[System Risk Analysis]');
    console.log('='.repeat(50));
    console.log(`Risk Score: ${systemRisk.score}/100`);
    console.log(`Risk Level: ${systemRisk.riskLevel.toUpperCase()}`);
    console.log(`Critical Risk: ${systemRisk.hasCriticalRisk ? 'YES' : 'NO'}`);
    console.log(`Events Analyzed: ${systemRisk.eventCount}`);
    
    if (systemRisk.hasCriticalRisk) {
      console.log('\n⚠️  CRITICAL SYSTEM RISK DETECTED');
    }
    
    // Save snapshot
    const snapshotPath = path.join(repoRoot, '.dev-agents/snapshots/last-risk-analysis.json');
    
    // Ensure directory exists
    const snapshotsPath = path.join(repoRoot, '.dev-agents/snapshots');
    if (!fs.existsSync(snapshotsPath)) {
      fs.mkdirSync(snapshotsPath, { recursive: true });
    }
    
    fs.writeFileSync(snapshotPath, JSON.stringify(systemRisk, null, 2));
    console.log(`\nAnalysis saved to: ${snapshotPath}`);
  }
  
  if (args.includes('--trend')) {
    const trend = getRiskTrend();
    
    console.log('[Risk Trend Analysis]');
    console.log('='.repeat(50));
    console.log(`Trend: ${trend.trend.toUpperCase()}`);
    console.log(`Change: ${trend.change > 0 ? '+' : ''}${trend.change}`);
    console.log(`Latest Score: ${trend.latest}`);
    console.log(`Previous Score: ${trend.previous}`);
    console.log(`Average: ${trend.average.toFixed(1)}`);
  }
}

module.exports = {
  calculateEventRisk,
  calculateSystemRisk,
  getRiskTrend,
  RISK_FACTORS
};
