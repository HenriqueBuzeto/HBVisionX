import { logger } from './logger';
import { eventBus } from './event-bus';
import { Module } from '../shared/types';

/**
 * Performance Profiling - FASE 13.4
 * 
 * Sistema de profiling de performance.
 * 
 * Foco:
 * - Medir tempo de execução
 * - Detectar operações lentas
 * - Alertar de performance issues
 * - Simples e funcional
 * - Não overengineer
 */

export interface PerformanceMetric {
  id: string;
  operation: string;
  startTime: number;
  endTime: number;
  duration: number; // ms
  metadata?: Record<string, any>;
}

export interface PerformanceAlert {
  id: string;
  timestamp: string;
  operation: string;
  duration: number;
  threshold: number;
  message: string;
}

export class PerformanceProfilingEngine {
  private static instance: PerformanceProfilingEngine;
  private metrics: PerformanceMetric[];
  private alerts: PerformanceAlert[];
  private slowThreshold: number; // ms
  private verySlowThreshold: number; // ms
  private maxMetrics: number;

  private constructor() {
    this.metrics = [];
    this.alerts = [];
    this.slowThreshold = 1000; // 1 segundo
    this.verySlowThreshold = 5000; // 5 segundos
    this.maxMetrics = 1000;
  }

  static getInstance(): PerformanceProfilingEngine {
    if (!PerformanceProfilingEngine.instance) {
      PerformanceProfilingEngine.instance = new PerformanceProfilingEngine();
    }
    return PerformanceProfilingEngine.instance;
  }

  /**
   * Iniciar profiling de operação
   */
  startProfiling(operation: string, metadata?: Record<string, any>): string {
    const metric: PerformanceMetric = {
      id: crypto.randomUUID(),
      operation,
      startTime: Date.now(),
      endTime: 0,
      duration: 0,
      metadata
    };

    this.metrics.push(metric);

    // Limitar número de métricas
    if (this.metrics.length > this.maxMetrics) {
      this.metrics = this.metrics.slice(-this.maxMetrics);
    }

    return metric.id;
  }

  /**
   * Finalizar profiling de operação
   */
  endProfiling(metricId: string): PerformanceMetric | null {
    const metric = this.metrics.find(m => m.id === metricId);
    
    if (!metric) {
      return null;
    }

    metric.endTime = Date.now();
    metric.duration = metric.endTime - metric.startTime;

    // Verificar se foi lento
    this.checkPerformance(metric);

    return metric;
  }

  /**
   * Wrapper para profiling automático
   */
  async profileOperation<T>(
    operation: string,
    fn: () => Promise<T>,
    metadata?: Record<string, any>
  ): Promise<T> {
    const metricId = this.startProfiling(operation, metadata);

    try {
      const result = await fn();
      this.endProfiling(metricId);
      return result;
    } catch (error) {
      this.endProfiling(metricId);
      throw error;
    }
  }

  /**
   * Verificar performance e gerar alertas
   */
  private checkPerformance(metric: PerformanceMetric): void {
    if (metric.duration >= this.verySlowThreshold) {
      this.createAlert(metric, this.verySlowThreshold, 'very slow');
    } else if (metric.duration >= this.slowThreshold) {
      this.createAlert(metric, this.slowThreshold, 'slow');
    }
  }

  /**
   * Criar alerta de performance
   */
  private createAlert(metric: PerformanceMetric, threshold: number, type: string): void {
    const alert: PerformanceAlert = {
      id: crypto.randomUUID(),
      timestamp: new Date().toISOString(),
      operation: metric.operation,
      duration: metric.duration,
      threshold,
      message: `Operação ${metric.operation} foi ${type}: ${metric.duration}ms (threshold: ${threshold}ms)`
    };

    this.alerts.push(alert);

    logger.warn(Module.SYSTEM, 'system' as any, alert.message);

    // Emitir evento
    eventBus.emit({
      type: 'analytics' as any,
      metric: 'performance_alert',
      value: metric.duration,
      severity: type === 'very slow' ? 'critical' as any : 'warn' as any,
      module: Module.SYSTEM,
      source: 'system' as any,
      message: alert.message,
      id: '',
      correlationId: '',
      timestamp: new Date().toISOString()
    } as any);
  }

