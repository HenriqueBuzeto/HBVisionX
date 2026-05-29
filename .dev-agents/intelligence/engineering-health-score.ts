import { storageManager } from '../core/storage-manager';
import { logger } from '../core/logger';
import { eventBus } from '../core/event-bus';
import { Module } from '../shared/types';
import { deployConfidenceEngine } from './deploy-confidence-engine';
import { regressionMemoryEngine } from './regression-memory';

/**
 * Engineering Health Score - FASE 10.2
 * 
 * KPI global de saúde da engenharia.
 * 
 * Engineering Health: 82%
 * 
 * Baseado em:
 * - MTTR (Mean Time To Recovery)
 * - Regressões
 * - Build Stability
 * - Deploy Confidence
 * - Incidentes
 * - Quality Gate
 */

export interface HealthFactor {
  name: string;
  weight: number;
  score: number;
  impact: string;
  details?: string;
}

export interface EngineeringHealthScore {
  overallScore: number;
  classification: 'excellent' | 'good' | 'fair' | 'poor' | 'critical';
  factors: HealthFactor[];
  trends: {
    direction: 'improving' | 'stable' | 'declining';
    change: number;
    period: string;
  };
  recommendations: string[];
  calculatedAt: string;
}

export class EngineeringHealthScoreEngine {
  private static instance: EngineeringHealthScoreEngine;

  private constructor() {}

  static getInstance(): EngineeringHealthScoreEngine {
    if (!EngineeringHealthScoreEngine.instance) {
      EngineeringHealthScoreEngine.instance = new EngineeringHealthScoreEngine();
    }
    return EngineeringHealthScoreEngine.instance;
  }

  /**
   * Calcular Engineering Health Score
   */
  async calculate(): Promise<EngineeringHealthScore> {
    const factors: HealthFactor[] = [];
    let totalScore = 0;
    let totalWeight = 0;

    // 1. Deploy Confidence (peso: 25%)
    const deployConfidenceFactor = await this.evaluateDeployConfidence();
    factors.push(deployConfidenceFactor);
    totalScore += deployConfidenceFactor.score * deployConfidenceFactor.weight;
    totalWeight += deployConfidenceFactor.weight;

    // 2. Build Stability (peso: 20%)
    const buildStabilityFactor = await this.evaluateBuildStability();
    factors.push(buildStabilityFactor);
    totalScore += buildStabilityFactor.score * buildStabilityFactor.weight;
    totalWeight += buildStabilityFactor.weight;

    // 3. Quality Gate (peso: 20%)
    const qualityGateFactor = await this.evaluateQualityGate();
    factors.push(qualityGateFactor);
    totalScore += qualityGateFactor.score * qualityGateFactor.weight;
    totalWeight += qualityGateFactor.weight;

    // 4. Incident Rate (peso: 15%)
    const incidentFactor = await this.evaluateIncidentRate();
    factors.push(incidentFactor);
    totalScore += incidentFactor.score * incidentFactor.weight;
    totalWeight += incidentFactor.weight;

    // 5. Regression Rate (peso: 10%)
    const regressionFactor = await this.evaluateRegressionRate();
    factors.push(regressionFactor);
    totalScore += regressionFactor.score * regressionFactor.weight;
    totalWeight += regressionFactor.weight;

    // 6. MTTR (peso: 10%)
    const mttrFactor = await this.evaluateMTTR();
    factors.push(mttrFactor);
    totalScore += mttrFactor.score * mttrFactor.weight;
    totalWeight += mttrFactor.weight;

    // Calcular score final
    const finalScore = totalWeight > 0 ? Math.round(totalScore / totalWeight) : 0;
    const classification = this.getClassification(finalScore);
    const recommendations = this.generateRecommendations(factors, classification);

    // Calcular tendência (placeholder - implementação futura com histórico)
    const trends = {
      direction: 'stable' as const,
      change: 0,
      period: '7 dias'
    };

    const result: EngineeringHealthScore = {
      overallScore: finalScore,
      classification,
      factors,
      trends,
      recommendations,
      calculatedAt: new Date().toISOString()
    };

    // Salvar snapshot
    await storageManager.saveSnapshot('engineering-health-score', result);

    // Salvar relatório
    await this.saveReport(result);

    // Emitir evento
    eventBus.emit({
      type: 'analytics' as any,
      metric: 'engineering_health_score',
      value: finalScore,
      severity: finalScore >= 70 ? 'info' as any : 'warn' as any,
      module: Module.SYSTEM,
      source: 'system' as any,
      message: `Engineering Health Score: ${finalScore} (${classification})`,
      id: '',
      correlationId: '',
      timestamp: new Date().toISOString()
    } as any);

    return result;
  }

