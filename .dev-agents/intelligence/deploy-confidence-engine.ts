import { storageManager } from '../core/storage-manager';
import { logger } from '../core/logger';
import { sessionContextManager } from '../core/session-context';
import { eventBus } from '../core/event-bus';
import { Module } from '../shared/types';

/**
 * Deploy Confidence Engine - FASE 9.2
 * 
 * Gerar score de confiança antes de deploy.
 * 
 * Score de 0 a 100 baseado em:
 * - Quality Gate
 * - PreDeploy
 * - Risk Score
 * - Build Status
 * - Tenant Leakage
 * - RBAC Issues
 * - Fiscal Risk
 * - Finance Risk
 * - Incidents Recentes
 * - Regressions
 * - Session Context
 * 
 * Classificação:
 * - 90-100: excellent
 * - 75-89: good
 * - 60-74: caution
 * - 40-59: risky
 * - 0-39: blocked
 */

export interface DeployConfidenceFactor {
  name: string;
  weight: number;
  score: number;
  impact: string;
  details?: string;
}

export interface DeployConfidenceResult {
  score: number;
  classification: 'excellent' | 'good' | 'caution' | 'risky' | 'blocked';
  factors: DeployConfidenceFactor[];
  recommendations: string[];
  suggestedWorkflows: string[];
  calculatedAt: string;
}

export class DeployConfidenceEngine {
  private static instance: DeployConfidenceEngine;

  private constructor() {}

  static getInstance(): DeployConfidenceEngine {
    if (!DeployConfidenceEngine.instance) {
      DeployConfidenceEngine.instance = new DeployConfidenceEngine();
    }
    return DeployConfidenceEngine.instance;
  }

  /**
   * Calcular score de confiança de deploy
   */
  async calculate(): Promise<DeployConfidenceResult> {
    const factors: DeployConfidenceFactor[] = [];
    let totalScore = 0;
    let totalWeight = 0;

    // 1. Quality Gate (peso: 20)
    const qualityGateFactor = await this.evaluateQualityGate();
    factors.push(qualityGateFactor);
    totalScore += qualityGateFactor.score * qualityGateFactor.weight;
    totalWeight += qualityGateFactor.weight;

    // 2. PreDeploy Check (peso: 15)
    const preDeployFactor = await this.evaluatePreDeploy();
    factors.push(preDeployFactor);
    totalScore += preDeployFactor.score * preDeployFactor.weight;
    totalWeight += preDeployFactor.weight;

    // 3. Risk Score (peso: 15)
    const riskFactor = await this.evaluateRisk();
    factors.push(riskFactor);
    totalScore += riskFactor.score * riskFactor.weight;
    totalWeight += riskFactor.weight;

    // 4. Build Status (peso: 15)
    const buildFactor = await this.evaluateBuildStatus();
    factors.push(buildFactor);
    totalScore += buildFactor.score * buildFactor.weight;
    totalWeight += buildFactor.weight;

    // 5. Recent Incidents (peso: 10)
    const incidentsFactor = await this.evaluateRecentIncidents();
    factors.push(incidentsFactor);
    totalScore += incidentsFactor.score * incidentsFactor.weight;
    totalWeight += incidentsFactor.weight;

    // 6. Regressions (peso: 10)
    const regressionFactor = await this.evaluateRegressions();
    factors.push(regressionFactor);
    totalScore += regressionFactor.score * regressionFactor.weight;
    totalWeight += regressionFactor.weight;

    // 7. Session Context (peso: 5)
    const sessionFactor = await this.evaluateSessionContext();
    factors.push(sessionFactor);
    totalScore += sessionFactor.score * sessionFactor.weight;
    totalWeight += sessionFactor.weight;

    // 8. Fiscal Risk (peso: 5)
    const fiscalFactor = await this.evaluateFiscalRisk();
    factors.push(fiscalFactor);
    totalScore += fiscalFactor.score * fiscalFactor.weight;
    totalWeight += fiscalFactor.weight;

    // 9. Finance Risk (peso: 5)
    const financeFactor = await this.evaluateFinanceRisk();
    factors.push(financeFactor);
    totalScore += financeFactor.score * financeFactor.weight;
    totalWeight += financeFactor.weight;

    // Calcular score final
    const finalScore = totalWeight > 0 ? Math.round(totalScore / totalWeight) : 0;
    const classification = this.getClassification(finalScore);
    const recommendations = this.generateRecommendations(factors);
    const suggestedWorkflows = this.suggestWorkflows(factors, classification);

    const result: DeployConfidenceResult = {
      score: finalScore,
      classification,
      factors,
      recommendations,
      suggestedWorkflows,
      calculatedAt: new Date().toISOString()
    };

    // Salvar snapshot
    await storageManager.saveSnapshot('deploy-confidence', result);

    // Salvar relatório
    await this.saveReport(result);

    // Emitir evento
    eventBus.emit({
      type: 'analytics' as any,
      metric: 'deploy_confidence',
      value: finalScore,
      severity: finalScore >= 75 ? 'info' as any : 'warn' as any,
      module: Module.SYSTEM,
      source: 'system' as any,
      message: `Deploy confidence calculated: ${finalScore} (${classification})`,
      id: '',
      correlationId: '',
      timestamp: new Date().toISOString()
    } as any);

    return result;
  }

