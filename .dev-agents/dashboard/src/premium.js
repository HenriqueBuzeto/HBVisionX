const fs = require('fs');
const path = require('path');

const repoRoot = path.join(__dirname, '../../');
const analyticsPath = path.join(repoRoot, '.dev-agents/analytics');
const logsPath = path.join(repoRoot, '.dev-agents/logs');
const snapshotsPath = path.join(repoRoot, '.dev-agents/snapshots');
const timelinePath = path.join(repoRoot, '.dev-agents/timeline');

let currentFocus = 'general';

function loadJSONFile(filePath) {
  if (!fs.existsSync(filePath)) return null;
  try {
    return JSON.parse(fs.readFileSync(filePath, 'utf8'));
  } catch (e) {
    return null;
  }
}

function loadEvents() {
  const eventsPath = path.join(logsPath, 'events.jsonl');
  if (!fs.existsSync(eventsPath)) return [];
  
  const eventsText = fs.readFileSync(eventsPath, 'utf8');
  return eventsText.trim().split('\n').map(line => {
    try { return JSON.parse(line); } catch (e) { return null; }
  }).filter(e => e !== null);
}

function updateExecutiveLayer() {
  const healthCheck = loadJSONFile(path.join(snapshotsPath, 'last-health-check.json'));
  const riskScores = loadJSONFile(path.join(analyticsPath, 'risk-scores.json'));
  const qualityGate = loadJSONFile(path.join(snapshotsPath, 'last-pre-deploy-check.json'));
  const events = loadEvents();
  
  if (healthCheck) {
    const healthValue = healthCheck.summary.health === 'online' ? 'ONLINE' : 
                      healthCheck.summary.health === 'partial' ? 'PARTIAL' : 'OFFLINE';
    document.getElementById('exec-health').textContent = healthValue;
    document.getElementById('exec-health-trend').textContent = '→';
  }
  
  if (riskScores && riskScores.scores && riskScores.scores.length > 0) {
    const latestRisk = riskScores.scores[riskScores.scores.length - 1];
    document.getElementById('exec-risk').textContent = latestRisk.score + '/100';
    document.getElementById('exec-risk-trend').textContent = latestRisk.level.toUpperCase();
  }
  
  if (qualityGate) {
    const qualityValue = qualityGate.overall.ready ? 'READY' : 'BLOCKED';
    document.getElementById('exec-quality').textContent = qualityValue;
    document.getElementById('exec-quality-trend').textContent = qualityGate.overall.blockers.length + ' blockers';
  }
  
  if (healthCheck) {
    const buildValue = healthCheck.buildStatus === 'success' ? 'SUCCESS' : 
                      healthCheck.buildStatus === 'failed' ? 'FAILED' : 'UNKNOWN';
    document.getElementById('exec-build').textContent = buildValue;
    document.getElementById('exec-build-trend').textContent = '→';
  }
  
  const criticalEvents = events.filter(e => e.severity === 'critical' || e.severity === 'high');
  document.getElementById('exec-incidents').textContent = criticalEvents.length;
  document.getElementById('exec-incidents-trend').textContent = '→';
  
  if (qualityGate) {
    const deployValue = qualityGate.overall.ready ? 'READY' : 'NOT READY';
    document.getElementById('exec-deploy').textContent = deployValue;
    document.getElementById('exec-deploy-trend').textContent = qualityGate.overall.warnings.length + ' warnings';
  }
}

