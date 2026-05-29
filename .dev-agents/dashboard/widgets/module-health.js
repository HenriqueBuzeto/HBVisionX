// Module Health Widget
// Displays detailed health information per module

function createModuleHealthWidget(containerId, moduleHealthData) {
  const container = document.getElementById(containerId);
  if (!container) return;

  const modules = Object.entries(moduleHealthData.modules || {});
  
  let html = '<div class="module-health-widget">';
  
  modules.forEach(([moduleName, data]) => {
    const health = data.health || 100;
    const errors = data.errors || 0;
    const lastError = data.lastError;
    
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
          <div class="metric">
            <span class="metric-label">Errors</span>
            <span class="metric-value">${errors}</span>
          </div>
        </div>
        ${lastError ? `
          <div class="module-last-error">
            <span class="error-label">Last Error:</span>
            <span class="error-value">${lastError.substring(0, 50)}...</span>
          </div>
        ` : ''}
      </div>
    `;
  });
  
  html += '</div>';
  container.innerHTML = html;
}

module.exports = { createModuleHealthWidget };
