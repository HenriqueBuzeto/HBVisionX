import { storageManager } from '../core/storage-manager';
import { logger } from '../core/logger';
import { sessionContextManager } from '../core/session-context';
import { eventBus } from '../core/event-bus';
import { Module } from '../shared/types';
import { deployConfidenceEngine } from './deploy-confidence-engine';

/**
 * Smart Recommendations - FASE 9.3
 * 
 * Recomendar uma sequência clara de ações.
 * 
 * Deve considerar:
 * - Session context
 * - Quality gate
 * - Deploy confidence
 * - Incidents
 * - Risk score
 * - Git risk
 * - Module health
 * - Memory recorrente
 */

export interface Recommendation {
  id: string;
  priority: 'critical' | 'high' | 'medium' | 'low';
  action: string;
  command?: string;
  reason: string;
  estimatedTime?: string;
}

export interface SmartRecommendationsResult {
  sessionContext: string;
  recommendations: Recommendation[];
  summary: string;
  suggestedSequence: string[];
  calculatedAt: string;
}

export class SmartRecommendationsEngine {
  private static instance: SmartRecommendationsEngine;

  private constructor() {}

  static getInstance(): SmartRecommendationsEngine {
    if (!SmartRecommendationsEngine.instance) {
      SmartRecommendationsEngine.instance = new SmartRecommendationsEngine();
    }
    return SmartRecommendationsEngine.instance;
  }

  /**
   * Gerar recomendações inteligentes
   */
  async generate(): Promise<SmartRecommendationsResult> {
    const session = await sessionContextManager.getContext();
    const sessionContext = session?.context || 'general';
    const recommendations: Recommendation[] = [];

    // 1. Avaliar Quality Gate
    await this.evaluateQualityGate(recommendations);

    // 2. Avaliar Deploy Confidence
    await this.evaluateDeployConfidence(recommendations);

    // 3. Avaliar Incidentes
    await this.evaluateIncidents(recommendations);

    // 4. Avaliar Risk Score
    await this.evaluateRiskScore(recommendations);

    // 5. Avaliar Session Context específico
    await this.evaluateSessionContext(sessionContext, recommendations);

    // 6. Avaliar Build Status
    await this.evaluateBuildStatus(recommendations);

    // Ordenar por prioridade
    recommendations.sort((a, b) => {
      const priorityOrder = { critical: 0, high: 1, medium: 2, low: 3 };
      return priorityOrder[a.priority] - priorityOrder[b.priority];
    });

    // Gerar resumo
    const summary = this.generateSummary(recommendations, sessionContext);

    // Gerar sequência sugerida
    const suggestedSequence = this.generateSequence(recommendations);

    const result: SmartRecommendationsResult = {
      sessionContext,
      recommendations,
      summary,
      suggestedSequence,
      calculatedAt: new Date().toISOString()
    };

    // Salvar snapshot
    await storageManager.saveSnapshot('smart-recommendations', result);

    // Salvar relatório
    await this.saveReport(result);

    // Emitir evento
    eventBus.emit({
      type: 'analytics' as any,
      metric: 'smart_recommendations_generated',
      value: recommendations.length,
      severity: 'info' as any,
      module: Module.SYSTEM,
      source: 'system' as any,
      message: `Smart recommendations generated: ${recommendations.length} actions`,
      id: '',
      correlationId: '',
      timestamp: new Date().toISOString()
    } as any);

    return result;
  }

  /**
   * Avaliar Quality Gate
   */
  private async evaluateQualityGate(recommendations: Recommendation[]): Promise<void> {
    try {
      const gateResult = await storageManager.readSnapshot('gate-result');
      
      if (!gateResult) {
        recommendations.push({
          id: 'quality-gate-not-run',
          priority: 'high',
          action: 'Rodar Quality Gate',
          command: 'npm run gate',
          reason: 'Quality Gate não foi executado',
          estimatedTime: '2-5 min'
        });
        return;
      }

      const blockers = gateResult.blockers?.length || 0;
      const warnings = gateResult.warnings?.length || 0;

      if (blockers > 0) {
        recommendations.push({
          id: 'quality-gate-blockers',
          priority: 'critical',
          action: `Resolver ${blockers} blocker(s) do Quality Gate`,
          reason: 'Quality Gate bloqueado por blockers',
          estimatedTime: '15-30 min'
        });
      }

      if (warnings > 3) {
        recommendations.push({
          id: 'quality-gate-warnings',
          priority: 'medium',
          action: `Revisar ${warnings} warning(s) do Quality Gate`,
          reason: 'Muitos warnings no Quality Gate',
          estimatedTime: '10-15 min'
        });
      }
    } catch (error) {
      logger.error(Module.SYSTEM, 'agent' as any, 'Erro ao avaliar Quality Gate');
    }
  }

