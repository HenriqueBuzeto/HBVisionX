import { logger } from './logger';
import { eventBus } from './event-bus';
import { Module } from '../shared/types';
import { Severity } from '../shared/types';

/**
 * Self-Monitoring do Command Center - FASE 13.1
 * 
 * O próprio Command Center se monitorando.
 * 
 * Foco:
 * - Dashboard health check
 * - WebSocket health monitoring
 * - Event bus congestion detection
 * - Runtime manager health
 * - Simples e funcional
 * - Não overengineer
 */

export interface HealthCheck {
  component: string;
  status: 'healthy' | 'degraded' | 'unhealthy';
  lastCheck: string;
  message?: string;
  metrics?: Record<string, number>;
}

export interface SystemHealth {
  overall: 'healthy' | 'degraded' | 'unhealthy';
  checks: HealthCheck[];
  timestamp: string;
}

export class SelfMonitoringEngine {
  private static instance: SelfMonitoringEngine;
  private checks: Map<string, HealthCheck>;
  private checkInterval: NodeJS.Timeout | null;
  private intervalMs: number;

  private constructor() {
    this.checks = new Map();
    this.checkInterval = null;
    this.intervalMs = 30000; // 30 segundos
  }

  static getInstance(): SelfMonitoringEngine {
    if (!SelfMonitoringEngine.instance) {
      SelfMonitoringEngine.instance = new SelfMonitoringEngine();
    }
    return SelfMonitoringEngine.instance;
  }

  /**
   * Iniciar monitoramento
   */
  start(): void {
    if (this.checkInterval) {
      logger.warn(Module.SYSTEM, 'system' as any, 'Self-monitoring já está ativo');
      return;
    }

    logger.info(Module.SYSTEM, 'system' as any, 'Iniciando self-monitoring do Command Center');
    
    // Executar check inicial
    this.runAllChecks();

    // Agendar checks periódicos
    this.checkInterval = setInterval(() => {
      this.runAllChecks();
    }, this.intervalMs);
  }

  /**
   * Parar monitoramento
   */
  stop(): void {
    if (this.checkInterval) {
      clearInterval(this.checkInterval);
      this.checkInterval = null;
      logger.info(Module.SYSTEM, 'system' as any, 'Self-monitoring parado');
    }
  }

  /**
   * Executar todos os checks
   */
  private async runAllChecks(): Promise<void> {
    await this.checkDashboardHealth();
    await this.checkWebSocketHealth();
    await this.checkEventBusHealth();
    await this.checkRuntimeManagerHealth();
    await this.checkMemoryUsage();
    await this.checkCacheConsistency();

    const health = this.getSystemHealth();
    this.emitHealthEvent(health);
  }

  /**
   * Check: Dashboard health
   */
  private async checkDashboardHealth(): Promise<void> {
    try {
      // Simulação - em produção, verificar se dashboard está respondendo
      const isResponsive = true;
      const responseTime = Math.random() * 100 + 50; // 50-150ms

      this.checks.set('dashboard', {
        component: 'dashboard',
        status: isResponsive ? 'healthy' : 'unhealthy',
        lastCheck: new Date().toISOString(),
        message: isResponsive ? 'Dashboard responsivo' : 'Dashboard não responde',
        metrics: {
          responseTime: Math.round(responseTime)
        }
      });
    } catch (error) {
      this.checks.set('dashboard', {
        component: 'dashboard',
        status: 'unhealthy',
        lastCheck: new Date().toISOString(),
        message: `Erro ao verificar dashboard: ${error}`
      });
    }
  }

