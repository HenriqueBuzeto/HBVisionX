import { storageManager } from '../core/storage-manager';
import { logger } from '../core/logger';
import { sessionContextManager } from '../core/session-context';
import { eventBus } from '../core/event-bus';
import { Module } from '../shared/types';
import { deployConfidenceEngine } from './deploy-confidence-engine';
import { engineeringHealthScoreEngine } from './engineering-health-score';
import { aiCtoIntelligenceEngine } from './ai-cto-intelligence';

/**
 * Workflow Intelligence - FASE 10.4
 * 
 * Hoje: workflow sugerido
 * Depois: 👉 sequência operacional inteligente.
 * 
 * Exemplo:
 * 1. Resolver blocker
 * 2. Rodar security-check
 * 3. Rodar deploy-confidence
 * 4. Validar quality gate
 * 5. Só então deploy
 */

export interface WorkflowStep {
  id: string;
  order: number;
  action: string;
  command?: string;
  reason: string;
  estimatedTime?: string;
  status: 'pending' | 'in_progress' | 'completed' | 'skipped';
  dependencies?: string[];
}

export interface OperationalWorkflow {
  id: string;
  name: string;
  sessionContext: string;
  steps: WorkflowStep[];
  overallStatus: 'pending' | 'in_progress' | 'completed' | 'blocked';
  estimatedTotalTime: string;
  createdAt: string;
  startedAt?: string;
  completedAt?: string;
}

export class WorkflowIntelligenceEngine {
  private static instance: WorkflowIntelligenceEngine;

  private constructor() {}

  static getInstance(): WorkflowIntelligenceEngine {
    if (!WorkflowIntelligenceEngine.instance) {
      WorkflowIntelligenceEngine.instance = new WorkflowIntelligenceEngine();
    }
    return WorkflowIntelligenceEngine.instance;
  }

  /**
   * Gerar workflow operacional inteligente
   */
  async generate(): Promise<OperationalWorkflow> {
    const session = await sessionContextManager.getContext();
    const sessionContext = session?.context || 'general';
    
    const steps: WorkflowStep[] = [];
    let order = 1;

    // Obter inteligência
    const aiCtoIntelligence = await aiCtoIntelligenceEngine.generate();
    const deployConfidence = await deployConfidenceEngine.calculate();
    const engineeringHealth = await engineeringHealthScoreEngine.calculate();

    // Passo 1: Resolver blockers críticos
    if (aiCtoIntelligence.priorityActions.some(a => a.priority === 'critical')) {
      steps.push({
        id: 'resolve-critical',
        order: order++,
        action: 'Resolver ações críticas',
        reason: 'Prioridade máxima: ações críticas bloqueiam progresso',
        estimatedTime: '30-60 min',
        status: 'pending',
        dependencies: []
      });
    }

    // Passo 2: Security check (se aplicável)
    if (sessionContext === 'rbac' || sessionContext === 'migration') {
      steps.push({
        id: 'security-check',
        order: order++,
        action: 'Rodar security check',
        command: 'npm run health rbac',
        reason: 'Área crítica: validação de segurança necessária',
        estimatedTime: '5-10 min',
        status: 'pending',
        dependencies: []
      });
    }

    // Passo 3: Deploy confidence
    steps.push({
      id: 'deploy-confidence',
      order: order++,
      action: 'Calcular Deploy Confidence',
      command: 'npm run deploy:confidence',
      reason: 'Validar prontidão para deploy',
      estimatedTime: '2-5 min',
      status: 'pending',
      dependencies: []
    });

    // Passo 4: Engineering health
    steps.push({
      id: 'engineering-health',
      order: order++,
      action: 'Calcular Engineering Health Score',
      command: 'npm run health:engineering',
      reason: 'Validar saúde geral da engenharia',
      estimatedTime: '2-5 min',
      status: 'pending',
      dependencies: []
    });

    // Passo 5: Quality gate
    steps.push({
      id: 'quality-gate',
      order: order++,
      action: 'Rodar Quality Gate',
      command: 'npm run gate',
      reason: 'Validar qualidade do código',
      estimatedTime: '5-10 min',
      status: 'pending',
      dependencies: ['deploy-confidence']
    });

    // Passo 6: Context-specific checks
    switch (sessionContext) {
      case 'fiscal':
        steps.push({
          id: 'fiscal-check',
          order: order++,
          action: 'Rodar verificação fiscal',
          command: 'npm run health fiscal',
          reason: 'Session context: fiscal',
          estimatedTime: '5-10 min',
          status: 'pending',
          dependencies: []
        });
        break;
      case 'financeiro':
        steps.push({
          id: 'finance-check',
          order: order++,
          action: 'Rodar verificação financeira',
          command: 'npm run health financeiro',
          reason: 'Session context: financeiro',
          estimatedTime: '5-10 min',
          status: 'pending',
          dependencies: []
        });
        break;
      case 'pdv':
        steps.push({
          id: 'pdv-check',
          order: order++,
          action: 'Rodar verificação PDV',
          command: 'npm run health pdv',
          reason: 'Session context: pdv',
          estimatedTime: '5-10 min',
          status: 'pending',
          dependencies: []
        });
        break;
    }

    // Passo 7: Deploy (condicional)
    if (deployConfidence.score >= 75 && engineeringHealth.overallScore >= 70) {
      steps.push({
        id: 'deploy',
        order: order++,
        action: 'Deploy (aprovado)',
        reason: `Deploy confidence (${deployConfidence.score}) e Engineering Health (${engineeringHealth.overallScore}) satisfatórios`,
        estimatedTime: '10-15 min',
        status: 'pending',
        dependencies: ['quality-gate']
      });
    } else {
      steps.push({
        id: 'deploy-blocked',
        order: order++,
        action: 'Deploy (bloqueado)',
        reason: `Deploy confidence (${deployConfidence.score}) ou Engineering Health (${engineeringHealth.overallScore}) insuficientes`,
        estimatedTime: 'N/A',
        status: 'skipped',
        dependencies: ['quality-gate']
      });
    }

    // Calcular tempo total estimado
    const totalMinutes = steps
      .filter((s: WorkflowStep) => s.status !== 'skipped')
      .reduce((sum: number, step: WorkflowStep) => {
        const match = step.estimatedTime?.match(/(\d+)-(\d+)/);
        if (match) {
          return sum + parseInt(match[2]);
        }
        return sum;
      }, 0);

    const estimatedTotalTime = totalMinutes > 60 
      ? `${Math.floor(totalMinutes / 60)}h ${totalMinutes % 60}min`
      : `${totalMinutes}min`;

    const workflow: OperationalWorkflow = {
      id: crypto.randomUUID(),
      name: `Workflow Operacional - ${sessionContext}`,
      sessionContext,
      steps,
      overallStatus: 'pending',
      estimatedTotalTime,
      createdAt: new Date().toISOString()
    };

    // Salvar snapshot
    await storageManager.saveSnapshot('operational-workflow', workflow);

    // Emitir evento
    eventBus.emit({
      type: 'analytics' as any,
      metric: 'workflow_generated',
      value: steps.length,
      severity: 'info' as any,
      module: Module.SYSTEM,
      source: 'system' as any,
      message: `Workflow operacional gerado: ${steps.length} passos`,
      id: '',
      correlationId: '',
      timestamp: new Date().toISOString()
    } as any);

    return workflow;
  }