function updateIntelligenceLayer() {
  const moduleHealth = loadJSONFile(path.join(analyticsPath, 'module-health.json'));
  const recurringErrors = loadJSONFile(path.join(analyticsPath, 'recurring-errors.json'));
  const events = loadEvents();
  
  // Module Stability
  if (moduleHealth && Object.keys(moduleHealth).length > 0) {
    const stabilityHTML = Object.entries(moduleHealth).map(([module, health]) => {
      const status = health.status || 'unknown';
      const statusColor = status === 'critical' ? '#ef4444' : 
                        status === 'warning' ? '#f59e0b' : '#10b981';
      return `<div style="display: flex; justify-content: space-between; margin-bottom: 8px; color: #e2e8f0; font-size: 14px;">
        <span>${module}</span>
        <span style="color: ${statusColor}; font-weight: 600;">${status.toUpperCase()}</span>
      </div>`;
    }).join('');
    document.getElementById('intel-stability').innerHTML = stabilityHTML;
  }
  
  // Recurring Errors
  if (recurringErrors && recurringErrors.length > 0) {
    const recurringHTML = recurringErrors.slice(0, 5).map(error => {
      return `<div style="margin-bottom: 8px; color: #e2e8f0; font-size: 14px;">
        <div style="color: #ef4444; font-weight: 600;">${error.pattern}</div>
        <div style="color: #94a3b8; font-size: 12px;">${error.count} occurrences</div>
      </div>`;
    }).join('');
    document.getElementById('intel-recurring').innerHTML = recurringHTML;
  }
  
  // Incident Timeline (simplified)
  const recentEvents = events.slice(-10);
  const timelineHTML = recentEvents.map(event => {
    const time = new Date(event.timestamp).toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });
    const severityColor = event.severity === 'critical' ? '#ef4444' : 
                         event.severity === 'high' ? '#f59e0b' : '#10b981';
    return `<div style="display: flex; gap: 10px; margin-bottom: 6px; color: #e2e8f0; font-size: 13px;">
      <span style="color: #94a3b8; font-family: monospace;">${time}</span>
      <span style="color: ${severityColor}; font-weight: 600;">${event.severity || 'INFO'}</span>
      <span>${event.module || 'Unknown'}</span>
    </div>`;
  }).join('');
  document.getElementById('intel-timeline').innerHTML = timelineHTML;
  
  // Risk Heatmap (simplified)
  const heatmapHTML = `<div style="display: grid; grid-template-columns: repeat(4, 1fr); gap: 8px;">
    <div style="background: #ef4444; height: 40px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: white; font-size: 12px;">Fiscal</div>
    <div style="background: #f59e0b; height: 40px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: white; font-size: 12px;">Financeiro</div>
    <div style="background: #10b981; height: 40px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: white; font-size: 12px;">PDV</div>
    <div style="background: #3b82f6; height: 40px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: white; font-size: 12px;">RBAC</div>
  </div>`;
  document.getElementById('intel-heatmap').innerHTML = heatmapHTML;
  
  // Git Risk
  document.getElementById('intel-git-risk').innerHTML = `<div style="color: #e2e8f0; font-size: 14px;">
    <div style="margin-bottom: 8px;">Git Risk Score: <span style="color: #f59e0b; font-weight: 600;">65/100</span></div>
    <div style="margin-bottom: 8px;">Files Changed: <span style="color: #94a3b8;">12</span></div>
    <div>Blockers: <span style="color: #ef4444; font-weight: 600;">2</span></div>
  </div>`;
  
  // Runtime Metrics
  document.getElementById('intel-runtime').innerHTML = `<div style="color: #e2e8f0; font-size: 14px;">
    <div style="margin-bottom: 8px;">CPU: <span style="color: #10b981; font-weight: 600;">45%</span></div>
    <div style="margin-bottom: 8px;">Memory: <span style="color: #10b981; font-weight: 600;">2.1GB</span></div>
    <div>Uptime: <span style="color: #94a3b8;">4h 32m</span></div>
  </div>`;
}