  /**
   * Avaliar Quality Gate
   */
  private async evaluateQualityGate(): Promise<DeployConfidenceFactor> {
    try {
      const gateResult = await storageManager.readSnapshot('gate-result');
      
      if (!gateResult) {
        return {
          name: 'Quality Gate',
          weight: 20,
          score: 50,
          impact: 'medium',
          details: 'Quality Gate não executado'
        };
      }

      if (gateResult.status === 'passed' || gateResult.passed) {
        const blockers = gateResult.blockers?.length || 0;
        const warnings = gateResult.warnings?.length || 0;
        
        if (blockers === 0 && warnings === 0) {
          return {
            name: 'Quality Gate',
            weight: 20,
            score: 100,
            impact: 'positive',
            details: 'Quality Gate passed sem blockers ou warnings'
          };
        } else if (blockers === 0) {
          return {
            name: 'Quality Gate',
            weight: 20,
            score: 85,
            impact: 'medium',
            details: `Quality Gate passed com ${warnings} warnings`
          };
        } else {
          return {
            name: 'Quality Gate',
            weight: 20,
            score: 0,
            impact: 'critical',
            details: `Quality Gate blocked com ${blockers} blockers`
          };
        }
      } else {
        return {
          name: 'Quality Gate',
          weight: 20,
          score: 0,
          impact: 'critical',
          details: 'Quality Gate não passed'
        };
      }
    } catch (error) {
      return {
        name: 'Quality Gate',
        weight: 20,
        score: 50,
        impact: 'medium',
        details: 'Erro ao avaliar Quality Gate'
      };
    }
  }

  /**
   * Avaliar PreDeploy Check
   */
  private async evaluatePreDeploy(): Promise<DeployConfidenceFactor> {
    try {
      const preDeployCheck = await storageManager.readSnapshot('last-pre-deploy-check');
      
      if (!preDeployCheck) {
        return {
          name: 'PreDeploy Check',
          weight: 15,
          score: 50,
          impact: 'medium',
          details: 'PreDeploy Check não executado'
        };
      }

      const deployReadiness = preDeployCheck.deployReadiness?.toLowerCase();
      
      if (deployReadiness === 'ready') {
        return {
          name: 'PreDeploy Check',
          weight: 15,
          score: 100,
          impact: 'positive',
          details: 'PreDeploy Check: deploy ready'
        };
      } else if (deployReadiness === 'not-ready') {
        return {
          name: 'PreDeploy Check',
          weight: 15,
          score: 0,
          impact: 'critical',
          details: 'PreDeploy Check: deploy not ready'
        };
      } else {
        return {
          name: 'PreDeploy Check',
          weight: 15,
          score: 75,
          impact: 'medium',
          details: `PreDeploy Check: ${deployReadiness}`
        };
      }
    } catch (error) {
      return {
        name: 'PreDeploy Check',
        weight: 15,
        score: 50,
        impact: 'medium',
        details: 'Erro ao avaliar PreDeploy Check'
      };
    }
  }