  /**
   * Marcar passo como concluído
   */
  async completeStep(workflowId: string, stepId: string): Promise<void> {
    const workflow = await storageManager.readSnapshot('operational-workflow');
    
    if (!workflow || workflow.id !== workflowId) {
      throw new Error('Workflow não encontrado');
    }

    const step = workflow.steps.find((s: WorkflowStep) => s.id === stepId);
    if (!step) {
      throw new Error('Passo não encontrado');
    }

    step.status = 'completed';

    // Verificar se todos os passos estão concluídos
    const allCompleted = workflow.steps.every((s: WorkflowStep) => s.status === 'completed' || s.status === 'skipped');
    if (allCompleted) {
      workflow.overallStatus = 'completed';
      workflow.completedAt = new Date().toISOString();
    } else {
      workflow.overallStatus = 'in_progress';
    }

    if (!workflow.startedAt) {
      workflow.startedAt = new Date().toISOString();
    }

    await storageManager.saveSnapshot('operational-workflow', workflow);
  }

  /**
   * Obter workflow atual
   */
  async getCurrentWorkflow(): Promise<OperationalWorkflow | null> {
    return await storageManager.readSnapshot('operational-workflow');
  }

  /**
   * Resetar workflow
   */
  async resetWorkflow(): Promise<void> {
    try {
      const workflow = await storageManager.readSnapshot('operational-workflow');
      if (workflow) {
        // Resetar status dos passos
        workflow.steps.forEach((step: WorkflowStep) => {
          step.status = 'pending';
        });
        workflow.overallStatus = 'pending';
        workflow.startedAt = undefined;
        workflow.completedAt = undefined;
        
        await storageManager.saveSnapshot('operational-workflow', workflow);
      }
    } catch (error) {
      logger.error(Module.SYSTEM, 'agent' as any, 'Erro ao resetar workflow');
    }
  }
}

// Singleton export
export const workflowIntelligenceEngine = WorkflowIntelligenceEngine.getInstance();

// CLI interface
async function main() {
  const args = process.argv.slice(2);
  const command = args[0];

  if (!command) {
    console.error('Usage: tsx workflow-intelligence.ts <command> [args]');
    console.error('Commands: generate, complete <stepId>, current, reset');
    process.exit(1);
  }

  switch (command) {
    case 'generate': {
      const workflow = await workflowIntelligenceEngine.generate();
      console.log(JSON.stringify(workflow, null, 2));
      break;
    }
    case 'complete': {
      const stepId = args[1];
      if (!stepId) {
        console.error('Usage: tsx workflow-intelligence.ts complete <stepId>');
        process.exit(1);
      }
      const workflow = await workflowIntelligenceEngine.getCurrentWorkflow();
      if (!workflow) {
        console.error('Nenhum workflow ativo');
        process.exit(1);
      }
      await workflowIntelligenceEngine.completeStep(workflow.id, stepId);
      console.log('Passo marcado como concluído');
      break;
    }
    case 'current': {
      const workflow = await workflowIntelligenceEngine.getCurrentWorkflow();
      if (workflow) {
        console.log(JSON.stringify(workflow, null, 2));
      } else {
        console.log('Nenhum workflow ativo');
      }
      break;
    }
    case 'reset': {
      await workflowIntelligenceEngine.resetWorkflow();
      console.log('Workflow resetado');
      break;
    }
    default:
      console.error('Unknown command:', command);
      console.error('Commands: generate, complete, current, reset');
      process.exit(1);
  }
}

// Executar se chamado diretamente
if (require.main === module) {
  main();
}
