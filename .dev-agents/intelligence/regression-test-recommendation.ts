import { storageManager } from '../core/storage-manager';
import { logger } from '../core/logger';
import { eventBus } from '../core/event-bus';
import { Module } from '../shared/types';
import { regressionMemoryEngine, RegressionEntry } from './regression-memory';

/**
 * Regression Test Recommendation - FASE 11.4
 * 
 * Sugerir testes específicos baseados em regressões históricas.
 * 
 * Exemplo:
 * "essa regressão já aconteceu antes"
 * → sugerir teste específico
 * 
 * Recursos:
 * - Integra com Regression Memory
 * - Sugerir testes para regressões recorrentes
 * - Priorizar regressões críticas
 * - Gerar relatório de recomendações
 */

export interface RegressionTestRecommendation {
  id: string;
  regression: RegressionEntry;
  suggestedTest: string;
  testType: 'unit' | 'integration' | 'e2e' | 'contract' | 'security';
  priority: 'critical' | 'high' | 'medium' | 'low';
  reason: string;
  estimatedTime?: string;
  command?: string;
}

export interface RegressionTestResult {
  recommendations: RegressionTestRecommendation[];
  totalRecommendations: number;
  criticalRecommendations: number;
  byModule: Record<string, number>;
  calculatedAt: string;
}

export class RegressionTestRecommendationEngine {
  private static instance: RegressionTestRecommendationEngine;

  private constructor() {}

  static getInstance(): RegressionTestRecommendationEngine {
    if (!RegressionTestRecommendationEngine.instance) {
      RegressionTestRecommendationEngine.instance = new RegressionTestRecommendationEngine();
    }
    return RegressionTestRecommendationEngine.instance;
  }

  /**
   * Gerar recomendações de teste baseadas em regressões
   */
  async generate(): Promise<RegressionTestResult> {
    const recommendations: RegressionTestRecommendation[] = [];

    // Obter regressões recorrentes
    const recurringRegressions = await regressionMemoryEngine.getRecurringRegressions();
    
    // Obter regressões críticas
    const criticalRegressions = await regressionMemoryEngine.getCriticalRegressions();

    // Combinar e remover duplicatas
    const uniqueRegressions = new Map<string, RegressionEntry>();
    
    for (const regression of [...recurringRegressions, ...criticalRegressions]) {
      const key = `${regression.pattern}-${regression.module}`;
      if (!uniqueRegressions.has(key)) {
        uniqueRegressions.set(key, regression);
      }
    }

    // Gerar recomendações para cada regressão
    for (const regression of uniqueRegressions.values()) {
      const recommendation = this.generateRecommendation(regression);
      recommendations.push(recommendation);
    }

    // Ordenar por prioridade
    recommendations.sort((a, b) => {
      const priorityOrder = { critical: 0, high: 1, medium: 2, low: 3 };
      return priorityOrder[a.priority] - priorityOrder[b.priority];
    });

    // Calcular estatísticas
    const totalRecommendations = recommendations.length;
    const criticalRecommendations = recommendations.filter(r => r.priority === 'critical').length;
    
    const byModule: Record<string, number> = {};
    for (const rec of recommendations) {
      byModule[rec.regression.module] = (byModule[rec.regression.module] || 0) + 1;
    }

    const result: RegressionTestResult = {
      recommendations,
      totalRecommendations,
      criticalRecommendations,
      byModule,
      calculatedAt: new Date().toISOString()
    };

    // Salvar snapshot
    await storageManager.saveSnapshot('regression-test-recommendations', result);

    // Emitir evento
    eventBus.emit({
      type: 'analytics' as any,
      metric: 'regression_test_recommendations',
      value: totalRecommendations,
      severity: criticalRecommendations > 0 ? 'warn' as any : 'info' as any,
      module: Module.SYSTEM,
      source: 'system' as any,
      message: `${totalRecommendations} recomendação(ões) de teste de regressão`,
      id: '',
      correlationId: '',
      timestamp: new Date().toISOString()
    } as any);

    return result;
  }

  /**
   * Gerar recomendação para uma regressão específica
   */
  private generateRecommendation(regression: RegressionEntry): RegressionTestRecommendation {
    const testType = this.determineTestType(regression);
    const suggestedTest = this.generateTestName(regression);
    const priority = this.determinePriority(regression);
    const command = this.generateTestCommand(regression, testType);
    const reason = this.generateReason(regression);

    return {
      id: crypto.randomUUID(),
      regression,
      suggestedTest,
      testType,
      priority,
      reason,
      estimatedTime: '30-60 min',
      command
    };
  }

  /**
   * Determinar tipo de teste
   */
  private determineTestType(regression: RegressionEntry): 'unit' | 'integration' | 'e2e' | 'contract' | 'security' {
    const module = regression.module;
    const pattern = regression.pattern.toLowerCase();

    // Módulos críticos requerem testes mais abrangentes
    if (module === Module.FISCAL || module === Module.FINANCEIRO) {
      return 'contract';
    }
    if (module === Module.MULTI_TENANT || module === Module.RBAC) {
      return 'security';
    }
    if (module === Module.PDV) {
      return 'e2e';
    }
    if (module === Module.MIGRACAO) {
      return 'integration';
    }

    // Baseado no padrão
    if (pattern.includes('payment') || pattern.includes('asaas')) {
      return 'integration';
    }
    if (pattern.includes('permission') || pattern.includes('rbac')) {
      return 'security';
    }
    if (pattern.includes('fiscal') || pattern.includes('nfc')) {
      return 'contract';
    }

    return 'integration';
  }