  /**
   * Avaliar Deploy Confidence
   */
  private async evaluateDeployConfidence(): Promise<HealthFactor> {
    try {
      const confidence = await deployConfidenceEngine.calculate();
      
      return {
        name: 'Deploy Confidence',
        weight: 25,
        score: confidence.score,
        impact: confidence.score >= 75 ? 'positive' : confidence.score >= 60 ? 'medium' : 'negative',
        details: `Classificação: ${confidence.classification}`
      };
    } catch (error) {
      return {
        name: 'Deploy Confidence',
        weight: 25,
        score: 50,
        impact: 'medium',
        details: 'Erro ao avaliar'
      };
    }
  }

  /**
   * Avaliar Build Stability
   */
  private async evaluateBuildStability(): Promise<HealthFactor> {
    try {
      const buildStatus = await storageManager.readSnapshot('last-build-status');
      
      if (!buildStatus) {
        return {
          name: 'Build Stability',
          weight: 20,
          score: 75,
          impact: 'medium',
          details: 'Build status não disponível'
        };
      }

      const status = buildStatus.status?.toLowerCase();
      
      if (status === 'success' || status === 'passed') {
        return {
          name: 'Build Stability',
          weight: 20,
          score: 100,
          impact: 'positive',
          details: 'Build estável'
        };
      } else if (status === 'failed' || status === 'error') {
        return {
          name: 'Build Stability',
          weight: 20,
          score: 0,
          impact: 'critical',
          details: 'Build falhando'
        };
      } else {
        return {
          name: 'Build Stability',
          weight: 20,
          score: 50,
          impact: 'medium',
          details: `Status: ${status}`
        };
      }
    } catch (error) {
      return {
        name: 'Build Stability',
        weight: 20,
        score: 75,
        impact: 'medium',
        details: 'Erro ao avaliar'
      };
    }
  }

