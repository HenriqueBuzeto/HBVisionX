const fs = require('fs');
const path = require('path');

// Get repository root (assumes scripts is in .dev-agents/scripts)
const repoRoot = path.join(__dirname, '../../');
const configPath = path.join(__dirname, '../config/agents.config.json');
const config = JSON.parse(fs.readFileSync(configPath, 'utf8'));

// Resolve paths relative to repo root
const eventsPath = path.join(repoRoot, config.logs.events);

function writeEvent(event) {
  const eventWithTimestamp = {
    timestamp: new Date().toISOString(),
    ...event
  };

  const eventLine = JSON.stringify(eventWithTimestamp) + '\n';
  fs.appendFileSync(eventsPath, eventLine);
  
  console.log(`[Event written] ${event.agent} - ${event.severity} - ${event.message}`);
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  if (args.length < 4) {
    console.log('Usage: node write-event.js <agent> <severity> <module> <message> [source]');
    process.exit(1);
  }

  const event = {
    agent: args[0],
    severity: args[1],
    module: args[2],
    message: args[3],
    source: args[4] || 'manual'
  };

  writeEvent(event);
}

module.exports = writeEvent;