  /**
   * Gerar nome do teste
   */
  private generateTestName(regression: RegressionEntry): string {
    const pattern = regression.pattern.toLowerCase();
    const module = regression.module;
    const sanitizedPattern = pattern
      .replace(/[^a-z0-9]/g, '_')
      .substring(0, 50);
    
    return `${module}_${sanitizedPattern}_regression.spec.ts`;
  }

  /**
   * Determinar prioridade
   */
  private determinePriority(regression: RegressionEntry): 'critical' | 'high' | 'medium' | 'low' {
    // Regressões críticas ou recorrentes têm prioridade alta
    if (regression.severity === 'critical' || regression.occurrences >= 5) {
      return 'critical';
    }
    if (regression.severity === 'high' || regression.occurrences >= 3) {
      return 'high';
    }
    if (regression.occurrences >= 2) {
      return 'medium';
    }
    return 'low';
  }

  /**
   * Gerar comando de teste
   */
  private generateTestCommand(regression: RegressionEntry, testType: string): string {
    const testName = this.generateTestName(regression);
    
    switch (testType) {
      case 'unit':
        return `npm test -- ${testName}`;
      case 'integration':
        return `npm run test:integration -- ${testName}`;
      case 'e2e':
        return `npm run test:e2e -- ${testName}`;
      case 'contract':
        return `npm run test:contract -- ${testName}`;
      case 'security':
        return `npm run test:security -- ${testName}`;
      default:
        return `npm test -- ${testName}`;
    }
  }

  /**
   * Gerar razão
   */
  private generateReason(regression: RegressionEntry): string {
    const parts = [];
    
    parts.push(`Essa regressão já aconteceu ${regression.occurrences} vez(es)`);
    
    if (regression.rootCause) {
      parts.push(`Root cause: ${regression.rootCause}`);
    }
    
    if (regression.solution) {
      parts.push(`Solução conhecida: ${regression.solution}`);
    }
    
    if (regression.resolutionTime) {
      parts.push(`Tempo de resolução: ${regression.resolutionTime}h`);
    }

    return parts.join('. ');
  }

  /**
   * Gerar relatório de recomendações
   */
  async generateReport(): Promise<string> {
    const result = await this.generate();
    
    const report = `# Regression Test Recommendation Report

**Total de Recomendações:** ${result.totalRecommendations}
**Recomendações Críticas:** ${result.criticalRecommendations}
**Calculado em:** ${result.calculatedAt}

## Recomendações por Módulo

${Object.entries(result.byModule).map(([module, count]) => 
  `- **${module}**: ${count} recomendação(ões)`
).join('\n')}

## Recomendações Detalhadas

${result.recommendations.map(r => `
### ${r.suggestedTest} (${r.testType})

- **Padrão de Regressão:** ${r.regression.pattern}
- **Módulo:** ${r.regression.module}
- **Ocorrências:** ${r.regression.occurrences}
- **Severidade:** ${r.regression.severity}
- **Prioridade:** ${r.priority}
- **Razão:** ${r.reason}
- **Comando:** ${r.command}
- **Tempo Estimado:** ${r.estimatedTime}
${r.regression.solution ? `- **Solução Conhecida:** ${r.regression.solution}` : ''}
${r.regression.commit ? `- **Commit Relacionado:** ${r.regression.commit}` : ''}
`).join('\n')}

## Resumo

${result.criticalRecommendations} recomendação(ões) crítica(s)
${result.recommendations.filter(r => r.priority === 'high').length} recomendação(ões) alta(s)
${result.recommendations.filter(r => r.priority === 'medium').length} recomendação(ões) média(s)

## Ações Recomendadas

${result.criticalRecommendations > 0 ? '🚨 Priorizar testes para regressões críticas.' : ''}
${result.totalRecommendations > 0 ? '⚠️ Implementar testes de regressão para padrões recorrentes.' : ''}
${result.totalRecommendations === 0 ? '✅ Nenhuma regressão recorrente detectada.' : ''}
`;

    await storageManager.saveReport('regression-test-recommendations', report);
    return report;
  }
}

// Singleton export
export const regressionTestRecommendationEngine = RegressionTestRecommendationEngine.getInstance();

// CLI interface
async function main() {
  const args = process.argv.slice(2);
  const command = args[0];

  if (!command) {
    console.error('Usage: tsx regression-test-recommendation.ts <command>');
    console.error('Commands: generate, report');
    process.exit(1);
  }

  switch (command) {
    case 'generate': {
      const result = await regressionTestRecommendationEngine.generate();
      console.log(JSON.stringify(result, null, 2));
      break;
    }
    case 'report': {
      const report = await regressionTestRecommendationEngine.generateReport();
      console.log(report);
      break;
    }
    default:
      console.error('Unknown command:', command);
      console.error('Commands: generate, report');
      process.exit(1);
  }
}

// Executar se chamado diretamente
if (require.main === module) {
  main();
}