  /**
   * Avaliar Quality Gate
   */
  private async evaluateQualityGate(): Promise<HealthFactor> {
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

      const blockers = gateResult.blockers?.length || 0;
      const warnings = gateResult.warnings?.length || 0;

      if (blockers === 0 && warnings === 0) {
        return {
          name: 'Quality Gate',
          weight: 20,
          score: 100,
          impact: 'positive',
          details: 'Quality Gate passed limpo'
        };
      } else if (blockers === 0 && warnings <= 2) {
        return {
          name: 'Quality Gate',
          weight: 20,
          score: 85,
          impact: 'positive',
          details: `${warnings} warning(s)`
        };
      } else if (blockers === 0) {
        return {
          name: 'Quality Gate',
          weight: 20,
          score: 70,
          impact: 'medium',
          details: `${warnings} warning(s)`
        };
      } else {
        return {
          name: 'Quality Gate',
          weight: 20,
          score: 0,
          impact: 'critical',
          details: `${blockers} blocker(s)`
        };
      }
    } catch (error) {
      return {
        name: 'Quality Gate',
        weight: 20,
        score: 50,
        impact: 'medium',
        details: 'Erro ao avaliar'
      };
    }
  }

  /**
   * Avaliar Incident Rate
   */
  private async evaluateIncidentRate(): Promise<HealthFactor> {
    try {
      const inbox = await storageManager.readSnapshot('inbox');
      
      if (!inbox) {
        return {
          name: 'Incident Rate',
          weight: 15,
          score: 100,
          impact: 'positive',
          details: 'Sem incidentes registrados'
        };
      }

      const incidents = inbox.incidents || [];
      const criticalIncidents = incidents.filter((i: any) => i.priority?.toLowerCase() === 'critical').length;
      const highIncidents = incidents.filter((i: any) => i.priority?.toLowerCase() === 'high').length;
      
      if (criticalIncidents === 0 && highIncidents === 0) {
        return {
          name: 'Incident Rate',
          weight: 15,
          score: 100,
          impact: 'positive',
          details: 'Sem incidentes críticos ou high'
        };
      } else if (criticalIncidents === 0 && highIncidents <= 2) {
        return {
          name: 'Incident Rate',
          weight: 15,
          score: 80,
          impact: 'positive',
          details: `${highIncidents} incidente(s) high`
        };
      } else if (criticalIncidents === 0) {
        return {
          name: 'Incident Rate',
          weight: 15,
          score: 60,
          impact: 'medium',
          details: `${highIncidents} incidente(s) high`
        };
      } else {
        return {
          name: 'Incident Rate',
          weight: 15,
          score: 20,
          impact: 'critical',
          details: `${criticalIncidents} incidente(s) crítico(s)`
        };
      }
    } catch (error) {
      return {
        name: 'Incident Rate',
        weight: 15,
        score: 75,
        impact: 'medium',
        details: 'Erro ao avaliar'
      };
    }
  }

  /**
   * Avaliar Regression Rate
   */
  private async evaluateRegressionRate(): Promise<HealthFactor> {
    try {
      const memory = await regressionMemoryEngine.getMemory();
      const recurring = await regressionMemoryEngine.getRecurringRegressions();
      
      if (memory.totalRegressions === 0) {
        return {
          name: 'Regression Rate',
          weight: 10,
          score: 100,
          impact: 'positive',
          details: 'Sem regressões registradas'
        };
      }

      if (recurring.length === 0) {
        return {
          name: 'Regression Rate',
          weight: 10,
          score: 85,
          impact: 'positive',
          details: `${memory.totalRegressions} regressão(ões), nenhuma recorrente`
        };
      } else if (recurring.length <= 2) {
        return {
          name: 'Regression Rate',
          weight: 10,
          score: 60,
          impact: 'medium',
          details: `${recurring.length} regressão(ões) recorrente(s)`
        };
      } else {
        return {
          name: 'Regression Rate',
          weight: 10,
          score: 30,
          impact: 'negative',
          details: `${recurring.length} regressões recorrentes`
        };
      }
    } catch (error) {
      return {
        name: 'Regression Rate',
        weight: 10,
        score: 75,
        impact: 'medium',
        details: 'Erro ao avaliar'
      };
    }
  }

  /**
   * Avaliar MTTR (Mean Time To Recovery)
   */
  private async evaluateMTTR(): Promise<HealthFactor> {
    // Placeholder - implementação futura com histórico real
    return {
      name: 'MTTR',
      weight: 10,
      score: 75,
      impact: 'medium',
      details: 'MTTR não calculado (placeholder)'
    };
  }

  /**
   * Obter classificação
   */
  private getClassification(score: number): 'excellent' | 'good' | 'fair' | 'poor' | 'critical' {
    if (score >= 90) return 'excellent';
    if (score >= 75) return 'good';
    if (score >= 60) return 'fair';
    if (score >= 40) return 'poor';
    return 'critical';
  }

  /**
   * Gerar recomendações
   */
  private generateRecommendations(factors: HealthFactor[], classification: string): string[] {
    const recommendations: string[] = [];

    for (const factor of factors) {
      if (factor.score < 50 && factor.impact === 'critical') {
        recommendations.push(`🚨 CRÍTICO: ${factor.name} - ${factor.details}`);
      } else if (factor.score < 70) {
        recommendations.push(`⚠️ ${factor.name} - ${factor.details}`);
      }
    }

    if (classification === 'critical') {
      recommendations.push('🚨 Saúde da engenharia crítica - intervenção imediata necessária');
    } else if (classification === 'poor') {
      recommendations.push('⚠️ Saúde da engenharia pobre - priorizar melhorias');
    } else if (classification === 'fair') {
      recommendations.push('ℹ️ Saúde da engenharia razoável - continue melhorando');
    } else if (classification === 'good') {
      recommendations.push('✅ Saúde da engenharia boa - mantenha o ritmo');
    } else if (classification === 'excellent') {
      recommendations.push('🎉 Saúde da engenharia excelente - continue assim!');
    }

    return recommendations;
  }

  /**
   * Salvar relatório
   */
  private async saveReport(result: EngineeringHealthScore): Promise<void> {
    const report = `# Engineering Health Score Report

**Score Global:** ${result.overallScore}/100 (${result.classification.toUpperCase()})
**Calculado em:** ${result.calculatedAt}

## Fatores Avaliados

${result.factors.map(f => `
### ${f.name} (${f.weight}%) - Score: ${f.score}/100
- **Impacto:** ${f.impact}
- **Detalhes:** ${f.details}
`).join('\n')}

## Tendências

- **Direção:** ${result.trends.direction}
- **Mudança:** ${result.trends.change}%
- **Período:** ${result.trends.period}

## Recomendações

${result.recommendations.map(r => `- ${r}`).join('\n')}

## Classificação

${result.classification === 'excellent' ? '🎉 **Excelente** - Sistema saudável' : ''}
${result.classification === 'good' ? '✅ **Bom** - Sistema saudável' : ''}
${result.classification === 'fair' ? 'ℹ️ **Razoável** - Sistema precisa de atenção' : ''}
${result.classification === 'poor' ? '⚠️ **Pobre** - Sistema requer melhorias' : ''}
${result.classification === 'critical' ? '🚨 **Crítico** - Sistema requer intervenção imediata' : ''}
`;

    await storageManager.saveReport('engineering-health-score', report);
  }
}

// Singleton export
export const engineeringHealthScoreEngine = EngineeringHealthScoreEngine.getInstance();

// CLI interface
async function main() {
  try {
    const result = await engineeringHealthScoreEngine.calculate();
    console.log(JSON.stringify(result, null, 2));
  } catch (error) {
    console.error('Erro ao calcular Engineering Health Score:', error);
    process.exit(1);
  }
}

// Executar se chamado diretamente
if (require.main === module) {
  main();
}
