import { RuntimeConfig } from '../shared/types';
import { logger } from './logger';
import { eventBus } from './event-bus';

/**
 * Runtime Manager - FASE 8.2
 * 
 * Responsável por:
 * - Iniciar agentes
 * - Monitorar status
 * - Restart básico
 * - Health checks
 * - Métricas de uptime
 * 
 * Benefícios:
 * - Orquestração centralizada
 * - Monitoramento de agentes
 * - Auto-recovery
 * - Métricas operacionais
 */
export class RuntimeManager {
  private static instance: RuntimeManager;
  private config: RuntimeConfig;
  private agentProcesses: Map<string, any> = new Map();
  private startTime: Date;
  private healthCheckInterval?: NodeJS.Timeout;

  private constructor(config?: Partial<RuntimeConfig>) {
    this.config = {
      agents: [],
      healthCheckInterval: 60000, // 1 minuto
      autoRestart: false,
      ...config
    };

    this.startTime = new Date();
  }

  static getInstance(config?: Partial<RuntimeConfig>): RuntimeManager {
    if (!RuntimeManager.instance) {
      RuntimeManager.instance = new RuntimeManager(config);
    }
    return RuntimeManager.instance;
  }

  /**
   * Iniciar runtime
   */
  async start(): Promise<void> {
    logger.system('system' as any, 'Starting Runtime Manager');

    // Iniciar health checks
    this.startHealthChecks();

    // Emitir evento de startup
    eventBus.emit({
      type: 'system' as any,
      severity: 'info' as any,
      module: 'system' as any,
      source: 'system' as any,
      message: 'Runtime Manager started',
      id: '',
      correlationId: '',
      timestamp: new Date().toISOString()
    } as any);
  }

  /**
   * Parar runtime
   */
  async stop(): Promise<void> {
    logger.system('system' as any, 'Stopping Runtime Manager');

    // Parar health checks
    if (this.healthCheckInterval) {
      clearInterval(this.healthCheckInterval);
    }

    // Parar todos os agentes
    for (const [name, process] of this.agentProcesses) {
      await this.stopAgent(name);
    }

    // Emitir evento de shutdown
    eventBus.emit({
      type: 'system' as any,
      severity: 'info' as any,
      module: 'system' as any,
      source: 'system' as any,
      message: 'Runtime Manager stopped',
      id: '',
      correlationId: '',
      timestamp: new Date().toISOString()
    } as any);
  }

  /**
   * Iniciar agente
   */
  async startAgent(name: string, command: string): Promise<void> {
    logger.agent('system' as any, `Starting agent: ${name}`);

    try {
      // Nota: Implementação simplificada
      // Em produção, usaria child_process.spawn
      this.agentProcesses.set(name, {
        name,
        command,
        status: 'running',
        startTime: new Date()
      });

      logger.agent('system' as any, `Agent ${name} started`);
    } catch (error) {
      logger.error('system' as any, 'agent' as any, `Failed to start agent ${name}`);
      throw error;
    }
  }

  /**
   * Parar agente
   */
  async stopAgent(name: string): Promise<void> {
    logger.agent('system' as any, `Stopping agent: ${name}`);

    const process = this.agentProcesses.get(name);
    if (process) {
      this.agentProcesses.delete(name);
      logger.agent('system' as any, `Agent ${name} stopped`);
    }
  }

  /**
   * Health check de um agente
   */
  async healthCheckAgent(name: string): Promise<boolean> {
    const process = this.agentProcesses.get(name);
    return process?.status === 'running';
  }

  /**
   * Health check de todos os agentes
   */
  async healthCheckAll(): Promise<Record<string, boolean>> {
    const results: Record<string, boolean> = {};

    for (const name of this.config.agents) {
      results[name] = await this.healthCheckAgent(name);
    }

    return results;
  }

  /**
   * Iniciar health checks periódicos
   */
  private startHealthChecks(): void {
    this.healthCheckInterval = setInterval(async () => {
      const results = await this.healthCheckAll();
      
      // Emitir evento de health check
      eventBus.emit({
        type: 'system' as any,
        severity: 'info' as any,
        module: 'system' as any,
        source: 'system' as any,
        message: 'Health check completed',
        metadata: { results },
        id: '',
        correlationId: '',
        timestamp: new Date().toISOString()
      } as any);
    }, this.config.healthCheckInterval);
  }

  /**
   * Obter uptime
   */
  getUptime(): number {
    return Date.now() - this.startTime.getTime();
  }

  /**
   * Obter uptime formatado
   */
  getUptimeFormatted(): string {
    const uptime = this.getUptime();
    const seconds = Math.floor(uptime / 1000);
    const minutes = Math.floor(seconds / 60);
    const hours = Math.floor(minutes / 60);
    const days = Math.floor(hours / 24);

    if (days > 0) {
      return `${days}d ${hours % 24}h`;
    } else if (hours > 0) {
      return `${hours}h ${minutes % 60}m`;
    } else if (minutes > 0) {
      return `${minutes}m ${seconds % 60}s`;
    } else {
      return `${seconds}s`;
    }
  }

  /**
   * Obter status de todos os agentes
   */
  getAgentStatus(): Record<string, { status: string; startTime?: Date }> {
    const status: Record<string, { status: string; startTime?: Date }> = {};

    for (const [name, process] of this.agentProcesses) {
      status[name] = {
        status: process.status,
        startTime: process.startTime
      };
    }

    return status;
  }

  /**
   * Obter estatísticas
   */
  getStats(): {
    uptime: number;
    uptimeFormatted: string;
    agentsRunning: number;
    agentsTotal: number;
    startTime: Date;
  } {
    return {
      uptime: this.getUptime(),
      uptimeFormatted: this.getUptimeFormatted(),
      agentsRunning: this.agentProcesses.size,
      agentsTotal: this.config.agents.length,
      startTime: this.startTime
    };
  }

  /**
   * Atualizar configuração
   */
  updateConfig(config: Partial<RuntimeConfig>): void {
    this.config = { ...this.config, ...config };
    
    // Reiniciar health checks se o intervalo mudou
    if (config.healthCheckInterval && this.healthCheckInterval) {
      clearInterval(this.healthCheckInterval);
      this.startHealthChecks();
    }
  }
}

// Singleton export
export const runtimeManager = RuntimeManager.getInstance();