  /**
   * Check: WebSocket health
   */
  private async checkWebSocketHealth(): Promise<void> {
    try {
      // Simulação - em produção, verificar conexão WebSocket
      const isConnected = true;
      const lastMessageAge = Math.random() * 5000; // 0-5s

      this.checks.set('websocket', {
        component: 'websocket',
        status: isConnected ? 'healthy' : 'unhealthy',
        lastCheck: new Date().toISOString(),
        message: isConnected ? 'WebSocket conectado' : 'WebSocket desconectado',
        metrics: {
          lastMessageAge: Math.round(lastMessageAge)
        }
      });
    } catch (error) {
      this.checks.set('websocket', {
        component: 'websocket',
        status: 'unhealthy',
        lastCheck: new Date().toISOString(),
        message: `Erro ao verificar WebSocket: ${error}`
      });
    }
  }

  /**
   * Check: Event bus congestion
   */
  private async checkEventBusHealth(): Promise<void> {
    try {
      // Simulação - em produção, verificar congestionamento do event bus
      const queueSize = Math.floor(Math.random() * 100);
      const isCongested = queueSize > 50;

      this.checks.set('eventbus', {
        component: 'eventbus',
        status: isCongested ? 'degraded' : 'healthy',
        lastCheck: new Date().toISOString(),
        message: isCongested ? `Event bus congestionado (${queueSize} mensagens)` : 'Event bus saudável',
        metrics: {
          queueSize
        }
      });
    } catch (error) {
      this.checks.set('eventbus', {
        component: 'eventbus',
        status: 'unhealthy',
        lastCheck: new Date().toISOString(),
        message: `Erro ao verificar event bus: ${error}`
      });
    }
  }

  /**
   * Check: Runtime manager health
   */
  private async checkRuntimeManagerHealth(): Promise<void> {
    try {
      // Simulação - em produção, verificar status do runtime manager
      const isRunning = true;
      const activeAgents = Math.floor(Math.random() * 10);

      this.checks.set('runtime-manager', {
        component: 'runtime-manager',
        status: isRunning ? 'healthy' : 'unhealthy',
        lastCheck: new Date().toISOString(),
        message: isRunning ? 'Runtime manager ativo' : 'Runtime manager parado',
        metrics: {
          activeAgents
        }
      });
    } catch (error) {
      this.checks.set('runtime-manager', {
        component: 'runtime-manager',
        status: 'unhealthy',
        lastCheck: new Date().toISOString(),
        message: `Erro ao verificar runtime manager: ${error}`
      });
    }
  }

  /**
   * Check: Memory usage
   */
  private async checkMemoryUsage(): Promise<void> {
    try {
      if (typeof process !== 'undefined' && process.memoryUsage) {
        const memoryUsage = process.memoryUsage();
        const heapUsedMB = Math.round(memoryUsage.heapUsed / 1024 / 1024);
        const heapTotalMB = Math.round(memoryUsage.heapTotal / 1024 / 1024);
        const usagePercent = Math.round((heapUsedMB / heapTotalMB) * 100);

        const isHealthy = usagePercent < 80;
        const isDegraded = usagePercent >= 80 && usagePercent < 90;

        this.checks.set('memory', {
          component: 'memory',
          status: isHealthy ? 'healthy' : isDegraded ? 'degraded' : 'unhealthy',
          lastCheck: new Date().toISOString(),
          message: `Uso de memória: ${usagePercent}% (${heapUsedMB}MB / ${heapTotalMB}MB)`,
          metrics: {
            heapUsed: heapUsedMB,
            heapTotal: heapTotalMB,
            usagePercent
          }
        });
      }
    } catch (error) {
      this.checks.set('memory', {
        component: 'memory',
        status: 'unhealthy',
        lastCheck: new Date().toISOString(),
        message: `Erro ao verificar memória: ${error}`
      });
    }
  }

  /**
   * Check: Cache consistency
   */
  private async checkCacheConsistency(): Promise<void> {
    try {
      // Simulação - em produção, verificar consistência do cache
      const isConsistent = true;
      const cacheSize = Math.floor(Math.random() * 1000);

      this.checks.set('cache', {
        component: 'cache',
        status: isConsistent ? 'healthy' : 'degraded',
        lastCheck: new Date().toISOString(),
        message: isConsistent ? 'Cache consistente' : 'Cache inconsistente',
        metrics: {
          cacheSize
        }
      });
    } catch (error) {
      this.checks.set('cache', {
        component: 'cache',
        status: 'unhealthy',
        lastCheck: new Date().toISOString(),
        message: `Erro ao verificar cache: ${error}`
      });
    }
  }

