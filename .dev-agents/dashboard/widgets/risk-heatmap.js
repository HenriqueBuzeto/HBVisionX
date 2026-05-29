// Risk Heatmap Widget
// Displays module health as a heatmap

function createRiskHeatmap(containerId, moduleHealthData) {
  const container = document.getElementById(containerId);
  if (!container) return;

  const modules = Object.entries(moduleHealthData.modules || {});
  
  let html = '<div class="risk-heatmap">';
  
  modules.forEach(([moduleName, data]) => {
    const health = data.health || 100;
    const errors = data.errors || 0;
    
    // Determine color based on health
    let color;
    if (health >= 80) color = '#10b981';
    else if (health >= 60) color = '#f59e0b';
    else if (health >= 40) color = '#ef4444';
    else color = '#dc2626';
    
    html += `
      <div class="heatmap-item">
        <div class="heatmap-bar" style="background-color: ${color}; width: ${health}%"></div>
        <div class="heatmap-info">
          <span class="heatmap-module">${moduleName}</span>
          <span class="heatmap-health">${health}%</span>
        </div>
        ${errors > 0 ? `<span class="heatmap-errors">${errors} errors</span>` : ''}
      </div>
    `;
  });
  
  html += '</div>';
  container.innerHTML = html;
}

module.exports = { createRiskHeatmap };