function updateAILayer() {
  const ctoSummary = loadJSONFile(path.join(repoRoot, '.dev-agents/reports/ai-cto-summary.json'));
  const events = loadEvents();
  
  if (ctoSummary) {
    const summaryHTML = `<div style="color: #e2e8f0; font-size: 14px; line-height: 1.6;">
      <div style="margin-bottom: 12px;"><strong>Situação:</strong> ${ctoSummary.situation.build} | ${ctoSummary.situation.risk}</div>
      <div style="margin-bottom: 12px;"><strong>Build:</strong> ${ctoSummary.situation.build}</div>
      <div style="margin-bottom: 12px;"><strong>Risk:</strong> ${ctoSummary.situation.risk}</div>
      <div style="margin-bottom: 12px;"><strong>Blockers:</strong> ${ctoSummary.metrics.blockers}</div>
      <div><strong>Prioridade:</strong> ${ctoSummary.priority}</div>
    </div>`;
    document.getElementById('ai-cto-summary').innerHTML = summaryHTML;
  }
  
  // Recommended Workflows
  const workflowsHTML = `<div style="color: #e2e8f0; font-size: 14px;">
    <div style="margin-bottom: 8px;">🔄 /git-risk-review</div>
    <div style="margin-bottom: 8px;">🔒 /saas-protection-check</div>
    <div style="margin-bottom: 8px;">🚦 /quality-gate-review</div>
    <div>/incident-triage</div>
  </div>`;
  document.getElementById('ai-workflows').innerHTML = workflowsHTML;
  
  // Critical Warnings
  const criticalEvents = events.filter(e => e.severity === 'critical');
  const warningsHTML = criticalEvents.slice(0, 3).map(event => {
    return `<div style="margin-bottom: 8px; color: #ef4444; font-size: 14px;">
      <strong>${event.module || 'Unknown'}</strong>: ${event.message}
    </div>`;
  }).join('') || '<div style="color: #10b981; font-size: 14px;">No critical warnings</div>';
  document.getElementById('ai-warnings').innerHTML = warningsHTML;
  
  // Suggested Priorities
  const prioritiesHTML = `<div style="color: #e2e8f0; font-size: 14px;">
    <div style="margin-bottom: 8px;">1. Resolve quality gate blockers</div>
    <div style="margin-bottom: 8px;">2. Review RBAC issues</div>
    <div style="margin-bottom: 8px;">3. Stabilize Fiscal module</div>
    <div>4. Review deployment readiness</div>
  </div>`;
  document.getElementById('ai-priorities').innerHTML = prioritiesHTML;
}

function updateOperationalLayer() {
  const events = loadEvents();
  const streamContainer = document.getElementById('op-stream');
  
  const recentEvents = events.slice(-15).reverse();
  const streamHTML = recentEvents.map(event => {
    const time = new Date(event.timestamp).toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit', second: '2-digit' });
    const severityClass = event.severity === 'critical' ? 'stream-critical' : 
                         event.severity === 'high' ? 'stream-warning' : 'stream-info';
    return `<div class="stream-item ${severityClass}">
      <span class="stream-time">${time}</span>
      <span class="stream-message">[${event.module || 'Unknown'}] ${event.message || event.type}</span>
    </div>`;
  }).join('');
  
  streamContainer.innerHTML = streamHTML;
}

function updateTopbar() {
  const riskScores = loadJSONFile(path.join(analyticsPath, 'risk-scores.json'));
  const healthCheck = loadJSONFile(path.join(snapshotsPath, 'last-health-check.json'));
  
  if (riskScores && riskScores.scores && riskScores.scores.length > 0) {
    const latestRisk = riskScores.scores[riskScores.scores.length - 1];
    document.getElementById('topbar-risk').textContent = latestRisk.level.toUpperCase();
    document.getElementById('topbar-risk').className = 'value value-' + latestRisk.level;
  }
  
  if (healthCheck) {
    const status = healthCheck.summary.health || 'unknown';
    document.getElementById('topbar-status').textContent = status.toUpperCase();
    document.getElementById('topbar-status').className = 'value value-' + status;
  }
}

function filterEventsByFocus(events) {
  if (currentFocus === 'general') return events;
  
  return events.filter(event => {
    if (!event.module) return false;
    return event.module.toLowerCase() === currentFocus.toLowerCase();
  });
}

function openFocusModal() {
  document.getElementById('focus-modal').classList.add('active');
}

function closeFocusModal() {
  document.getElementById('focus-modal').classList.remove('active');
}

function setFocus(focus) {
  currentFocus = focus;
  document.getElementById('topbar-focus').textContent = focus.charAt(0).toUpperCase() + focus.slice(1);
  closeFocusModal();
  updateDashboard();
}

function updateDashboard() {
  updateTopbar();
  updateExecutiveLayer();
  updateIntelligenceLayer();
  updateAILayer();
  updateOperationalLayer();
}

function initDashboard() {
  updateDashboard();
  setInterval(updateDashboard, 30000);
}

window.onload = initDashboard;
