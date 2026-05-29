// Recurring Errors Widget
// Displays recurring errors with frequency

function createRecurringErrorsWidget(containerId, recurringErrors) {
  const container = document.getElementById(containerId);
  if (!container) return;

  const errors = recurringErrors.errors || [];
  const topErrors = errors.slice(-5).reverse();
  
  let html = '<div class="recurring-errors-widget">';
  
  if (topErrors.length === 0) {
    html += '<div class="no-recurring">No recurring errors detected</div>';
  } else {
    topErrors.forEach(error => {
      const severity = error.severity || 'medium';
      const severityClass = `severity-${severity}`;
      
      html += `
        <div class="recurring-error-item">
          <div class="error-count">${error.count}x</div>
          <div class="error-pattern">${error.pattern.substring(0, 60)}...</div>
          <div class="error-meta">
            <span class="error-severity ${severityClass}">${severity}</span>
            <span class="error-modules">${error.modules.join(', ')}</span>
          </div>
        </div>
      `;
    });
  }
  
  html += '</div>';
  container.innerHTML = html;
}

module.exports = { createRecurringErrorsWidget };
