import { logger } from './logger';
import { eventBus } from './event-bus';
import { Module } from '../shared/types';

/**
 * Memory Leak Prevention - FASE 13.3
 * 
 * Prevenção de vazamento de memória.
 * 
 * Foco:
 * - Monitoramento de memória
 - Limpeza automática
 * - Alertas de uso alto
 * - Simples e funcional
 * - Não overengineer
 */

export interface MemorySnapshot {
  timestamp: string;
  heapUsed: number; // MB
  heapTotal: number; // MB
  external: number; // MB
  arrayBuffers: number; // MB
  usagePercent: number;
}

export interface MemoryLeakAlert {
  id: string;
  timestamp: string;
  type: 'warning' | 'critical';
  message: string;
  snapshot: MemorySnapshot;
  actionTaken?: string;
}

export class MemoryLeakPreventionEngine {
  private static instance: MemoryLeakPreventionEngine;
  private snapshots: MemorySnapshot[];
  private alerts: MemoryLeakAlert[];
  private monitorInterval: NodeJS.Timeout | null;
  private intervalMs: number;
  private maxSnapshots: number;
  private warningThreshold: number; // 80%
  private criticalThreshold: number; // 90%

  private constructor() {
    this.snapshots = [];
    this.alerts = [];
    this.monitorInterval = null;
    this.intervalMs = 60000; // 1 minuto
    this.maxSnapshots = 100;
    this.warningThreshold = 80;
    this.criticalThreshold = 90;
  }

  static getInstance(): MemoryLeakPreventionEngine {
    if (!MemoryLeakPreventionEngine.instance) {
      MemoryLeakPreventionEngine.instance = new MemoryLeakPreventionEngine();
    }
    return MemoryLeakPreventionEngine.instance;
  }

  /**
   * Iniciar monitoramento
   */
  start(): void {
    if (this.monitorInterval) {
      logger.warn(Module.SYSTEM, 'system' as any, 'Memory leak prevention já está ativo');
      return;
    }

    logger.info(Module.SYSTEM, 'system' as any, 'Iniciando memory leak prevention');

    // Capturar snapshot inicial
    this.captureSnapshot();

    // Agendar capturas periódicas
    this.monitorInterval = setInterval(() => {
      this.captureSnapshot();
    }, this.intervalMs);
  }

  /**
   * Parar monitoramento
   */
  stop(): void {
    if (this.monitorInterval) {
      clearInterval(this.monitorInterval);
      this.monitorInterval = null;
      logger.info(Module.SYSTEM, 'system' as any, 'Memory leak prevention parado');
    }
  }

  /**
   * Capturar snapshot de memória
   */
  private captureSnapshot(): void {
    if (typeof process === 'undefined' || !process.memoryUsage) {
      return;
    }

    const memoryUsage = process.memoryUsage();
    const heapUsedMB = Math.round(memoryUsage.heapUsed / 1024 / 1024);
    const heapTotalMB = Math.round(memoryUsage.heapTotal / 1024 / 1024);
    const externalMB = Math.round(memoryUsage.external / 1024 / 1024);
    const arrayBuffersMB = Math.round(memoryUsage.arrayBuffers / 1024 / 1024);
    const usagePercent = Math.round((heapUsedMB / heapTotalMB) * 100);

    const snapshot: MemorySnapshot = {
      timestamp: new Date().toISOString(),
      heapUsed: heapUsedMB,
      heapTotal: heapTotalMB,
      external: externalMB,
      arrayBuffers: arrayBuffersMB,
      usagePercent
    };

    this.snapshots.push(snapshot);

    // Limitar número de snapshots
    if (this.snapshots.length > this.maxSnapshots) {
      this.snapshots = this.snapshots.slice(-this.maxSnapshots);
    }

    // Verificar thresholds
    this.checkThresholds(snapshot);
  }

  /**
   * Verificar thresholds e gerar alertas
   */
  private checkThresholds(snapshot: MemorySnapshot): void {
    if (snapshot.usagePercent >= this.criticalThreshold) {
      this.createAlert('critical', `Uso de memória crítico: ${snapshot.usagePercent}%`, snapshot);
      this.triggerCriticalAction();
    } else if (snapshot.usagePercent >= this.warningThreshold) {
      this.createAlert('warning', `Uso de memória alto: ${snapshot.usagePercent}%`, snapshot);
      this.triggerWarningAction();
    }
  }

