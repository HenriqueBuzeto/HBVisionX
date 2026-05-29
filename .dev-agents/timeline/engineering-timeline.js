const fs = require('fs');
const path = require('path');

const repoRoot = path.join(__dirname, '../../');
const logsPath = path.join(repoRoot, '.dev-agents/logs');
const timelinePath = path.join(repoRoot, '.dev-agents/timeline');
const analyticsPath = path.join(repoRoot, '.dev-agents/analytics');

function loadEvents() {
  const eventsPath = path.join(logsPath, 'events.jsonl');
  if (!fs.existsSync(eventsPath)) return [];
  
  const eventsText = fs.readFileSync(eventsPath, 'utf8');
  return eventsText.trim().split('\n').map(line => {
    try { return JSON.parse(line); } catch (e) { return null; }
  }).filter(e => e !== null);
}

function loadTimeline() {
  const timelineJsonPath = path.join(timelinePath, 'timeline.jsonl');
  if (!fs.existsSync(timelineJsonPath)) return [];
  
  const timelineText = fs.readFileSync(timelineJsonPath, 'utf8');
  return timelineText.trim().split('\n').map(line => {
    try { return JSON.parse(line); } catch (e) { return null; }
  }).filter(e => e !== null);
}

function addTimelineEntry(type, data) {
  const entry = {
    timestamp: new Date().toISOString(),
    time: new Date().toLocaleTimeString('pt-BR'),
    type: type,
    data: data
  };
  
  const timelineJsonPath = path.join(timelinePath, 'timeline.jsonl');
  const line = JSON.stringify(entry);
  fs.appendFileSync(timelineJsonPath, line + '\n');
  
  return entry;
}

function generateTimelineReport() {
  const timeline = loadTimeline();
  const events = loadEvents();
  
  let md = '# Engineering Timeline\n\n';
  md += '**Generated:** ' + new Date().toLocaleString('pt-BR') + '\n\n';
  
  md += '## Recent Timeline\n\n';
  
  const recentTimeline = timeline.slice(-20).reverse();
  recentTimeline.forEach(entry => {
    const icon = getIconForType(entry.type);
    md += icon + ' **' + entry.time + '** - ' + formatEntry(entry) + '\n';
  });
  
  md += '\n## Timeline Summary\n\n';
  
  const typeCounts = {};
  timeline.forEach(entry => {
    typeCounts[entry.type] = (typeCounts[entry.type] || 0) + 1;
  });
  
  md += '**Total Events:** ' + timeline.length + '\n\n';
  md += '**By Type:**\n';
  for (const [type, count] of Object.entries(typeCounts)) {
    md += '- ' + type + ': ' + count + '\n';
  }
  
  md += '\n## Today\'s Activity\n\n';
  
  const today = new Date().toDateString();
  const todayEntries = timeline.filter(entry => new Date(entry.timestamp).toDateString() === today);
  
  if (todayEntries.length > 0) {
    todayEntries.forEach(entry => {
      const icon = getIconForType(entry.type);
      md += icon + ' **' + entry.time + '** - ' + formatEntry(entry) + '\n';
    });
  } else {
    md += 'No activity recorded today.\n';
  }
  
  return md;
}

function getIconForType(type) {
  const icons = {
    'build': '🔨',
    'error': '❌',
    'warning': '⚠️',
    'info': 'ℹ️',
    'success': '✅',
    'deploy': '🚀',
    'quality_gate': '🚦',
    'incident': '🐛',
    'workflow': '🔄',
    'daily': '📅',
    'inbox': '📬'
  };
  return icons[type] || '📌';
}

function formatEntry(entry) {
  if (entry.type === 'error') {
    return entry.data.module + ' - ' + entry.data.message;
  }
  if (entry.type === 'build') {
    return 'Build ' + entry.data.status;
  }
  if (entry.type === 'quality_gate') {
    return 'Quality Gate ' + entry.data.status;
  }
  if (entry.type === 'incident') {
    return 'Incident in ' + entry.data.module;
  }
  if (entry.type === 'daily') {
    return 'Daily Briefing generated';
  }
  if (entry.type === 'inbox') {
    return 'Incident Inbox triaged';
  }
  return JSON.stringify(entry.data);
}

function saveTimelineReport() {
  const reportPath = path.join(timelinePath, 'timeline-report.md');
  const markdown = generateTimelineReport();
  fs.writeFileSync(reportPath, markdown);
}

if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node engineering-timeline.js [options]');
    console.log('Options:');
    console.log('  --add <type> <data>  Add timeline entry');
    console.log('  --report              Generate timeline report');
    console.log('  --help                Show this help');
    process.exit(0);
  }

  if (args.includes('--add')) {
    const typeIndex = args.indexOf('--add') + 1;
    const dataIndex = args.indexOf('--add') + 2;
    
    if (typeIndex < args.length && dataIndex < args.length) {
      const type = args[typeIndex];
      const data = JSON.parse(args[dataIndex]);
      const entry = addTimelineEntry(type, data);
      console.log('Timeline entry added: ' + entry.type);
    } else {
      console.log('Error: Missing type or data');
    }
  }

  if (args.includes('--report')) {
    console.log('[Engineering Timeline]');
    console.log('='.repeat(50));
    
    saveTimelineReport();
    console.log('Report saved to: .dev-agents/timeline/timeline-report.md');
    
    const timeline = loadTimeline();
    console.log('Total timeline entries: ' + timeline.length);
  }
}

module.exports = { addTimelineEntry, generateTimelineReport, saveTimelineReport };
