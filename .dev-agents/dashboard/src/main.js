// Otica Agent Command Center Dashboard
// Simple dashboard to monitor agent activity

const CONFIG = {
    eventsPath: '../logs/events.jsonl',
    latestPromptPath: '../prompts/latest.md',
    latestReportPath: '../reports/latest-report.md',
    refreshInterval: 3000 // 3 seconds (faster refresh)
};

let eventStats = {
    critical: 0,
    high: 0,
    medium: 0,
    low: 0
};

let events = [];

async function fetchEvents() {
    try {
        const response = await fetch(CONFIG.eventsPath + '?t=' + Date.now());
        if (!response.ok) {
            throw new Error('Failed to fetch events');
        }
        const text = await response.text();
        const lines = text.trim().split('\n').filter(line => line.trim());
        
        events = lines.map(line => {
            try {
                return JSON.parse(line);
            } catch (e) {
                return null;
            }
        }).filter(event => event !== null);

        updateStats();
        renderEvents();
    } catch (error) {
        console.error('Error fetching events:', error);
    }
}

function updateStats() {
    eventStats = {
        critical: 0,
        high: 0,
        medium: 0,
        low: 0
    };

    events.forEach(event => {
        const severity = event.severity?.toLowerCase();
        if (eventStats[severity] !== undefined) {
            eventStats[severity]++;
        }
    });

    document.getElementById('stat-critical').textContent = eventStats.critical;
    document.getElementById('stat-high').textContent = eventStats.high;
    document.getElementById('stat-medium').textContent = eventStats.medium;
    document.getElementById('stat-low').textContent = eventStats.low;
}

function renderEvents() {
    const tbody = document.getElementById('events-body');
    
    if (events.length === 0) {
        tbody.innerHTML = '<tr><td colspan="5" class="no-events">No events detected yet. Run simulate-error.js to test.</td></tr>';
        return;
    }

    const recentEvents = events.slice(-20).reverse();
    
    tbody.innerHTML = recentEvents.map(event => {
        const time = new Date(event.timestamp).toLocaleTimeString('pt-BR');
        const severityClass = `severity-${event.severity?.toLowerCase() || 'low'}`;
        const severityBadge = getSeverityBadge(event.severity);
        
        return `
            <tr>
                <td>${time}</td>
                <td><span class="agent-badge">${event.agent || 'Unknown'}</span></td>
                <td>${severityBadge}</td>
                <td>${event.module || 'General'}</td>
                <td class="message-cell">${event.message || 'No message'}</td>
            </tr>
        `;
    }).join('');
}

function getSeverityBadge(severity) {
    const severityLower = (severity || 'low').toLowerCase();
    const colors = {
        critical: '#dc2626',
        high: '#ef4444',
        medium: '#f59e0b',
        low: '#10b981'
    };
    const color = colors[severityLower] || colors.low;
    return `<span class="severity-badge" style="background-color: ${color}20; color: ${color}; border: 1px solid ${color}">${severity || 'Unknown'}</span>`;
}

async function fetchLatestPrompt() {
    try {
        const response = await fetch(CONFIG.latestPromptPath + '?t=' + Date.now());
        if (!response.ok) {
            throw new Error('Failed to fetch prompt');
        }
        const text = await response.text();
        
        const promptElement = document.getElementById('latest-prompt');
        if (text.trim()) {
            promptElement.innerHTML = `<pre style="white-space: pre-wrap; word-wrap: break-word; font-size: 11px;">${escapeHtml(text.substring(0, 500))}${text.length > 500 ? '...' : ''}</pre>`;
        } else {
            promptElement.innerHTML = '<p class="placeholder">No prompt generated yet</p>';
        }
    } catch (error) {
        console.error('Error fetching prompt:', error);
    }
}

