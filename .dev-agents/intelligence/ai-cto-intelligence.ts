import { storageManager } from '../core/storage-manager';
import { logger } from '../core/logger';
import { sessionContextManager } from '../core/session-context';
import { eventBus } from '../core/event-bus';
import { Module } from '../shared/types';
import { deployConfidenceEngine } from './deploy-confidence-engine';
import { engineeringHealthScoreEngine } from './engineering-health-score';
import { smartRecommendationsEngine } from './smart-recommendations';

/**
 * AI CTO Intelligence - FASE 10.3
 * 
 * Hoje ele resume.
 * Depois: 👉 ele orienta.
 * 
 * Exemplo:
 * Prioridade máxima:
 * - resolver regressão fiscal
 * 
 * Evitar hoje:
 * - deploy financeiro
 * 
 * Recomendado:
 * - rodar fiscal-check
 * - revisar payment idempotency
 */

export interface PriorityAction {
  id: string;
  priority: 'critical' | 'high' | 'medium' | 'low';
  action: string;
  reason: string;
  estimatedImpact: string;
  command?: string;
}

export interface Avoidance {
  id: string;
  action: string;
  reason: string;
  risk: string;
}

export interface AICTOIntelligence {
  sessionContext: string;
  overallPriority: 'critical' | 'high' | 'medium' | 'low';
  priorityActions: PriorityAction[];
  avoidances: Avoidance[];
  recommendations: string[];
  engineeringHealth: number;
  deployConfidence: number;
  calculatedAt: string;
}

export class AICTOIntelligenceEngine {
  private static instance: AICTOIntelligenceEngine;

  private constructor() {}

  static getInstance(): AICTOIntelligenceEngine {
    if (!AICTOIntelligenceEngine.instance) {
      AICTOIntelligenceEngine.instance = new AICTOIntelligenceEngine();
    }
    return AICTOIntelligenceEngine.instance;
  }

  /**
   * Gerar inteligência orientativa do AI CTO
   */
  async generate(): Promise<AICTOIntelligence> {
    const session = await sessionContextManager.getContext();
    const sessionContext = session?.context || 'general';
    
    const priorityActions: PriorityAction[] = [];
    const avoidances: Avoidance[] = [];
    const recommendations: string[] = [];

    // Obter métricas
    const deployConfidence = await deployConfidenceEngine.calculate();
    const engineeringHealth = await engineeringHealthScoreEngine.calculate();
    const smartRecs = await smartRecommendationsEngine.generate();

    // Analisar prioridades baseado no contexto
    await this.analyzePriorities(sessionContext, priorityActions, avoidances, deployConfidence, engineeringHealth);

    // Gerar recomendações
    await this.generateRecommendations(sessionContext, recommendations, deployConfidence, engineeringHealth, smartRecs);

    // Determinar prioridade geral
    const overallPriority = this.determineOverallPriority(priorityActions, avoidances, deployConfidence, engineeringHealth);

    const result: AICTOIntelligence = {
      sessionContext,
      overallPriority,
      priorityActions,
      avoidances,
      recommendations,
      engineeringHealth: engineeringHealth.overallScore,
      deployConfidence: deployConfidence.score,
      calculatedAt: new Date().toISOString()
    };

    // Salvar snapshot
    await storageManager.saveSnapshot('ai-cto-intelligence', result);

    // Emitir evento
    eventBus.emit({
      type: 'analytics' as any,
      metric: 'ai_cto_intelligence',
      value: priorityActions.length,
      severity: overallPriority === 'critical' ? 'error' as any : overallPriority === 'high' ? 'warn' as any : 'info' as any,
      module: Module.SYSTEM,
      source: 'system' as any,
      message: `AI CTO Intelligence: ${priorityActions.length} priority actions`,
      id: '',
      correlationId: '',
      timestamp: new Date().toISOString()
    } as any);

    return result;
  }