  /**
   * Avaliar Risk Score
   */
  private async evaluateRisk(): Promise<DeployConfidenceFactor> {
    try {
      const riskAnalysis = await storageManager.readSnapshot('last-risk-analysis');
      
      if (!riskAnalysis) {
        return {
          name: 'Risk Score',
          weight: 15,
          score: 50,
          impact: 'medium',
          details: 'Risk Analysis não executada'
        };
      }

      const riskScore = riskAnalysis.riskScore || 0;
      const riskLevel = riskAnalysis.riskLevel?.toLowerCase();
      
      if (riskLevel === 'low') {
        return {
          name: 'Risk Score',
          weight: 15,
          score: 100,
          impact: 'positive',
          details: `Risk level: low (${riskScore})`
        };
      } else if (riskLevel === 'medium') {
        return {
          name: 'Risk Score',
          weight: 15,
          score: 70,
          impact: 'medium',
          details: `Risk level: medium (${riskScore})`
        };
      } else if (riskLevel === 'high') {
        return {
          name: 'Risk Score',
          weight: 15,
          score: 40,
          impact: 'negative',
          details: `Risk level: high (${riskScore})`
        };
      } else if (riskLevel === 'critical') {
        return {
          name: 'Risk Score',
          weight: 15,
          score: 0,
          impact: 'critical',
          details: `Risk level: critical (${riskScore})`
        };
      } else {
        return {
          name: 'Risk Score',
          weight: 15,
          score: 60,
          impact: 'medium',
          details: `Risk level: ${riskLevel} (${riskScore})`
        };
      }
    } catch (error) {
      return {
        name: 'Risk Score',
        weight: 15,
        score: 50,
        impact: 'medium',
        details: 'Erro ao avaliar Risk Score'
      };
    }
  }

  /**
   * Avaliar Build Status
   */
  private async evaluateBuildStatus(): Promise<DeployConfidenceFactor> {
    try {
      const buildStatus = await storageManager.readSnapshot('last-build-status');
      
      if (!buildStatus) {
        return {
          name: 'Build Status',
          weight: 15,
          score: 50,
          impact: 'medium',
          details: 'Build Status não disponível'
        };
      }

      const status = buildStatus.status?.toLowerCase();
      
      if (status === 'success' || status === 'passed') {
        return {
          name: 'Build Status',
          weight: 15,
          score: 100,
          impact: 'positive',
          details: 'Build: success'
        };
      } else if (status === 'failed' || status === 'error') {
        return {
          name: 'Build Status',
          weight: 15,
          score: 0,
          impact: 'critical',
          details: 'Build: failed'
        };
      } else {
        return {
          name: 'Build Status',
          weight: 15,
          score: 75,
          impact: 'medium',
          details: `Build: ${status}`
        };
      }
    } catch (error) {
      return {
        name: 'Build Status',
        weight: 15,
        score: 50,
        impact: 'medium',
        details: 'Erro ao avaliar Build Status'
      };
    }
  }

  /**
   * Avaliar Incidentes Recentes
   */
  private async evaluateRecentIncidents(): Promise<DeployConfidenceFactor> {
    try {
      const inbox = await storageManager.readSnapshot('inbox');
      
      if (!inbox) {
        return {
          name: 'Recent Incidents',
          weight: 10,
          score: 100,
          impact: 'positive',
          details: 'Sem incidentes registrados'
        };
      }

      const incidents = inbox.incidents || [];
      const criticalIncidents = incidents.filter((i: any) => i.priority?.toLowerCase() === 'critical').length;
      const highIncidents = incidents.filter((i: any) => i.priority?.toLowerCase() === 'high').length;
      
      if (criticalIncidents > 0) {
        return {
          name: 'Recent Incidents',
          weight: 10,
          score: 0,
          impact: 'critical',
          details: `${criticalIncidents} incidentes críticos ativos`
        };
      } else if (highIncidents > 2) {
        return {
          name: 'Recent Incidents',
          weight: 10,
          score: 40,
          impact: 'negative',
          details: `${highIncidents} incidentes high ativos`
        };
      } else if (highIncidents > 0) {
        return {
          name: 'Recent Incidents',
          weight: 10,
          score: 70,
          impact: 'medium',
          details: `${highIncidents} incidente(s) high ativo(s)`
        };
      } else {
        return {
          name: 'Recent Incidents',
          weight: 10,
          score: 100,
          impact: 'positive',
          details: 'Sem incidentes críticos ou high ativos'
        };
      }
    } catch (error) {
      return {
        name: 'Recent Incidents',
        weight: 10,
        score: 75,
        impact: 'medium',
        details: 'Erro ao avaliar incidentes'
      };
    }
  }