async function fetchLatestReport() {
    try {
        const response = await fetch(CONFIG.latestReportPath + '?t=' + Date.now());
        if (!response.ok) {
            throw new Error('Failed to fetch report');
        }
        const text = await response.text();
        
        // Extract workflow from report
        const workflowMatch = text.match(/Workflow Recomendado\s*\n\s*(.+)/);
        if (workflowMatch) {
            const workflowElement = document.getElementById('suggested-workflow');
            workflowElement.innerHTML = `<p style="color: var(--accent-primary); font-weight: 500;">${workflowMatch[1]}</p>`;
        }

        // Extract last error
        const errorMatch = text.match(/Erro Detectado\s*\n\s*(.+)/);
        if (errorMatch) {
            const errorElement = document.getElementById('last-error');
            errorElement.innerHTML = `<p style="color: var(--error); font-size: 11px;">${escapeHtml(errorMatch[1].substring(0, 100))}${errorMatch[1].length > 100 ? '...' : ''}</p>`;
        }
    } catch (error) {
        console.error('Error fetching report:', error);
    }
}

function escapeHtml(text) {
    const div = document.createElement('div');
    div.textContent = text;
    return div.innerHTML;
}

// Fetch intelligence data
async function fetchIntelligenceData() {
    try {
        // Fetch risk analysis
        const riskResponse = await fetch(`${CONFIG.snapshotsPath}/last-risk-analysis.json?t=${Date.now()}`);
        if (riskResponse.ok) {
            const riskData = await riskResponse.json();
            updateRiskDisplay(riskData);
        }

        // Fetch module health
        const moduleHealthResponse = await fetch(`${CONFIG.analyticsPath}/module-health.json?t=${Date.now()}`);
        if (moduleHealthResponse.ok) {
            const moduleHealthData = await moduleHealthResponse.json();
            window.moduleHealthData = moduleHealthData;
        }

        // Fetch incident history
        const incidentHistoryResponse = await fetch(`${CONFIG.analyticsPath}/incident-history.json?t=${Date.now()}`);
        if (incidentHistoryResponse.ok) {
            const incidentHistory = await incidentHistoryResponse.json();
            window.incidentHistory = incidentHistory;
        }

        // Fetch recurring errors
        const recurringErrorsResponse = await fetch(`${CONFIG.analyticsPath}/recurring-errors.json?t=${Date.now()}`);
        if (recurringErrorsResponse.ok) {
            const recurringErrors = await recurringErrorsResponse.json();
            window.recurringErrors = recurringErrors;
        }
    } catch (error) {
        console.error('[Error fetching intelligence data]', error);
    }
}

// Update risk display
function updateRiskDisplay(riskData) {
    const riskScoreElement = document.getElementById('system-risk-score');
    const riskLevelElement = document.getElementById('system-risk-level');
    const riskTrendElement = document.getElementById('risk-trend');

    if (riskData.score !== null) {
        riskScoreElement.textContent = `${riskData.score}/100`;
        riskLevelElement.textContent = riskData.riskLevel.toUpperCase();
        riskLevelElement.className = `risk-level ${riskData.riskLevel}`;
    }

    // Update trend
    if (riskTrendElement) {
        const trendIcon = riskTrendElement.querySelector('.trend-icon');
        const trendText = riskTrendElement.querySelector('.trend-text');
        
        if (riskData.score !== null) {
            if (riskData.score >= 70) {
                trendIcon.textContent = '↑';
                trendText.textContent = 'INCREASING';
                trendText.style.color = 'var(--critical)';
            } else if (riskData.score <= 30) {
                trendIcon.textContent = '↓';
                trendText.textContent = 'STABLE';
                trendText.style.color = 'var(--success)';
            } else {
                trendIcon.textContent = '→';
                trendText.textContent = 'MONITORING';
                trendText.style.color = 'var(--text-secondary)';
            }
        }
    }
}

// Update intelligence widgets
function updateIntelligenceWidgets() {
    // Update intelligence status
    const intelCorrelation = document.getElementById('intel-correlation');
    const intelRegression = document.getElementById('intel-regression');
    const intelArchitecture = document.getElementById('intel-architecture');

    if (intelCorrelation) {
        const hasIncidents = window.incidentHistory?.incidents?.length > 0;
        intelCorrelation.textContent = hasIncidents ? 'Active' : 'Idle';
        intelCorrelation.className = `intel-value ${hasIncidents ? 'warning' : 'active'}`;
    }

    if (intelRegression) {
        intelRegression.textContent = 'Monitoring';
        intelRegression.className = 'intel-value active';
    }

    if (intelArchitecture) {
        intelArchitecture.textContent = 'Idle';
        intelArchitecture.className = 'intel-value active';
    }

    // Update widgets if data is available
    if (window.moduleHealthData) {
        updateModuleHealthWidget(window.moduleHealthData);
    }

    if (window.incidentHistory) {
        updateIncidentTimelineWidget(window.incidentHistory);
    }

    if (window.recurringErrors) {
        updateRecurringErrorsWidget(window.recurringErrors);
    }
}

