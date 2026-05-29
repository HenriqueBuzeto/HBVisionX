const fs = require('fs');
const path = require('path');

// Get repository root
const repoRoot = path.join(__dirname, '../../');
const logsPath = path.join(repoRoot, '.dev-agents/logs');
const inboxPath = path.join(repoRoot, '.dev-agents/inbox');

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

// Load existing inbox
function loadInbox() {
  const inboxJsonPath = path.join(inboxPath, 'inbox.json');
  
  if (!fs.existsSync(inboxJsonPath)) {
    return { incidents: [], metadata: {} };
  }
  
  return JSON.parse(fs.readFileSync(inboxJsonPath, 'utf8'));
}

// Group similar incidents
function groupIncidents(events) {
  const groups = {};
  
  events.forEach(event => {
    const key = `${event.module || 'unknown'}-${event.message || event.type}`;
    
    if (!groups[key]) {
      groups[key] = {
        key,
        module: event.module || 'unknown',
        message: event.message || event.type,
        severity: event.severity,
        count: 0,
        firstSeen: event.timestamp,
        lastSeen: event.timestamp,
        events: []
      };
    }
    
    groups[key].count++;
    groups[key].events.push(event);
    
    if (event.timestamp < groups[key].firstSeen) {
      groups[key].firstSeen = event.timestamp;
    }
    if (event.timestamp > groups[key].lastSeen) {
      groups[key].lastSeen = event.timestamp;
    }
  });
  
  return Object.values(groups);
}

// Calculate priority score
function calculatePriorityScore(incident) {
  let score = 0;
  
  // Severity
  if (incident.severity === 'critical') score += 50;
  else if (incident.severity === 'high') score += 30;
  else if (incident.severity === 'medium') score += 15;
  else score += 5;
  
  // Recurrence
  score += Math.min(incident.count * 5, 30);
  
  // Module risk
  if (incident.module === 'Fiscal' || incident.module === 'Financeiro') score += 20;
  else if (incident.module === 'RBAC' || incident.module === 'MultiTenant') score += 15;
  
  // Age (recent incidents get higher priority)
  const age = Date.now() - new Date(incident.lastSeen).getTime();
  const ageHours = age / (1000 * 60 * 60);
  if (ageHours < 1) score += 10;
  else if (ageHours < 24) score += 5;
  
  return Math.min(score, 100);
}

// Triage incidents
function triageIncidents(incidentGroups, existingInbox) {
  const incidents = incidentGroups.map(group => {
    // Check if already exists in inbox
    const existing = existingInbox.incidents.find(i => i.key === group.key);
    
    return {
      ...group,
      status: existing ? existing.status : 'new',
      priorityScore: calculatePriorityScore(group),
      priorityLevel: getPriorityLevel(calculatePriorityScore(group)),
      assignedTo: existing ? existing.assignedTo : null,
      notes: existing ? existing.notes : [],
      resolvedAt: existing ? existing.resolvedAt : null
    };
  });
  
  // Sort by priority score (descending)
  incidents.sort((a, b) => b.priorityScore - a.priorityScore);
  
  return incidents;
}

// Get priority level
function getPriorityLevel(score) {
  if (score >= 70) return 'critical';
  if (score >= 50) return 'high';
  if (score >= 30) return 'medium';
  return 'low';
}

// Run incident inbox
function runIncidentInbox() {
  const events = loadEvents();
  const existingInbox = loadInbox();
  
  const incidentGroups = groupIncidents(events);
  const incidents = triageIncidents(incidentGroups, existingInbox);
  
  const inbox = {
    timestamp: new Date().toISOString(),
    incidents,
    summary: {
      total: incidents.length,
      new: incidents.filter(i => i.status === 'new').length,
      investigating: incidents.filter(i => i.status === 'investigating').length,
      resolved: incidents.filter(i => i.status === 'resolved').length,
      ignored: incidents.filter(i => i.status === 'ignored').length,
      criticalPriority: incidents.filter(i => i.priorityLevel === 'critical').length,
      highPriority: incidents.filter(i => i.priorityLevel === 'high').length
    }
  };
  
  return inbox;
}

// Save inbox
function saveInbox(inboxData) {
  const inboxJsonPath = path.join(inboxPath, 'inbox.json');
  fs.writeFileSync(inboxJsonPath, JSON.stringify(inboxData, null, 2));
  
  const reportPath = path.join(inboxPath, 'triage-report.md');
  const markdown = generateTriageReport(inboxData);
  fs.writeFileSync(reportPath, markdown);
}