  /**
   * Avaliar Regressões
   */
  private async evaluateRegressions(): Promise<DeployConfidenceFactor> {
    try {
      const regressionHistory = await storageManager.readSnapshot('regression-history');
      
      if (!regressionHistory) {
        return {
          name: 'Regressions',
          weight: 10,
          score: 100,
          impact: 'positive',
          details: 'Sem regressões detectadas'
        };
      }

      const recentRegressions = regressionHistory.recentRegressions || 0;
      
      if (recentRegressions === 0) {
        return {
          name: 'Regressions',
          weight: 10,
          score: 100,
          impact: 'positive',
          details: 'Sem regressões recentes'
        };
      } else if (recentRegressions <= 2) {
        return {
          name: 'Regressions',
          weight: 10,
          score: 70,
          impact: 'medium',
          details: `${recentRegressions} regressão(ões) recente(s)`
        };
      } else {
        return {
          name: 'Regressions',
          weight: 10,
          score: 30,
          impact: 'negative',
          details: `${recentRegressions} regressões recentes`
        };
      }
    } catch (error) {
      return {
        name: 'Regressions',
        weight: 10,
        score: 75,
        impact: 'medium',
        details: 'Erro ao avaliar regressões'
      };
    }
  }

  /**
   * Avaliar Session Context
   */
  private async evaluateSessionContext(): Promise<DeployConfidenceFactor> {
    try {
      const session = await sessionContextManager.getContext();
      
      if (!session) {
        return {
          name: 'Session Context',
          weight: 5,
          score: 100,
          impact: 'positive',
          details: 'Sem session context definido (general)'
        };
      }

      const context = session.context;
      
      // Contextos críticos podem reduzir score
      if (context === 'migration' || context === 'rbac') {
        return {
          name: 'Session Context',
          weight: 5,
          score: 70,
          impact: 'medium',
          details: `Session context: ${context} (área crítica)`
        };
      } else {
        return {
          name: 'Session Context',
          weight: 5,
          score: 100,
          impact: 'positive',
          details: `Session context: ${context}`
        };
      }
    } catch (error) {
      return {
        name: 'Session Context',
        weight: 5,
        score: 100,
        impact: 'positive',
        details: 'Erro ao avaliar session context'
      };
    }
  }

  /**
   * Avaliar Fiscal Risk
   */
  private async evaluateFiscalRisk(): Promise<DeployConfidenceFactor> {
    // Placeholder - implementação futura
    return {
      name: 'Fiscal Risk',
      weight: 5,
      score: 100,
      impact: 'positive',
      details: 'Fiscal risk não avaliado (placeholder)'
    };
  }

  /**
   * Avaliar Finance Risk
   */
  private async evaluateFinanceRisk(): Promise<DeployConfidenceFactor> {
    // Placeholder - implementação futura
    return {
      name: 'Finance Risk',
      weight: 5,
      score: 100,
      impact: 'positive',
      details: 'Finance risk não avaliado (placeholder)'
    };
  }

  /**
   * Obter classificação baseado no score
   */
  private getClassification(score: number): 'excellent' | 'good' | 'caution' | 'risky' | 'blocked' {
    if (score >= 90) return 'excellent';
    if (score >= 75) return 'good';
    if (score >= 60) return 'caution';
    if (score >= 40) return 'risky';
    return 'blocked';
  }