  /**
   * Avaliar Deploy Confidence
   */
  private async evaluateDeployConfidence(recommendations: Recommendation[]): Promise<void> {
    try {
      const confidence = await deployConfidenceEngine.calculate();

      if (confidence.score < 40) {
        recommendations.push({
          id: 'deploy-confidence-blocked',
          priority: 'critical',
          action: 'Resolver fatores críticos de deploy confidence',
          command: 'npm run deploy:confidence',
          reason: `Deploy confidence muito baixo (${confidence.score}/100)`,
          estimatedTime: '30-60 min'
        });
      } else if (confidence.score < 60) {
        recommendations.push({
          id: 'deploy-confidence-risky',
          priority: 'high',
          action: 'Melhorar deploy confidence',
          command: 'npm run deploy:confidence',
          reason: `Deploy confidence em nível risky (${confidence.score}/100)`,
          estimatedTime: '20-40 min'
        });
      } else if (confidence.score < 75) {
        recommendations.push({
          id: 'deploy-confidence-caution',
          priority: 'medium',
          action: 'Revisar fatores de deploy confidence',
          command: 'npm run deploy:confidence',
          reason: `Deploy confidence em nível caution (${confidence.score}/100)`,
          estimatedTime: '10-15 min'
        });
      }
    } catch (error) {
      logger.error(Module.SYSTEM, 'agent' as any, 'Erro ao avaliar Deploy Confidence');
    }
  }

  /**
   * Avaliar Incidentes
   */
  private async evaluateIncidents(recommendations: Recommendation[]): Promise<void> {
    try {
      const inbox = await storageManager.readSnapshot('inbox');
      
      if (!inbox) return;

      const incidents = inbox.incidents || [];
      const criticalIncidents = incidents.filter((i: any) => i.priority?.toLowerCase() === 'critical');
      const highIncidents = incidents.filter((i: any) => i.priority?.toLowerCase() === 'high');

      if (criticalIncidents.length > 0) {
        recommendations.push({
          id: 'critical-incidents',
          priority: 'critical',
          action: `Resolver ${criticalIncidents.length} incidente(s) crítico(s)`,
          command: 'npm run inbox',
          reason: 'Incidentes críticos ativos',
          estimatedTime: '30-60 min'
        });
      }

      if (highIncidents.length > 2) {
        recommendations.push({
          id: 'high-incidents',
          priority: 'high',
          action: `Investigar ${highIncidents.length} incidente(s) high`,
          command: 'npm run inbox',
          reason: 'Muitos incidentes high ativos',
          estimatedTime: '20-40 min'
        });
      }
    } catch (error) {
      logger.error(Module.SYSTEM, 'agent' as any, 'Erro ao avaliar Incidentes');
    }
  }

  /**
   * Avaliar Risk Score
   */
  private async evaluateRiskScore(recommendations: Recommendation[]): Promise<void> {
    try {
      const riskAnalysis = await storageManager.readSnapshot('last-risk-analysis');
      
      if (!riskAnalysis) {
        recommendations.push({
          id: 'risk-analysis-not-run',
          priority: 'medium',
          action: 'Rodar análise de risco',
          command: 'npm run intel:risk',
          reason: 'Análise de risco não foi executada',
          estimatedTime: '5-10 min'
        });
        return;
      }

      const riskLevel = riskAnalysis.riskLevel?.toLowerCase();

      if (riskLevel === 'critical' || riskLevel === 'high') {
        recommendations.push({
          id: 'high-risk',
          priority: 'high',
          action: 'Investigar riscos críticos',
          command: 'npm run intel:risk',
          reason: `Risk level: ${riskLevel}`,
          estimatedTime: '15-30 min'
        });
      } else if (riskLevel === 'medium') {
        recommendations.push({
          id: 'medium-risk',
          priority: 'medium',
          action: 'Revisar riscos médios',
          command: 'npm run intel:risk',
          reason: 'Risk level: medium',
          estimatedTime: '10-15 min'
        });
      }
    } catch (error) {
      logger.error(Module.SYSTEM, 'agent' as any, 'Erro ao avaliar Risk Score');
    }
  }

  /**
   * Avaliar Session Context específico
   */
  private async evaluateSessionContext(sessionContext: string, recommendations: Recommendation[]): Promise<void> {
    switch (sessionContext) {
      case 'fiscal':
        recommendations.push({
          id: 'fiscal-check',
          priority: 'high',
          action: 'Rodar verificação fiscal',
          command: 'npm run health fiscal',
          reason: 'Session context: fiscal',
          estimatedTime: '5-10 min'
        });
        break;
      case 'financeiro':
        recommendations.push({
          id: 'finance-check',
          priority: 'high',
          action: 'Rodar verificação financeira',
          command: 'npm run health financeiro',
          reason: 'Session context: financeiro',
          estimatedTime: '5-10 min'
        });
        break;
      case 'pdv':
        recommendations.push({
          id: 'pdv-check',
          priority: 'high',
          action: 'Rodar verificação PDV',
          command: 'npm run health pdv',
          reason: 'Session context: pdv',
          estimatedTime: '5-10 min'
        });
        break;
      case 'migration':
        recommendations.push({
          id: 'migration-check',
          priority: 'critical',
          action: 'Validar segurança de migration',
          command: 'npm run health migration',
          reason: 'Session context: migration (área crítica)',
          estimatedTime: '15-30 min'
        });
        break;
      case 'rbac':
        recommendations.push({
          id: 'rbac-check',
          priority: 'critical',
          action: 'Rodar verificação RBAC',
          command: 'npm run health rbac',
          reason: 'Session context: rbac (área crítica)',
          estimatedTime: '15-30 min'
        });
        break;
    }
  }

