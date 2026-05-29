import { logger } from './logger';
import { eventBus } from './event-bus';
import { Module } from '../shared/types';

/**
 * Crash Recovery - FASE 13.2
 * 
 * Sistema de recuperação de crashes.
 * 
 * Foco:
 * - Detectar crashes
 * - Auto-recuperação
 * - Persistência de estado
 * - Simples e funcional
 * - Não overengineer
 */

export interface CrashEvent {
  id: string;
  component: string;
  timestamp: string;
  error?: string;
  stack?: string;
  recovered: boolean;
  recoveryAction?: string;
}

export interface RecoveryState {
  lastCrash?: CrashEvent;
  crashCount: number;
  lastRecoveryTime?: string;
  isRecovering: boolean;
}

export class CrashRecoveryEngine {
  private static instance: CrashRecoveryEngine;
  private state: RecoveryState;
  private crashHistory: CrashEvent[];

  private constructor() {
    this.state = {
      crashCount: 0,
      isRecovering: false
    };
    this.crashHistory = [];
  }

  static getInstance(): CrashRecoveryEngine {
    if (!CrashRecoveryEngine.instance) {
      CrashRecoveryEngine.instance = new CrashRecoveryEngine();
    }
    return CrashRecoveryEngine.instance;
  }

  /**
   * Registrar crash
   */
  async registerCrash(component: string, error?: string, stack?: string): Promise<void> {
    const crashEvent: CrashEvent = {
      id: crypto.randomUUID(),
      component,
      timestamp: new Date().toISOString(),
      error,
      stack,
      recovered: false
    };

    this.crashHistory.push(crashEvent);
    this.state.lastCrash = crashEvent;
    this.state.crashCount++;

    logger.error(Module.SYSTEM, 'system' as any, `Crash detectado em ${component}: ${error || 'Erro desconhecido'}`);

    // Emitir evento
    eventBus.emit({
      type: 'analytics' as any,
      metric: 'crash_detected',
      value: 1,
      severity: 'critical' as any,
      module: Module.SYSTEM,
      source: 'system' as any,
      message: `Crash detectado: ${component}`,
      id: '',
      correlationId: '',
      timestamp: new Date().toISOString()
    } as any);

    // Tentar recuperação automática
    await this.attemptRecovery(crashEvent);
  }

  /**
   * Tentar recuperação automática
   */
  private async attemptRecovery(crashEvent: CrashEvent): Promise<void> {
    this.state.isRecovering = true;

    logger.info(Module.SYSTEM, 'system' as any, `Iniciando recuperação para ${crashEvent.component}`);

    // Simulação de recuperação - em produção, implementar lógica específica
    await new Promise(resolve => setTimeout(resolve, 1000));

    const recoveryAction = this.getRecoveryAction(crashEvent.component);
    crashEvent.recovered = true;
    crashEvent.recoveryAction = recoveryAction;

    this.state.lastRecoveryTime = new Date().toISOString();
    this.state.isRecovering = false;

    logger.info(Module.SYSTEM, 'system' as any, `Recuperação concluída para ${crashEvent.component}: ${recoveryAction}`);

    // Emitir evento de recuperação
    eventBus.emit({
      type: 'analytics' as any,
      metric: 'crash_recovered',
      value: 1,
      severity: 'info' as any,
      module: Module.SYSTEM,
      source: 'system' as any,
      message: `Crash recuperado: ${crashEvent.component}`,
      id: '',
      correlationId: '',
      timestamp: new Date().toISOString()
    } as any);
  }

  /**
   * Obter ação de recuperação baseada no componente
   */
  private getRecoveryAction(component: string): string {
    const actions: Record<string, string> = {
      dashboard: 'Reinicializar dashboard',
      websocket: 'Reconectar WebSocket',
      eventbus: 'Limpar fila do event bus',
      'runtime-manager': 'Reiniciar runtime manager',
      cache: 'Invalidar cache',
      memory: 'Liberar memória',
      default: 'Reiniciar componente'
    };

    return actions[component] || actions.default;
  }

  /**
   * Obter estado de recuperação
   */
  getRecoveryState(): RecoveryState {
    return { ...this.state };
  }

  /**
   * Obter histórico de crashes
   */
  getCrashHistory(limit?: number): CrashEvent[] {
    if (limit) {
      return this.crashHistory.slice(-limit);
    }
    return [...this.crashHistory];
  }

  /**
   * Limpar histórico de crashes
   */
  clearCrashHistory(): void {
    this.crashHistory = [];
    this.state.crashCount = 0;
    this.state.lastCrash = undefined;
  }

  /**
   * Verificar se está em recuperação
   */
  isRecovering(): boolean {
    return this.state.isRecovering;
  }

  /**
   * Forçar recuperação manual
   */
  async forceRecovery(component: string): Promise<void> {
    const crashEvent: CrashEvent = {
      id: crypto.randomUUID(),
      component,
      timestamp: new Date().toISOString(),
      error: 'Recuperação manual solicitada',
      recovered: false
    };

    await this.attemptRecovery(crashEvent);
  }
}

// Singleton export
export const crashRecoveryEngine = CrashRecoveryEngine.getInstance();

// CLI interface
async function main() {
  const args = process.argv.slice(2);
  const command = args[0];

  if (!command) {
    console.error('Usage: tsx crash-recovery.ts <command>');
    console.error('Commands: state, history, clear, recover <component>');
    process.exit(1);
  }

  switch (command) {
    case 'state':
      const state = crashRecoveryEngine.getRecoveryState();
      console.log(JSON.stringify(state, null, 2));
      break;
    case 'history':
      const limit = args[1] ? parseInt(args[1]) : undefined;
      const history = crashRecoveryEngine.getCrashHistory(limit);
      console.log(JSON.stringify(history, null, 2));
      break;
    case 'clear':
      crashRecoveryEngine.clearCrashHistory();
      console.log('Histórico de crashes limpo');
      break;
    case 'recover':
      const component = args[1];
      if (!component) {
        console.error('Usage: tsx crash-recovery.ts recover <component>');
        process.exit(1);
      }
      await crashRecoveryEngine.forceRecovery(component);
      console.log(`Recuperação forçada para ${component}`);
      break;
    default:
      console.error('Unknown command:', command);
      console.error('Commands: state, history, clear, recover');
      process.exit(1);
  }
}

// Executar se chamado diretamente
if (require.main === module) {
  main();
}