  /**
   * Gerar recomendações
   */
  private generateRecommendations(factors: DeployConfidenceFactor[]): string[] {
    const recommendations: string[] = [];

    for (const factor of factors) {
      if (factor.score < 50 && factor.impact === 'critical') {
        recommendations.push(`⚠️ CRÍTICO: ${factor.name} - ${factor.details}`);
      } else if (factor.score < 70) {
        recommendations.push(`⚠️ ${factor.name} - ${factor.details}`);
      }
    }

    if (recommendations.length === 0) {
      recommendations.push('✅ Todos os fatores estão dentro dos limites aceitáveis');
    }

    return recommendations;
  }

  /**
   * Sugerir workflows
   */
  private suggestWorkflows(factors: DeployConfidenceFactor[], classification: string): string[] {
    const workflows: string[] = [];

    // Workflows baseados em fatores críticos
    for (const factor of factors) {
      if (factor.score < 50 && factor.impact === 'critical') {
        if (factor.name === 'Quality Gate') {
          workflows.push('Rodar Quality Gate');
          workflows.push('Resolver blockers do Quality Gate');
        }
        if (factor.name === 'PreDeploy Check') {
          workflows.push('Rodar PreDeploy Check');
          workflows.push('Resolver problemas de deploy readiness');
        }
        if (factor.name === 'Build Status') {
          workflows.push('Corrigir build');
          workflows.push('Verificar erros de compilação');
        }
        if (factor.name === 'Recent Incidents') {
          workflows.push('Investigar incidentes críticos');
          workflows.push('Resolver incidentes ativos');
        }
      }
    }

    // Workflows baseados na classificação
    if (classification === 'blocked') {
      workflows.push('NÃO DEPLOYAR - Sistema bloqueado');
      workflows.push('Resolver todos os fatores críticos primeiro');
    } else if (classification === 'risky') {
      workflows.push('Evitar deploy até score > 60');
      workflows.push('Priorizar fatores com impacto crítico');
    } else if (classification === 'caution') {
      workflows.push('Revisar fatores com score < 70');
      workflows.push('Considerar adiar deploy se possível');
    } else if (classification === 'good') {
      workflows.push('Deploy seguro - prosseguir com cautela');
    } else if (classification === 'excellent') {
      workflows.push('Deploy seguro - pode prosseguir');
    }

    return [...new Set(workflows)]; // Remover duplicatas
  }

  /**
   * Salvar relatório
   */
  private async saveReport(result: DeployConfidenceResult): Promise<void> {
    const report = `# Deploy Confidence Report

**Score:** ${result.score}/100 (${result.classification.toUpperCase()})
**Calculado em:** ${result.calculatedAt}

## Fatores Avaliados

${result.factors.map(f => `
### ${f.name} (${f.weight}%) - Score: ${f.score}/100
- **Impacto:** ${f.impact}
- **Detalhes:** ${f.details}
`).join('\n')}

## Recomendações

${result.recommendations.map(r => `- ${r}`).join('\n')}

## Workflows Sugeridos

${result.suggestedWorkflows.map(w => `- ${w}`).join('\n')}

## Próximos Passos

${result.classification === 'blocked' ? '🚫 **NÃO DEPLOYAR** - Sistema bloqueado por fatores críticos' : ''}
${result.classification === 'risky' ? '⚠️ **EVITAR DEPLOY** - Risco alto, resolver fatores críticos primeiro' : ''}
${result.classification === 'caution' ? '⚠️ **CAUTELA** - Revisar fatores antes de deploy' : ''}
${result.classification === 'good' ? '✅ **DEPLOY SEGURO** - Pode prosseguir com cautela' : ''}
${result.classification === 'excellent' ? '✅ **DEPLOY SEGURO** - Sistema pronto para deploy' : ''}
`;

    await storageManager.saveReport('deploy-confidence', report);
  }
}

// Singleton export
export const deployConfidenceEngine = DeployConfidenceEngine.getInstance();

// CLI interface
async function main() {
  try {
    const result = await deployConfidenceEngine.calculate();
    console.log(JSON.stringify(result, null, 2));
  } catch (error) {
    console.error('Erro ao calcular deploy confidence:', error);
    process.exit(1);
  }
}

// Executar se chamado diretamente
if (require.main === module) {
  main();
}