  /**
   * Avaliar Build Status
   */
  private async evaluateBuildStatus(recommendations: Recommendation[]): Promise<void> {
    try {
      const buildStatus = await storageManager.readSnapshot('last-build-status');
      
      if (!buildStatus) return;

      const status = buildStatus.status?.toLowerCase();

      if (status === 'failed' || status === 'error') {
        recommendations.push({
          id: 'build-failed',
          priority: 'critical',
          action: 'Corrigir build',
          reason: 'Build falhou',
          estimatedTime: '15-30 min'
        });
      }
    } catch (error) {
      logger.error(Module.SYSTEM, 'agent' as any, 'Erro ao avaliar Build Status');
    }
  }

  /**
   * Gerar resumo
   */
  private generateSummary(recommendations: Recommendation[], sessionContext: string): string {
    const criticalCount = recommendations.filter(r => r.priority === 'critical').length;
    const highCount = recommendations.filter(r => r.priority === 'high').length;
    const mediumCount = recommendations.filter(r => r.priority === 'medium').length;
    const lowCount = recommendations.filter(r => r.priority === 'low').length;

    let summary = `Contexto atual: ${sessionContext}\n`;
    summary += `Total de recomendações: ${recommendations.length}\n`;
    summary += `Críticas: ${criticalCount}\n`;
    summary += `Altas: ${highCount}\n`;
    summary += `Médias: ${mediumCount}\n`;
    summary += `Baixas: ${lowCount}\n`;

    if (criticalCount > 0) {
      summary += `\n⚠️ ATENÇÃO: Existem ${criticalCount} recomendação(ões) crítica(s) que devem ser resolvidas imediatamente.`;
    } else if (highCount > 0) {
      summary += `\n⚠️ Existem ${highCount} recomendação(ões) alta(s) que devem ser priorizadas.`;
    } else {
      summary += `\n✅ Nenhuma recomendação crítica ou alta.`;
    }

    return summary;
  }

  /**
   * Gerar sequência sugerida
   */
  private generateSequence(recommendations: Recommendation[]): string[] {
    const sequence: string[] = [];
    
    // Adicionar comandos das recomendações em ordem de prioridade
    for (const rec of recommendations) {
      if (rec.command) {
        sequence.push(rec.command);
      }
    }

    // Adicionar comandos padrão se não houver críticas
    const hasCritical = recommendations.some(r => r.priority === 'critical');
    if (!hasCritical) {
      if (!sequence.includes('npm run daily')) {
        sequence.push('npm run daily');
      }
      if (!sequence.includes('npm run deploy:confidence')) {
        sequence.push('npm run deploy:confidence');
      }
    }

    return [...new Set(sequence)]; // Remover duplicatas
  }

  /**
   * Salvar relatório
   */
  private async saveReport(result: SmartRecommendationsResult): Promise<void> {
    const report = `# Smart Recommendations Report

**Contexto:** ${result.sessionContext}
**Calculado em:** ${result.calculatedAt}

## Resumo

${result.summary}

## Recomendações

${result.recommendations.map((r, i) => `
### ${i + 1}. ${r.action} (${r.priority.toUpperCase()})

**Prioridade:** ${r.priority}
**Comando:** ${r.command || 'N/A'}
**Motivo:** ${r.reason}
**Tempo estimado:** ${r.estimatedTime || 'N/A'}
`).join('\n')}

## Sequência Sugerida

${result.suggestedSequence.map((s, i) => `${i + 1}. ${s}`).join('\n')}

## Próximos Passos

1. Execute as recomendações críticas primeiro
2. Siga a sequência sugerida
3. Verifique o deploy confidence antes de deploy
4. Mantenha o session context atualizado
`;

    await storageManager.saveReport('smart-recommendations', report);
  }
}

// Singleton export
export const smartRecommendationsEngine = SmartRecommendationsEngine.getInstance();

// CLI interface
async function main() {
  try {
    const result = await smartRecommendationsEngine.generate();
    console.log(JSON.stringify(result, null, 2));
  } catch (error) {
    console.error('Erro ao gerar smart recommendations:', error);
    process.exit(1);
  }
}

// Executar se chamado diretamente
if (require.main === module) {
  main();
}
