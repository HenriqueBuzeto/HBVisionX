// Incident Timeline Widget
// Displays incidents chronologically

function createIncidentTimeline(containerId, incidentHistory) {
  const container = document.getElementById(containerId);
  if (!container) return;

  const incidents = incidentHistory.incidents || [];
  const recentIncidents = incidents.slice(-10).reverse();
  
  let html = '<div class="incident-timeline">';
  
  if (recentIncidents.length === 0) {
    html += '<div class="no-incidents">No incidents recorded</div>';
  } else {
    recentIncidents.forEach(incident => {
      const timestamp = new Date(incident.timestamp).toLocaleString('pt-BR');
      
      html += `
        <div class="timeline-item">
          <div class="timeline-dot"></div>
          <div class="timeline-content">
            <div class="timeline-time">${timestamp}</div>
            <div class="timeline-events">${incident.totalEvents} events</div>
            <div class="timeline-patterns">${incident.uniquePatterns} unique patterns</div>
            ${incident.recurringErrors > 0 ? `
              <div class="timeline-alert">${incident.recurringErrors} recurring errors</div>
            ` : ''}
          </div>
        </div>
      `;
    });
  }
  
  html += '</div>';
  container.innerHTML = html;
}

module.exports = { createIncidentTimeline };
