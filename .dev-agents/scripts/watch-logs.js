const fs = require('fs');
const path = require('path');
const { spawn } = require('child_process');

// Get repository root (assumes scripts is in .dev-agents/scripts)
const repoRoot = path.join(__dirname, '../../');
const configPath = path.join(__dirname, '../config/agents.config.json');
const config = JSON.parse(fs.readFileSync(configPath, 'utf8'));

const generatePrompt = require('./generate-prompt');
const writeEvent = require('./write-event');

const watchedFiles = {};
const lastPositions = {};

function initLog(filePath) {
  if (!fs.existsSync(filePath)) {
    fs.writeFileSync(filePath, '');
  }
  lastPositions[filePath] = 0;
}

function watchFile(filePath) {
  initLog(filePath);
  
  const watcher = fs.watch(filePath, (eventType) => {
    if (eventType === 'change') {
      processNewLines(filePath);
    }
  });

  watchedFiles[filePath] = watcher;
  console.log(`[Watching] ${filePath}`);
}

function processNewLines(filePath) {
  const stats = fs.statSync(filePath);
  const currentSize = stats.size;
  const lastPos = lastPositions[filePath] || 0;

  if (currentSize <= lastPos) {
    return; // File was truncated or no new content
  }

  const stream = fs.createReadStream(filePath, {
    start: lastPos,
    encoding: 'utf8'
  });

  let buffer = '';
  stream.on('data', (chunk) => {
    buffer += chunk;
    const lines = buffer.split('\n');
    buffer = lines.pop(); // Keep incomplete line

    for (const line of lines) {
      if (line.trim()) {
        processLine(line, filePath);
      }
    }
  });

  stream.on('end', () => {
    lastPositions[filePath] = currentSize;
  });

  stream.on('error', (err) => {
    console.error(`[Error reading ${filePath}]`, err.message);
  });
}

function processLine(line, source) {
  // Check if line contains error patterns
  const errorPatterns = ['error', 'exception', 'failed', 'warning', 'critical'];
  const lowerLine = line.toLowerCase();

  if (errorPatterns.some(pattern => lowerLine.includes(pattern))) {
    console.log(`[Error detected] ${line.substring(0, 100)}...`);
    
    // Generate prompt
    try {
      generatePrompt(line, path.basename(source));
    } catch (err) {
      console.error('[Error generating prompt]', err.message);
    }
  }
}

function startWatching() {
  const frontendLog = path.join(repoRoot, config.logs.frontend);
  const backendLog = path.join(repoRoot, config.logs.backend);

  watchFile(frontendLog);
  watchFile(backendLog);

  console.log('[Log watcher started]');
  console.log('Press Ctrl+C to stop');
}

function stopWatching() {
  for (const [filePath, watcher] of Object.entries(watchedFiles)) {
    watcher.close();
    console.log(`[Stopped watching] ${filePath}`);
  }
  console.log('[Log watcher stopped]');
}

process.on('SIGINT', () => {
  stopWatching();
  process.exit(0);
});

// CLI usage
if (require.main === module) {
  startWatching();
}

module.exports = { startWatching, stopWatching };
