const fs = require('fs');
const path = require('path');

// Get repository root
const repoRoot = path.join(__dirname, '../../');
const analyticsPath = path.join(repoRoot, 'analytics');

// Load analytics data
function loadAnalyticsData() {
  const incidentHistoryPath = path.join(analyticsPath, 'incident-history.json');
  const recurringErrorsPath = path.join(analyticsPath, 'recurring-errors.json');
  
  let incidentHistory = { incidents: [] };
  let recurringErrors = { errors: [] };
  
  if (fs.existsSync(incidentHistoryPath)) {
    incidentHistory = JSON.parse(fs.readFileSync(incidentHistoryPath, 'utf8'));
  }
  
  if (fs.existsSync(recurringErrorsPath)) {
    recurringErrors = JSON.parse(fs.readFileSync(recurringErrorsPath, 'utf8'));
  }
  
  return { incidentHistory, recurringErrors };
}

// Save analytics data
function saveAnalyticsData(incidentHistory, recurringErrors) {
  const incidentHistoryPath = path.join(analyticsPath, 'incident-history.json');
  const recurringErrorsPath = path.join(analyticsPath, 'recurring-errors.json');
  
  // Ensure directory exists
  if (!fs.existsSync(analyticsPath)) {
    fs.mkdirSync(analyticsPath, { recursive: true });
  }
  
  fs.writeFileSync(incidentHistoryPath, JSON.stringify(incidentHistory, null, 2));
  fs.writeFileSync(recurringErrorsPath, JSON.stringify(recurringErrors, null, 2));
}

// Correlate incidents
function correlateIncidents(events) {
  const { incidentHistory, recurringErrors } = loadAnalyticsData();
  
  // Group events by error pattern
  const errorPatterns = {};
  const moduleFrequency = {};
  
  for (const event of events) {
    // Extract error pattern (simplified)
    const errorPattern = event.message.substring(0, 100);
    
    if (!errorPatterns[errorPattern]) {
      errorPatterns[errorPattern] = {
        pattern: errorPattern,
        count: 0,
        modules: new Set(),
        firstSeen: event.timestamp,
        lastSeen: event.timestamp,
        severity: event.severity
      };
    }
    
    errorPatterns[errorPattern].count++;
    errorPatterns[errorPattern].modules.add(event.module);
    errorPatterns[errorPattern].lastSeen = event.timestamp;
    
    // Track module frequency
    if (!moduleFrequency[event.module]) {
      moduleFrequency[event.module] = 0;
    }
    moduleFrequency[event.module]++;
  }
  
  // Detect recurring errors
  const newRecurringErrors = [];
  for (const [pattern, data] of Object.entries(errorPatterns)) {
    if (data.count >= 3) {
      // Check if already tracked
      const existing = recurringErrors.errors.find(e => e.pattern === pattern);
      
      if (!existing) {
        newRecurringErrors.push({
          pattern: pattern,
          count: data.count,
          modules: Array.from(data.modules),
          firstSeen: data.firstSeen,
          lastSeen: data.lastSeen,
          severity: data.severity,
          detectedAt: new Date().toISOString()
        });
      } else {
        existing.count = data.count;
        existing.lastSeen = data.lastSeen;
      }
    }
  }
  
  // Add new recurring errors
  recurringErrors.errors.push(...newRecurringErrors);
  
  // Detect unstable modules
  const unstableModules = [];
  for (const [module, frequency] of Object.entries(moduleFrequency)) {
    if (frequency >= 5) {
      unstableModules.push({
        module,
        frequency,
        lastActivity: new Date().toISOString()
      });
    }
  }
  
  // Add to incident history
  const correlation = {
    timestamp: new Date().toISOString(),
    totalEvents: events.length,
    uniquePatterns: Object.keys(errorPatterns).length,
    recurringErrors: newRecurringErrors.length,
    unstableModules: unstableModules,
    moduleFrequency
  };
  
  incidentHistory.incidents.push(correlation);
  
  // Keep only last 100 incidents
  if (incidentHistory.incidents.length > 100) {
    incidentHistory.incidents = incidentHistory.incidents.slice(-100);
  }
  
  saveAnalyticsData(incidentHistory, recurringErrors);
  
  return {
    correlation,
    recurringErrors: recurringErrors.errors,
    unstableModules
  };
}

// Detect correlation with recent changes
function detectChangeCorrelation(events, recentChanges = []) {
  const correlations = [];
  
  if (recentChanges.length === 0) {
    return correlations;
  }
  
  // Check if errors started after specific changes
  for (const change of recentChanges) {
    const errorsAfterChange = events.filter(e => 
      new Date(e.timestamp) > new Date(change.timestamp)
    );
    
    if (errorsAfterChange.length >= 3) {
      correlations.push({
        change: change.file,
        changeType: change.type,
        errorsDetected: errorsAfterChange.length,
        affectedModules: [...new Set(errorsAfterChange.map(e => e.module))],
        timestamp: new Date().toISOString()
      });
    }
  }
  
  return correlations;
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  // Define paths for CLI usage
  const repoRoot = path.join(__dirname, '../../');
  const logsPath = path.join(repoRoot, '.dev-agents/logs');
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node incident-correlator.js [options]');
    console.log('Options:');
    console.log('  --analyze    Analyze events from events.jsonl');
    console.log('  --help       Show this help');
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
    
    const result = correlateIncidents(events);
    
    console.log('[Incident Correlation Analysis]');
    console.log('='.repeat(50));
    console.log(`Total Events: ${result.correlation.totalEvents}`);
    console.log(`Unique Patterns: ${result.correlation.uniquePatterns}`);
    console.log(`New Recurring Errors: ${result.correlation.recurringErrors}`);
    console.log(`Unstable Modules: ${result.unstableModules.length}`);
    
    if (result.unstableModules.length > 0) {
      console.log('\nUnstable Modules:');
      result.unstableModules.forEach(mod => {
        console.log(`  - ${mod.module}: ${mod.frequency} errors`);
      });
    }
    
    if (result.recurringErrors.length > 0) {
      console.log('\nRecurring Errors:');
      result.recurringErrors.slice(0, 5).forEach(err => {
        console.log(`  - ${err.pattern.substring(0, 50)}... (${err.count}x)`);
      });
    }
  }
}

module.exports = {
  correlateIncidents,
  detectChangeCorrelation
};
