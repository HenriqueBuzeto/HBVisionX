import { retentionManager } from './retention-manager';
import { logger } from '../../core/logger';
import { eventBus } from '../../core/event-bus';

/**
 * Cleanup Scheduler - FASE 8.3
 * 
 * Agenda cleanup automático periódico.
 * 
 * Por padrão, roda cleanup a cada 24 horas.
 */
export class CleanupScheduler {
  private static instance: CleanupScheduler;
  private interval?: NodeJS.Timeout;
  private intervalMs: number;

  private constructor(intervalMs: number = 24 * 60 * 60 * 1000) { // 24 horas
    this.intervalMs = intervalMs;
  }

  static getInstance(intervalMs?: number): CleanupScheduler {
    if (!CleanupScheduler.instance) {
      CleanupScheduler.instance = new CleanupScheduler(intervalMs);
    }
    return CleanupScheduler.instance;
  }

  /**
   * Iniciar scheduler
   */
  start(): void {
    if (this.interval) {
      logger.system('system' as any, 'Cleanup scheduler already running');
      return;
    }

    logger.system('system' as any, `Starting cleanup scheduler (interval: ${this.intervalMs}ms)`);

    // Executar cleanup imediatamente
    this.runCleanup();

    // Agendar cleanup periódico
    this.interval = setInterval(() => {
      this.runCleanup();
    }, this.intervalMs);
  }

  /**
   * Parar scheduler
   */
  stop(): void {
    if (this.interval) {
      clearInterval(this.interval);
      this.interval = undefined;
      logger.system('system' as any, 'Cleanup scheduler stopped');
    }
  }

  /**
   * Executar cleanup
   */
  private async runCleanup(): Promise<void> {
    try {
      logger.system('system' as any, 'Running scheduled cleanup...');
      
      const stats = await retentionManager.runFullCleanup();

      // Emitir evento
      eventBus.emit({
        type: 'analytics' as any,
        metric: 'cleanup_executed',
        value: stats.totalRemoved,
        severity: 'info' as any,
        module: 'system' as any,
        source: 'system' as any,
        message: `Cleanup completed: ${stats.totalRemoved} items removed`,
        metadata: stats,
        id: '',
        correlationId: '',
        timestamp: new Date().toISOString()
      } as any);
    } catch (error) {
      logger.error('system' as any, 'agent' as any, 'Cleanup failed');
    }
  }

  /**
   * Atualizar intervalo
   */
  setInterval(intervalMs: number): void {
    this.intervalMs = intervalMs;
    
    // Reiniciar scheduler se estiver rodando
    if (this.interval) {
      this.stop();
      this.start();
    }
  }
}

// Singleton export
export const cleanupScheduler = CleanupScheduler.getInstance();
