const { execSync } = require('child_process');
const fs = require('fs');
const path = require('path');

// Get repository root
const repoRoot = path.join(__dirname, '../../');
const analyticsPath = path.join(repoRoot, '.dev-agents/analytics');
const logsPath = path.join(repoRoot, '.dev-agents/logs');

// Execute git command safely
function execGit(cmd) {
  try {
    return execSync(cmd, { encoding: 'utf8', cwd: repoRoot }).trim();
  } catch (error) {
    return null;
  }
}

// Get recent commits
function getRecentCommits(count = 10) {
  const log = execGit(`git log --oneline -${count}`);
  if (!log) return [];

  return log.split('\n').map(line => {
    const [hash, ...messageParts] = line.split(' ');
    return {
      hash,
      message: messageParts.join(' '),
      timestamp: execGit(`git log -1 --format=%ct ${hash}`)
    };
  });
}

// Load incident history
function loadIncidentHistory() {
  const incidentHistoryPath = path.join(analyticsPath, 'incident-history.json');
  
  if (!fs.existsSync(incidentHistoryPath)) {
    return { incidents: [] };
  }
  
  return JSON.parse(fs.readFileSync(incidentHistoryPath, 'utf8'));
}

// Load events
function loadEvents() {
  const eventsPath = path.join(logsPath, 'events.jsonl');
  
  if (!fs.existsSync(eventsPath)) {
    return [];
  }
  
  const eventsText = fs.readFileSync(eventsPath, 'utf8');
  return eventsText.trim().split('\n').map(line => {
    try {
      return JSON.parse(line);
    } catch (e) {
      return null;
    }
  }).filter(e => e !== null);
}

// Correlate commits with incidents
function correlateCommitsWithIncidents(commits, incidents) {
  const correlations = [];
  
  incidents.forEach(incident => {
    const incidentTime = new Date(incident.timestamp).getTime();
    
    commits.forEach(commit => {
      const commitTime = parseInt(commit.timestamp) * 1000;
      
      // Check if incident happened after commit (within 1 hour)
      if (incidentTime >= commitTime && incidentTime <= commitTime + 3600000) {
        correlations.push({
          commit: commit.hash,
          commitMessage: commit.message,
          incidentTime: incident.timestamp,
          incidentEvents: incident.totalEvents,
          correlation: 'possible'
        });
      }
    });
  });
  
  return correlations;
}

// Analyze git log
function analyzeGitLog() {
  const commits = getRecentCommits(10);
  const incidentHistory = loadIncidentHistory();
  const events = loadEvents();
  
  const correlations = correlateCommitsWithIncidents(commits, incidentHistory.incidents);
  
  return {
    timestamp: new Date().toISOString(),
    commits,
    incidentCount: incidentHistory.incidents.length,
    eventCount: events.length,
    correlations,
    summary: {
      totalCommits: commits.length,
      correlatedIncidents: correlations.length,
      riskLevel: correlations.length > 0 ? 'high' : 'low'
    }
  };
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node git-log-correlator.js [options]');
    console.log('Options:');
    console.log('  --analyze    Analyze git log and correlate with incidents');
    console.log('  --help       Show this help');
    process.exit(0);
  }

  if (args.includes('--analyze')) {
    console.log('[Git Log Correlation]');
    console.log('='.repeat(50));
    
    const analysis = analyzeGitLog();
    
    console.log(`Recent Commits: ${analysis.summary.totalCommits}`);
    console.log(`Incidents Analyzed: ${analysis.incidentCount}`);
    console.log(`Events Analyzed: ${analysis.eventCount}`);
    console.log(`Correlated Incidents: ${analysis.summary.correlatedIncidents}`);
    console.log(`Risk Level: ${analysis.summary.riskLevel.toUpperCase()}`);
    
    if (analysis.correlations.length > 0) {
      console.log('\nCorrelations:');
      analysis.correlations.forEach(correlation => {
        console.log(`  - ${correlation.commit}: ${correlation.commitMessage}`);
        console.log(`    Incident at: ${correlation.incidentTime}`);
        console.log(`    Events: ${correlation.incidentEvents}`);
      });
    }
  }
}

module.exports = { analyzeGitLog, getRecentCommits, correlateCommitsWithIncidents };