  /**
   * Obter métricas
   */
  getMetrics(operation?: string, limit?: number): PerformanceMetric[] {
    let filtered = this.metrics;

    if (operation) {
      filtered = filtered.filter(m => m.operation === operation);
    }

    if (limit) {
      filtered = filtered.slice(-limit);
    }

    return [...filtered];
  }

  /**
   * Obter estatísticas de operação
   */
  getOperationStats(operation: string): {
    count: number;
    avgDuration: number;
    minDuration: number;
    maxDuration: number;
    slowCount: number;
  } {
    const operationMetrics = this.metrics.filter(m => m.operation === operation);

    if (operationMetrics.length === 0) {
      return {
        count: 0,
        avgDuration: 0,
        minDuration: 0,
        maxDuration: 0,
        slowCount: 0
      };
    }

    const durations = operationMetrics.map(m => m.duration);
    const avgDuration = Math.round(durations.reduce((sum, d) => sum + d, 0) / durations.length);
    const minDuration = Math.min(...durations);
    const maxDuration = Math.max(...durations);
    const slowCount = durations.filter(d => d >= this.slowThreshold).length;

    return {
      count: operationMetrics.length,
      avgDuration,
      minDuration,
      maxDuration,
      slowCount
    };
  }

  /**
   * Obter alertas
   */
  getAlerts(limit?: number): PerformanceAlert[] {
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
   * Limpar métricas
   */
  clearMetrics(): void {
    this.metrics = [];
  }

  /**
   * Definir thresholds
   */
  setThresholds(slow: number, verySlow: number): void {
    this.slowThreshold = slow;
    this.verySlowThreshold = verySlow;
  }

  /**
   * Obter operações mais lentas
   */
  getSlowestOperations(limit: number = 10): Array<{
    operation: string;
    avgDuration: number;
    count: number;
  }> {
    const operationStats = new Map<string, { totalDuration: number; count: number }>();

    for (const metric of this.metrics) {
      if (!operationStats.has(metric.operation)) {
        operationStats.set(metric.operation, { totalDuration: 0, count: 0 });
      }

      const stats = operationStats.get(metric.operation)!;
      stats.totalDuration += metric.duration;
      stats.count++;
    }

    const sorted = Array.from(operationStats.entries())
      .map(([operation, stats]) => ({
        operation,
        avgDuration: Math.round(stats.totalDuration / stats.count),
        count: stats.count
      }))
      .sort((a, b) => b.avgDuration - a.avgDuration);

    return sorted.slice(0, limit);
  }
}

// Singleton export
export const performanceProfilingEngine = PerformanceProfilingEngine.getInstance();

// CLI interface
async function main() {
  const args = process.argv.slice(2);
  const command = args[0];

  if (!command) {
    console.error('Usage: tsx performance-profiling.ts <command>');
    console.error('Commands: metrics, stats <operation>, alerts, slowest');
    process.exit(1);
  }

  switch (command) {
    case 'metrics':
      const operation = args[1];
      const limit = args[2] ? parseInt(args[2]) : undefined;
      const metrics = performanceProfilingEngine.getMetrics(operation, limit);
      console.log(JSON.stringify(metrics, null, 2));
      break;
    case 'stats':
      const op = args[1];
      if (!op) {
        console.error('Usage: tsx performance-profiling.ts stats <operation>');
        process.exit(1);
      }
      const stats = performanceProfilingEngine.getOperationStats(op);
      console.log(JSON.stringify(stats, null, 2));
      break;
    case 'alerts':
      const alertLimit = args[1] ? parseInt(args[1]) : undefined;
      const alerts = performanceProfilingEngine.getAlerts(alertLimit);
      console.log(JSON.stringify(alerts, null, 2));
      break;
    case 'slowest':
      const slowLimit = args[1] ? parseInt(args[1]) : 10;
      const slowest = performanceProfilingEngine.getSlowestOperations(slowLimit);
      console.log(JSON.stringify(slowest, null, 2));
      break;
    default:
      console.error('Unknown command:', command);
      console.error('Commands: metrics, stats, alerts, slowest');
      process.exit(1);
  }
}

// Executar se chamado diretamente
if (require.main === module) {
  main();
}