  /**
   * Analisar prioridades baseado no contexto
   */
  private async analyzePriorities(
    sessionContext: string,
    priorityActions: PriorityAction[],
    avoidances: Avoidance[],
    deployConfidence: any,
    engineeringHealth: any
  ): Promise<void> {
    // Prioridades baseadas em Deploy Confidence
    if (deployConfidence.score < 40) {
      priorityActions.push({
        id: 'deploy-critical',
        priority: 'critical',
        action: 'Resolver fatores críticos de deploy confidence',
        reason: `Deploy confidence muito baixo (${deployConfidence.score}/100)`,
        estimatedImpact: 'Desbloquear deploy',
        command: 'npm run deploy:confidence'
      });
    } else if (deployConfidence.score < 60) {
      priorityActions.push({
        id: 'deploy-high',
        priority: 'high',
        action: 'Melhorar deploy confidence',
        reason: `Deploy confidence em nível risky (${deployConfidence.score}/100)`,
        estimatedImpact: 'Reduzir risco de deploy',
        command: 'npm run deploy:confidence'
      });
    }

    // Prioridades baseadas em Engineering Health
    if (engineeringHealth.overallScore < 50) {
      priorityActions.push({
        id: 'health-critical',
        priority: 'critical',
        action: 'Melhorar saúde geral da engenharia',
        reason: `Engineering Health muito baixo (${engineeringHealth.overallScore}/100)`,
        estimatedImpact: 'Estabilidade do sistema',
        command: 'npm run health:engineering'
      });
    }

    // Prioridades específicas por contexto
    switch (sessionContext) {
      case 'fiscal':
        await this.addFiscalPriorities(priorityActions, avoidances);
        break;
      case 'financeiro':
        await this.addFinanceiroPriorities(priorityActions, avoidances);
        break;
      case 'pdv':
        await this.addPdvPriorities(priorityActions, avoidances);
        break;
      case 'migration':
        await this.addMigrationPriorities(priorityActions, avoidances);
        break;
      case 'rbac':
        await this.addRbacPriorities(priorityActions, avoidances);
        break;
    }

    // Ordenar por prioridade
    priorityActions.sort((a, b) => {
      const priorityOrder = { critical: 0, high: 1, medium: 2, low: 3 };
      return priorityOrder[a.priority] - priorityOrder[b.priority];
    });
  }

  /**
   * Adicionar prioridades fiscais
   */
  private async addFiscalPriorities(priorityActions: PriorityAction[], avoidances: Avoidance[]): Promise<void> {
    // Verificar se há regressões fiscais
    const regressionMemory = await (await import('./regression-memory')).regressionMemoryEngine;
    const fiscalRegressions = await regressionMemory.getByModule(Module.FISCAL);

    if (fiscalRegressions.length > 0) {
      priorityActions.push({
        id: 'fiscal-regression',
        priority: 'critical',
        action: 'Resolver regressão fiscal',
        reason: `${fiscalRegressions.length} regressão(ões) fiscal(is) detectada(s)`,
        estimatedImpact: 'Compliance fiscal',
        command: 'npm run regression:check fiscal'
      });

      avoidances.push({
        id: 'avoid-fiscal-deploy',
        action: 'Deploy financeiro',
        reason: 'Regressão fiscal ativa',
        risk: 'Risco de compliance'
      });
    }
  }

  /**
   * Adicionar prioridades financeiras
   */
  private async addFinanceiroPriorities(priorityActions: PriorityAction[], avoidances: Avoidance[]): Promise<void> {
    priorityActions.push({
      id: 'finance-check',
      priority: 'high',
      action: 'Rodar verificação financeira',
      reason: 'Session context: financeiro',
      estimatedImpact: 'Estabilidade financeira',
      command: 'npm run health financeiro'
    });
  }

  /**
   * Adicionar prioridades PDV
   */
  private async addPdvPriorities(priorityActions: PriorityAction[], avoidances: Avoidance[]): Promise<void> {
    priorityActions.push({
      id: 'pdv-check',
      priority: 'high',
      action: 'Rodar verificação PDV',
      reason: 'Session context: pdv',
      estimatedImpact: 'Operação PDV',
      command: 'npm run health pdv'
    });
  }