  /**
   * Criar alerta
   */
  private createAlert(type: 'warning' | 'critical', message: string, snapshot: MemorySnapshot): void {
    const alert: MemoryLeakAlert = {
      id: crypto.randomUUID(),
      timestamp: new Date().toISOString(),
      type,
      message,
      snapshot
    };

    this.alerts.push(alert);

    logger.error(Module.SYSTEM, 'system' as any, message);

    // Emitir evento
    eventBus.emit({
      type: 'analytics' as any,
      metric: 'memory_alert',
      value: snapshot.usagePercent,
      severity: type === 'critical' ? 'critical' as any : 'warn' as any,
      module: Module.SYSTEM,
      source: 'system' as any,
      message,
      id: '',
      correlationId: '',
      timestamp: new Date().toISOString()
    } as any);
  }

  /**
   * Ação crítica - forçar garbage collection se disponível
   */
  private triggerCriticalAction(): void {
    // Se global.gc estiver disponível (Node.js com --expose-gc)
    if (typeof global !== 'undefined' && (global as any).gc) {
      try {
        (global as any).gc();
        logger.info(Module.SYSTEM, 'system' as any, 'Garbage collection forçado executado');
      } catch (error) {
        logger.error(Module.SYSTEM, 'system' as any, 'Erro ao executar garbage collection forçado');
      }
    }
  }

  /**
   * Ação de warning - limpar snapshots antigos
   */
  private triggerWarningAction(): void {
    // Limpar metade dos snapshots mais antigos
    if (this.snapshots.length > 10) {
      this.snapshots = this.snapshots.slice(-50);
      logger.info(Module.SYSTEM, 'system' as any, 'Snapshots antigos limpos para liberar memória');
    }
  }

  /**
   * Obter snapshot atual
   */
  getCurrentSnapshot(): MemorySnapshot | null {
    return this.snapshots.length > 0 ? { ...this.snapshots[this.snapshots.length - 1] } : null;
  }

  /**
   * Obter histórico de snapshots
   */
  getSnapshots(limit?: number): MemorySnapshot[] {
    if (limit) {
      return this.snapshots.slice(-limit);
    }
    return [...this.snapshots];
  }

  /**
   * Obter alertas
   */
  getAlerts(limit?: number): MemoryLeakAlert[] {
    if (limit) {
      return this.alerts.slice(-limit);
    }
    return [...this.alerts];
  }

  /**
   * Limpar alertas
   */
  clearAlerts(): void {
    this.alerts = [];
  }

  /**
   * Detectar vazamento de memória (análise simples)
   */
  detectMemoryLeak(): boolean {
    if (this.snapshots.length < 5) {
      return false;
    }

    // Analisar últimos 5 snapshots
    const recentSnapshots = this.snapshots.slice(-5);
    const firstUsage = recentSnapshots[0].usagePercent;
    const lastUsage = recentSnapshots[recentSnapshots.length - 1].usagePercent;
    const growth = lastUsage - firstUsage;

    // Se cresceu mais de 10% em 5 capturas, pode ser vazamento
    return growth > 10;
  }

  /**
   * Definir intervalo de monitoramento
   */
  setInterval(intervalMs: number): void {
    this.intervalMs = intervalMs;

    if (this.monitorInterval) {
      this.stop();
      this.start();
    }
  }

  /**
   * Definir thresholds
   */
  setThresholds(warning: number, critical: number): void {
    this.warningThreshold = warning;
    this.criticalThreshold = critical;
  }
}

// Singleton export
export const memoryLeakPreventionEngine = MemoryLeakPreventionEngine.getInstance();

// CLI interface
async function main() {
  const args = process.argv.slice(2);
  const command = args[0];

  if (!command) {
    console.error('Usage: tsx memory-leak-prevention.ts <command>');
    console.error('Commands: start, stop, snapshot, history, alerts, detect');
    process.exit(1);
  }

  switch (command) {
    case 'start':
      memoryLeakPreventionEngine.start();
      console.log('Memory leak prevention iniciado');
      break;
    case 'stop':
      memoryLeakPreventionEngine.stop();
      console.log('Memory leak prevention parado');
      break;
    case 'snapshot':
      const snapshot = memoryLeakPreventionEngine.getCurrentSnapshot();
      console.log(JSON.stringify(snapshot, null, 2));
      break;
    case 'history':
      const limit = args[1] ? parseInt(args[1]) : undefined;
      const history = memoryLeakPreventionEngine.getSnapshots(limit);
      console.log(JSON.stringify(history, null, 2));
      break;
    case 'alerts':
      const alertLimit = args[1] ? parseInt(args[1]) : undefined;
      const alerts = memoryLeakPreventionEngine.getAlerts(alertLimit);
      console.log(JSON.stringify(alerts, null, 2));
      break;
    case 'detect':
      const hasLeak = memoryLeakPreventionEngine.detectMemoryLeak();
      console.log(`Memory leak detectado: ${hasLeak}`);
      break;
    default:
      console.error('Unknown command:', command);
      console.error('Commands: start, stop, snapshot, history, alerts, detect');
      process.exit(1);
  }
}

// Executar se chamado diretamente
if (require.main === module) {
  main();
}
