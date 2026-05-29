const fs = require('fs');
const path = require('path');

// Get repository root (assumes scripts is in .dev-agents/scripts)
const repoRoot = path.join(__dirname, '../../');
const configPath = path.join(__dirname, '../config/agents.config.json');
const config = JSON.parse(fs.readFileSync(configPath, 'utf8'));

const classifyEvent = require('./classify-event');
const writeEvent = require('./write-event');

function loadTemplate(templateName) {
  const templatePath = path.join(__dirname, `../prompts/templates/${templateName}.md`);
  if (!fs.existsSync(templatePath)) {
    return null;
  }
  return fs.readFileSync(templatePath, 'utf8');
}

function generatePrompt(errorLog, source = 'unknown') {
  const classification = classifyEvent(errorLog);
  
  // Select template based on classification
  let templateName = 'fix-error';
  const agentTemplateMap = {
    'debug': 'fix-error',
    'codeReview': 'review-code',
    'architectureGuardian': 'architecture-review',
    'security': 'security-review',
    'businessRules': 'business-rule-check',
    'health': 'health-check',
    'migration': 'migration-check',
    'fiscal': 'fiscal-check',
    'finance': 'finance-check'
  };
  templateName = agentTemplateMap[classification.agent] || 'fix-error';

  const template = loadTemplate(templateName);
  if (!template) {
    console.error(`Template not found: ${templateName}`);
    return null;
  }

  // Replace placeholders
  let prompt = template
    .replace(/{{ERROR_LOG}}/g, errorLog)
    .replace(/{{CLASSIFICATION}}/g, classification.errorType)
    .replace(/{{MODULE}}/g, classification.module)
    .replace(/{{SEVERITY}}/g, classification.severity)
    .replace(/{{AGENT}}/g, classification.agent)
    .replace(/{{WORKFLOW}}/g, classification.workflow);

  // Write latest prompt (resolve relative to repo root)
  const latestPromptPath = path.join(repoRoot, config.outputs.latestPrompt);
  fs.writeFileSync(latestPromptPath, prompt);

  // Write report (resolve relative to repo root)
  const reportPath = path.join(repoRoot, config.outputs.latestReport);
  const report = `# Relatório de Análise - ${new Date().toLocaleString('pt-BR')}

## Erro Detectado
${errorLog}

## Classificação
- **Agente**: ${classification.agent}
- **Severidade**: ${classification.severity}
- **Módulo**: ${classification.module}
- **Tipo de Erro**: ${classification.errorType}
- **Fonte**: ${source}

## Workflow Recomendado
${classification.workflow}

## Próximos Passos
1. Execute o workflow recomendado no Windsurf
2. Revise o prompt gerado em ${latestPromptPath}
3. Aplique as correções necessárias
4. Valide com typecheck/build
`;
  fs.writeFileSync(reportPath, report);

  // Write event
  writeEvent({
    agent: classification.agent,
    severity: classification.severity,
    module: classification.module,
    message: `Prompt gerado para: ${errorLog.substring(0, 50)}...`,
    source
  });

  console.log(`[Prompt generated] ${latestPromptPath}`);
  console.log(`[Report generated] ${reportPath}`);
  console.log(`[Classification] ${classification.agent} - ${classification.severity} - ${classification.module}`);

  return {
    prompt,
    report,
    classification
  };
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  if (args.length < 1) {
    console.log('Usage: node generate-prompt.js <error-log> [source]');
    process.exit(1);
  }

  generatePrompt(args.join(' '), args[1] || 'manual');
}

module.exports = generatePrompt;