// Generate triage report
function generateTriageReport(inbox) {
  let md = '# Incident Inbox Triage Report\n\n';
  md += `**Generated:** ${new Date(inbox.timestamp).toLocaleString('pt-BR')}\n\n`;
  
  md += '## Summary\n\n';
  md += `- **Total Incidents:** ${inbox.summary.total}\n`;
  md += `- **New:** ${inbox.summary.new}\n`;
  md += `- **Investigating:** ${inbox.summary.investigating}\n`;
  md += `- **Resolved:** ${inbox.summary.resolved}\n`;
  md += `- **Ignored:** ${inbox.summary.ignored}\n`;
  md += `- **Critical Priority:** ${inbox.summary.criticalPriority}\n`;
  md += `- **High Priority:** ${inbox.summary.highPriority}\n\n`;
  
  md += '## Incidents\n\n';
  
  inbox.incidents.forEach(incident => {
    const statusIcon = incident.status === 'new' ? '🆕' : 
                      incident.status === 'investigating' ? '🔍' :
                      incident.status === 'resolved' ? '✅' : '🚫';
    const priorityIcon = incident.priorityLevel === 'critical' ? '🔴' :
                         incident.priorityLevel === 'high' ? '🟠' :
                         incident.priorityLevel === 'medium' ? '🟡' : '🟢';
    
    md += `${statusIcon} ${priorityIcon} **${incident.module}**: ${incident.message}\n`;
    md += `- **Status:** ${incident.status}\n`;
    md += `- **Priority Score:** ${incident.priorityScore}/100\n`;
    md += `- **Occurrences:** ${incident.count}\n`;
    md += `- **First Seen:** ${new Date(incident.firstSeen).toLocaleString('pt-BR')}\n`;
    md += `- **Last Seen:** ${new Date(incident.lastSeen).toLocaleString('pt-BR')}\n\n`;
  });
  
  md += '## Recommended Resolution Order\n\n';
  
  const critical = inbox.incidents.filter(i => i.priorityLevel === 'critical' && i.status !== 'resolved');
  const high = inbox.incidents.filter(i => i.priorityLevel === 'high' && i.status !== 'resolved');
  const medium = inbox.incidents.filter(i => i.priorityLevel === 'medium' && i.status !== 'resolved');
  const low = inbox.incidents.filter(i => i.priorityLevel === 'low' && i.status !== 'resolved');
  
  if (critical.length > 0) {
    md += '### 🔴 Critical Priority\n';
    critical.forEach(incident => {
      md += `- ${incident.module}: ${incident.message}\n`;
    });
    md += '\n';
  }
  
  if (high.length > 0) {
    md += '### 🟠 High Priority\n';
    high.forEach(incident => {
      md += `- ${incident.module}: ${incident.message}\n`;
    });
    md += '\n';
  }
  
  if (medium.length > 0) {
    md += '### 🟡 Medium Priority\n';
    medium.forEach(incident => {
      md += `- ${incident.module}: ${incident.message}\n`;
    });
    md += '\n';
  }
  
  if (low.length > 0) {
    md += '### 🟢 Low Priority\n';
    low.forEach(incident => {
      md += `- ${incident.module}: ${incident.message}\n`;
    });
    md += '\n';
  }
  
  return md;
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node incident-inbox.js [options]');
    console.log('Options:');
    console.log('  --inbox      Run incident inbox');
    console.log('  --help       Show this help');
    process.exit(0);
  }

  if (args.includes('--inbox')) {
    console.log('[Incident Inbox]');
    console.log('='.repeat(50));
    
    const inbox = runIncidentInbox();
    
    console.log(`Total Incidents: ${inbox.summary.total}`);
    console.log(`New: ${inbox.summary.new}`);
    console.log(`Investigating: ${inbox.summary.investigating}`);
    console.log(`Resolved: ${inbox.summary.resolved}`);
    console.log(`Critical Priority: ${inbox.summary.criticalPriority}`);
    console.log(`High Priority: ${inbox.summary.highPriority}`);
    
    saveInbox(inbox);
    console.log(`\nReport saved to: .dev-agents/inbox/triage-report.md`);
  }
}

module.exports = { runIncidentInbox, saveInbox };