  /**
   * Obter saúde do sistema
   */
  getSystemHealth(): SystemHealth {
    const checks = Array.from(this.checks.values());
    
    let overall: 'healthy' | 'degraded' | 'unhealthy' = 'healthy';
    
    const unhealthyCount = checks.filter(c => c.status === 'unhealthy').length;
    const degradedCount = checks.filter(c => c.status === 'degraded').length;

    if (unhealthyCount > 0) {
      overall = 'unhealthy';
    } else if (degradedCount > 0) {
      overall = 'degraded';
    }

    return {
      overall,
      checks,
      timestamp: new Date().toISOString()
    };
  }

  /**
   * Emitir evento de saúde
   */
  private emitHealthEvent(health: SystemHealth): void {
    eventBus.emit({
      type: 'analytics' as any,
      metric: 'system_health',
      value: health.overall === 'healthy' ? 1 : health.overall === 'degraded' ? 0.5 : 0,
      severity: health.overall === 'healthy' ? 'info' as any : health.overall === 'degraded' ? 'warn' as any : 'critical' as any,
      module: Module.SYSTEM,
      source: 'system' as any,
      message: `System health: ${health.overall}`,
      id: '',
      correlationId: '',
      timestamp: new Date().toISOString()
    } as any);
  }

  /**
   * Obter check específico
   */
  getCheck(component: string): HealthCheck | undefined {
    return this.checks.get(component);
  }

  /**
   * Definir intervalo de check
   */
  setCheckInterval(intervalMs: number): void {
    this.intervalMs = intervalMs;
    
    if (this.checkInterval) {
      this.stop();
      this.start();
    }
  }

  /**
   * Executar check manual
   */
  async runManualCheck(component: string): Promise<HealthCheck> {
    switch (component) {
      case 'dashboard':
        await this.checkDashboardHealth();
        break;
      case 'websocket':
        await this.checkWebSocketHealth();
        break;
      case 'eventbus':
        await this.checkEventBusHealth();
        break;
      case 'runtime-manager':
        await this.checkRuntimeManagerHealth();
        break;
      case 'memory':
        await this.checkMemoryUsage();
        break;
      case 'cache':
        await this.checkCacheConsistency();
        break;
      default:
        throw new Error(`Componente desconhecido: ${component}`);
    }

    return this.checks.get(component)!;
  }
}

// Singleton export
export const selfMonitoringEngine = SelfMonitoringEngine.getInstance();

// CLI interface
async function main() {
  const args = process.argv.slice(2);
  const command = args[0];

  if (!command) {
    console.error('Usage: tsx self-monitoring.ts <command>');
    console.error('Commands: start, stop, health, check <component>');
    process.exit(1);
  }

  switch (command) {
    case 'start':
      selfMonitoringEngine.start();
      console.log('Self-monitoring iniciado');
      break;
    case 'stop':
      selfMonitoringEngine.stop();
      console.log('Self-monitoring parado');
      break;
    case 'health':
      const health = selfMonitoringEngine.getSystemHealth();
      console.log(JSON.stringify(health, null, 2));
      break;
    case 'check':
      const component = args[1];
      if (!component) {
        console.error('Usage: tsx self-monitoring.ts check <component>');
        process.exit(1);
      }
      const check = await selfMonitoringEngine.runManualCheck(component);
      console.log(JSON.stringify(check, null, 2));
      break;
    default:
      console.error('Unknown command:', command);
      console.error('Commands: start, stop, health, check');
      process.exit(1);
  }
}

// Executar se chamado diretamente
if (require.main === module) {
  main();
}
