const fs = require('fs');
const path = require('path');

// Get repository root (assumes scripts is in .dev-agents/scripts)
const repoRoot = path.join(__dirname, '../../');
const configPath = path.join(__dirname, '../config/agents.config.json');
const config = JSON.parse(fs.readFileSync(configPath, 'utf8'));

// Resolve log paths
const frontendLog = path.join(repoRoot, config.logs.frontend);
const backendLog = path.join(repoRoot, config.logs.backend);

// Fake errors to simulate
const frontendErrors = [
  '[ERROR] TypeError: Cannot read property \'x\' of undefined at PDVComponent.tsx:45',
  '[ERROR] Failed to compile: TS2345: Argument of type \'string\' is not assignable to parameter of type \'number\'',
  '[ERROR] Error: Network request failed at apiFetch.ts:23',
  '[CRITICAL] Unhandled Rejection: ReferenceError: sale is not defined',
  '[WARNING] Deprecated method used: componentWillReceiveProps',
  '[ERROR] Build failed: Module not found: Error: Can\'t resolve \'./missing-component\'',
  '[ERROR] TypeError: sale.items.map is not a function',
  '[CRITICAL] Security warning: CSRF token missing in request'
];

const backendErrors = [
  '[ERROR] System.InvalidOperationException: Sequence contains no elements at SaleService.cs:156',
  '[ERROR] Npgsql.NpgsqlException: 42P01: relation \"sales\" does not exist',
  '[CRITICAL] Unauthorized: User does not have permission approve_discount',
  '[ERROR] System.NullReferenceException: Object reference not set to an instance at DiscountController.cs:89',
  '[ERROR] Fiscal integration failed: Focus API returned 500 Internal Server Error',
  '[CRITICAL] Tenant isolation violation: Data from tenant 123 accessed by tenant 456',
  '[ERROR] Payment gateway error: Asaas webhook validation failed',
  '[ERROR] Migration error: Duplicate key value violates unique constraint',
  '[CRITICAL] Database connection timeout: Connection string invalid',
  '[ERROR] Business rule violation: Sale attempted without open cash register'
];

function appendRandomError(logPath, errors) {
  const randomError = errors[Math.floor(Math.random() * errors.length)];
  const timestamp = new Date().toISOString();
  const logLine = `[${timestamp}] ${randomError}\n`;
  
  fs.appendFileSync(logPath, logLine);
  return randomError;
}

function simulateErrors(count = 5) {
  console.log('[Simulating Errors]');
  console.log('='.repeat(50));
  
  for (let i = 0; i < count; i++) {
    const frontendError = appendRandomError(frontendLog, frontendErrors);
    const backendError = appendRandomError(backendLog, backendErrors);
    
    console.log(`[${i + 1}/${count}] Frontend: ${frontendError.substring(0, 60)}...`);
    console.log(`[${i + 1}/${count}] Backend: ${backendError.substring(0, 60)}...`);
    console.log();
  }
  
  console.log('[Simulation Complete]');
  console.log(`Frontend log: ${frontendLog}`);
  console.log(`Backend log: ${backendLog}`);
  console.log('\nNow run: node .dev-agents/scripts/generate-prompt.js "<error>"');
  console.log('Or start the command center to auto-detect: node .dev-agents/scripts/start-command-center.js');
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  const count = parseInt(args[0]) || 5;
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node simulate-error.js [count]');
    console.log('Example: node simulate-error.js 10');
    console.log('Simulates fake errors in frontend.log and backend.log');
    process.exit(0);
  }
  
  simulateErrors(count);
}

module.exports = simulateErrors;