  /**
   * Adicionar prioridades de migração
   */
  private async addMigrationPriorities(priorityActions: PriorityAction[], avoidances: Avoidance[]): Promise<void> {
    priorityActions.push({
      id: 'migration-safety',
      priority: 'critical',
      action: 'Validar segurança de migration',
      reason: 'Session context: migration (área crítica)',
      estimatedImpact: 'Integridade de dados',
      command: 'npm run health migration'
    });

    avoidances.push({
      id: 'avoid-production-migration',
      action: 'Migration em produção',
      reason: 'Contexto de migration ativo',
      risk: 'Risco de perda de dados'
    });
  }

  /**
   * Adicionar prioridades RBAC
   */
  private async addRbacPriorities(priorityActions: PriorityAction[], avoidances: Avoidance[]): Promise<void> {
    priorityActions.push({
      id: 'rbac-check',
      priority: 'critical',
      action: 'Rodar verificação RBAC',
      reason: 'Session context: rbac (área crítica)',
      estimatedImpact: 'Segurança do sistema',
      command: 'npm run health rbac'
    });

    avoidances.push({
      id: 'avoid-permission-change',
      action: 'Alteração de permissões',
      reason: 'Contexto RBAC ativo',
      risk: 'Risco de segurança'
    });
  }

  /**
   * Gerar recomendações
   */
  private async generateRecommendations(
    sessionContext: string,
    recommendations: string[],
    deployConfidence: any,
    engineeringHealth: any,
    smartRecs: any
  ): Promise<void> {
    // Adicionar recomendações do smart recommendations
    smartRecs.recommendations.slice(0, 3).forEach((rec: any) => {
      recommendations.push(rec);
    });

    // Recomendações baseadas no contexto
    switch (sessionContext) {
      case 'fiscal':
        recommendations.push('🔍 Focar em riscos fiscais primeiro');
        recommendations.push('📋 Validar numeração e séries');
        break;
      case 'financeiro':
        recommendations.push('💳 Validar integrações financeiras');
        recommendations.push('🔄 Verificar idempotency de pagamentos');
        break;
      case 'pdv':
        recommendations.push('🛒 Validar fluxo de vendas');
        recommendations.push('✅ Testar aprovação de desconto');
        break;
    }

    // Recomendações baseadas em scores
    if (deployConfidence.score < 60) {
      recommendations.push('⚠️ Evitar deploy até confidence > 60');
    }

    if (engineeringHealth.overallScore < 70) {
      recommendations.push('🏥 Priorizar saúde da engenharia');
    }
  }

  /**
   * Determinar prioridade geral
   */
  private determineOverallPriority(
    priorityActions: PriorityAction[],
    avoidances: Avoidance[],
    deployConfidence: any,
    engineeringHealth: any
  ): 'critical' | 'high' | 'medium' | 'low' {
    const criticalActions = priorityActions.filter(a => a.priority === 'critical').length;
    
    if (criticalActions > 0 || deployConfidence.score < 40 || engineeringHealth.overallScore < 40) {
      return 'critical';
    }

    if (deployConfidence.score < 60 || engineeringHealth.overallScore < 60) {
      return 'high';
    }

    if (deployConfidence.score < 75 || engineeringHealth.overallScore < 75) {
      return 'medium';
    }

    return 'low';
  }
}

// Singleton export
export const aiCtoIntelligenceEngine = AICTOIntelligenceEngine.getInstance();

// CLI interface
async function main() {
  try {
    const result = await aiCtoIntelligenceEngine.generate();
    console.log(JSON.stringify(result, null, 2));
  } catch (error) {
    console.error('Erro ao gerar AI CTO Intelligence:', error);
    process.exit(1);
  }
}

// Executar se chamado diretamente
if (require.main === module) {
  main();
}