// Simple widget updates (would normally use the widget modules)
function updateModuleHealthWidget(data) {
    const container = document.getElementById('module-health-container');
    if (!container || !data.modules) return;

    let html = '<div class="module-health-widget">';
    for (const [moduleName, moduleData] of Object.entries(data.modules)) {
        const health = moduleData.health || 100;
        let statusClass = 'healthy';
        if (health < 80) statusClass = 'warning';
        if (health < 60) statusClass = 'critical';

        html += `
            <div class="module-health-item ${statusClass}">
                <div class="module-header">
                    <span class="module-name">${moduleName}</span>
                    <span class="module-status">${statusClass.toUpperCase()}</span>
                </div>
                <div class="module-metrics">
                    <div class="metric">
                        <span class="metric-label">Health</span>
                        <span class="metric-value">${health}%</span>
                    </div>
                </div>
            </div>
        `;
    }
    html += '</div>';
    container.innerHTML = html;
}

function updateIncidentTimelineWidget(data) {
    const container = document.getElementById('incident-timeline-container');
    if (!container || !data.incidents) return;

    const recentIncidents = data.incidents.slice(-5).reverse();
    
    let html = '<div class="incident-timeline">';
    if (recentIncidents.length === 0) {
        html += '<div class="no-incidents">No incidents recorded</div>';
    } else {
        recentIncidents.forEach(incident => {
            const timestamp = new Date(incident.timestamp).toLocaleTimeString('pt-BR');
            html += `
                <div class="timeline-item">
                    <div class="timeline-dot"></div>
                    <div class="timeline-content">
                        <div class="timeline-time">${timestamp}</div>
                        <div class="timeline-events">${incident.totalEvents} events</div>
                    </div>
                </div>
            `;
        });
    }
    html += '</div>';
    container.innerHTML = html;
}

function updateRecurringErrorsWidget(data) {
    const container = document.getElementById('recurring-errors-container');
    if (!container || !data.errors) return;

    const topErrors = data.errors.slice(-3).reverse();
    
    let html = '<div class="recurring-errors-widget">';
    if (topErrors.length === 0) {
        html += '<div class="no-recurring">No recurring errors detected</div>';
    } else {
        topErrors.forEach(error => {
            html += `
                <div class="recurring-error-item">
                    <div class="error-count">${error.count}x</div>
                    <div class="error-pattern">${error.pattern.substring(0, 50)}...</div>
                </div>
            `;
        });
    }
    html += '</div>';
    container.innerHTML = html;
}

function updateAgentStatus() {
    // Check which agents have been active recently
    const activeAgents = new Set(events.slice(-50).map(e => e.agent));
    
    const agentCards = document.querySelectorAll('.agent-card');
    agentCards.forEach(card => {
        const agentName = card.getAttribute('data-agent');
        const status = card.querySelector('.agent-status');
        
        // Map card data-agent to actual agent names
        const agentMap = {
            'debug': 'debug',
            'security': 'security',
            'architecture': 'architectureGuardian',
            'fiscal': 'fiscal',
            'finance': 'finance',
            'health': 'health'
        };
        
        const mappedAgent = agentMap[agentName] || agentName;
        
        if (activeAgents.has(mappedAgent)) {
            status.textContent = 'Active';
            status.style.color = 'var(--success)';
            card.style.borderColor = 'var(--success)';
        } else {
            status.textContent = 'Idle';
            status.style.color = 'var(--text-secondary)';
            card.style.borderColor = 'var(--border-color)';
        }
    });
}

async function refreshDashboard() {
    await fetchEvents();
    await fetchLatestPrompt();
    await fetchLatestReport();
    await fetchIntelligenceData();
    updateAgentStatus();
    updateIntelligenceWidgets();
}

function init() {
    console.log('Otica Agent Command Center Dashboard initialized');
    
    // Initial load
    refreshDashboard();
    
    // Refresh periodically
    setInterval(refreshDashboard, CONFIG.refreshInterval);
}

// Start when DOM is ready
if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
} else {
    init();
}
