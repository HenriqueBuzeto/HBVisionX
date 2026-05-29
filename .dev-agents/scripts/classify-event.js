const fs = require('fs');
const path = require('path');

// Get repository root (assumes scripts is in .dev-agents/scripts)
const repoRoot = path.join(__dirname, '../../');
const configPath = path.join(__dirname, '../config/agents.config.json');
const errorPatternsPath = path.join(__dirname, '../config/error-patterns.json');
const modulesConfigPath = path.join(__dirname, '../config/modules.config.json');

const config = JSON.parse(fs.readFileSync(configPath, 'utf8'));
const errorPatterns = JSON.parse(fs.readFileSync(errorPatternsPath, 'utf8'));
const modulesConfig = JSON.parse(fs.readFileSync(modulesConfigPath, 'utf8'));

function classifyEvent(errorText) {
  const lowerText = errorText.toLowerCase();
  
  // Find matching pattern
  let matchedPattern = null;
  for (const pattern of errorPatterns.patterns) {
    const regex = new RegExp(pattern.pattern, 'i');
    if (regex.test(lowerText)) {
      matchedPattern = pattern;
      break;
    }
  }

  // Determine module
  let module = 'General';
  for (const mod of modulesConfig.modules) {
    for (const modPath of mod.paths) {
      if (lowerText.includes(modPath.toLowerCase())) {
        module = mod.name;
        break;
      }
    }
    if (module !== 'General') break;
  }

  // Determine error type
  let errorType = 'unknown';
  if (lowerText.includes('error:') || lowerText.includes('exception')) {
    errorType = 'runtime';
  } else if (lowerText.includes('ts') || lowerText.includes('type')) {
    errorType = 'type';
  } else if (lowerText.includes('build') || lowerText.includes('compilation')) {
    errorType = 'build';
  } else if (lowerText.includes('warning') || lowerText.includes('warn')) {
    errorType = 'warning';
  }

  // Determine recommended workflow
  let workflow = 'fix-current-error';
  if (matchedPattern) {
    const agentMap = {
      'debug': 'fix-current-error',
      'codeReview': 'review-last-changes',
      'architectureGuardian': 'architecture-check',
      'security': 'security-check',
      'businessRules': 'business-rules-check',
      'health': 'health-check',
      'migration': 'migration-check',
      'fiscal': 'fiscal-check',
      'finance': 'finance-check'
    };
    workflow = agentMap[matchedPattern.agent] || 'fix-current-error';
  }

  return {
    agent: matchedPattern?.agent || 'debug',
    severity: matchedPattern?.severity || 'medium',
    module,
    errorType,
    workflow
  };
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  if (args.length < 1) {
    console.log('Usage: node classify-event.js <error-text>');
    process.exit(1);
  }

  const result = classifyEvent(args.join(' '));
  console.log(JSON.stringify(result, null, 2));
}

module.exports = classifyEvent;
