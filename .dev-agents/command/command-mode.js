const readline = require('readline');
const { generateDailyBriefing } = require('../daily/daily-briefing');
const { runIncidentInbox } = require('../inbox/incident-inbox');
const { runQualityGate } = require('../quality-gates/quality-gate');
const { checkProcessHealth } = require('../runtime/process-health');
const { runPreDeployCheck } = require('../pre-deploy/pre-deploy-check');
const { generateCommitRiskSummary } = require('../git-intelligence/commit-risk-summary');
const child_process = require('child_process');
const path = require('path');

const rl = readline.createInterface({
  input: process.stdin,
  output: process.stdout
});

function displayMenu() {
  console.clear();
  console.log('\nOtica Agent Command Center');
  console.log('='.repeat(50));
  console.log('\n[1] Daily Briefing      - Generate daily summary');
  console.log('[2] Incident Inbox      - Triage incidents');
  console.log('[3] Health Check        - System health status');
  console.log('[4] Quality Gate        - Pre-deployment validation');
  console.log('[5] Pre Deploy          - Run pre-deploy checks');
  console.log('[6] Git Risk            - Analyze git changes risk');
  console.log('[7] Runtime Status      - Runtime metrics');
  console.log('[8] Protection Layer    - Security checks');
  console.log('[9] Start Dashboard     - Open web dashboard');
  console.log('[0] Exit\n');
}

function executeCommand(choice) {
  console.log('\n');
  
  switch (choice) {
    case '1':
      console.log('[Daily Briefing]');
      console.log('='.repeat(50));
      try {
        const briefing = generateDailyBriefing();
        console.log('Data: ' + briefing.date);
        console.log('Risco: ' + briefing.overall.riskLevel.toUpperCase() + ' (' + briefing.overall.riskScore + '/100)');
        console.log('Incidentes Recentes: ' + briefing.incidents.recent.length);
        console.log('Workflows Sugeridos: ' + briefing.workflows.length);
        console.log('\nSummary saved to: .dev-agents/daily/daily-summary.md');
      } catch (error) {
        console.error('Error: ' + error.message);
      }
      break;
      
    case '2':
      console.log('[Incident Inbox]');
      console.log('='.repeat(50));
      try {
        const inbox = runIncidentInbox();
        console.log('Total Incidents: ' + inbox.summary.total);
        console.log('New: ' + inbox.summary.new);
        console.log('Critical Priority: ' + inbox.summary.criticalPriority);
        console.log('High Priority: ' + inbox.summary.highPriority);
        console.log('\nReport saved to: .dev-agents/inbox/triage-report.md');
      } catch (error) {
        console.error('Error: ' + error.message);
      }
      break;
      
    case '3':
      console.log('[Health Check]');
      console.log('='.repeat(50));
      try {
        const health = checkProcessHealth();
        console.log('Status: ' + health.summary.health.toUpperCase());
        console.log('Running: ' + health.summary.running + '/' + health.summary.total);
      } catch (error) {
        console.error('Error: ' + error.message);
      }
      break;
      
    case '4':
      console.log('[Quality Gate]');
      console.log('='.repeat(50));
      try {
        const gate = runQualityGate();
        const statusIcon = gate.passed ? 'OK' : 'BLOCKED';
        console.log('Status: ' + statusIcon);
        console.log('Blockers: ' + gate.blockers.length);
        console.log('Warnings: ' + gate.warnings.length);
        console.log('\nReport saved to: .dev-agents/quality-gates/quality-report.md');
      } catch (error) {
        console.error('Error: ' + error.message);
      }
      break;
      
    case '5':
      console.log('[Pre Deploy Check]');
      console.log('='.repeat(50));
      try {
        const predeploy = runPreDeployCheck();
        console.log('Ready: ' + (predeploy.overall.ready ? 'YES' : 'NO'));
        console.log('Risk Level: ' + predeploy.overall.riskLevel.toUpperCase());
        console.log('Blockers: ' + predeploy.overall.blockers.length);
        console.log('\nReport saved to: .dev-agents/reports/pre-deploy-readiness.md');
      } catch (error) {
        console.error('Error: ' + error.message);
      }
      break;
      
    case '6':
      console.log('[Git Risk Analysis]');
      console.log('='.repeat(50));
      try {
        const gitRisk = generateCommitRiskSummary();
        console.log('Risk Score: ' + gitRisk.overallRisk.score + '/100');
        console.log('Risk Level: ' + gitRisk.overallRisk.level.toUpperCase());
        console.log('Blockers: ' + gitRisk.overallRisk.blockers.length);
        console.log('Warnings: ' + gitRisk.overallRisk.warnings.length);
        console.log('\nReport saved to: .dev-agents/reports/commit-risk-summary.md');
      } catch (error) {
        console.error('Error: ' + error.message);
      }
      break;
      
    case '7':
      console.log('[Runtime Status]');
      console.log('='.repeat(50));
      try {
        const runtimeScript = path.join(__dirname, '../runtime/runtime-monitor.js');
        child_process.exec('node ' + runtimeScript + ' --monitor', (error, stdout, stderr) => {
          if (error) {
            console.error('Error: ' + error.message);
            return;
          }
          console.log(stdout);
        });
      } catch (error) {
        console.error('Error: ' + error.message);
      }
      break;
      
    case '8':
      console.log('[Protection Layer]');
      console.log('='.repeat(50));
      console.log('Running tenant leakage, RBAC, and dangerous patterns checks...');
      try {
        const tenantScript = path.join(__dirname, '../protection/tenant-leakage-check.js');
        const rbacScript = path.join(__dirname, '../protection/rbac-check.js');
        const dangerousScript = path.join(__dirname, '../protection/dangerous-patterns-check.js');
        
        console.log('\n--- Tenant Leakage ---');
        child_process.exec('node ' + tenantScript + ' --check', (error, stdout, stderr) => {
          if (error) console.error('Error: ' + error.message);
          else console.log(stdout);
        });
        
        console.log('\n--- RBAC Check ---');
        child_process.exec('node ' + rbacScript + ' --check', (error, stdout, stderr) => {
          if (error) console.error('Error: ' + error.message);
          else console.log(stdout);
        });
        
        console.log('\n--- Dangerous Patterns ---');
        child_process.exec('node ' + dangerousScript + ' --check', (error, stdout, stderr) => {
          if (error) console.error('Error: ' + error.message);
          else console.log(stdout);
        });
        
        console.log('\nReports saved to: .dev-agents/reports/protection/');
      } catch (error) {
        console.error('Error: ' + error.message);
      }
      break;
      
    case '9':
      console.log('[Starting Dashboard]');
      console.log('='.repeat(50));
      console.log('Opening dashboard at http://localhost:8080');
      console.log('Press Ctrl+C to stop\n');
      try {
        const dashboardScript = path.join(__dirname, '../../dashboard');
        child_process.exec('cd ' + dashboardScript + ' && python -m http.server 8080');
      } catch (error) {
        console.error('Error: ' + error.message);
      }
      break;
      
    case '0':
      console.log('\nExiting Otica Agent Command Center...\n');
      rl.close();
      process.exit(0);
      
    default:
      console.log('Invalid choice. Please try again.\n');
  }
  
  console.log('\nPress Enter to continue...');
}

function promptUser() {
  rl.question('Select an option: ', (answer) => {
    executeCommand(answer.trim());
    
    rl.question('', () => {
      displayMenu();
      promptUser();
    });
  });
}

if (require.main === module) {
  displayMenu();
  promptUser();
}

module.exports = { displayMenu, executeCommand };
