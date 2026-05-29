import { promises as fs } from 'fs';
import path from 'path';
import { LoggerConfig, Severity, Module, Source } from '../shared/types';
import { eventBus } from './event-bus';

/**
 * Logger Central - FASE 8.1
 * 
 * Padroniza logging em todo o sistema.
 * 
 * Níveis:
 * - DEBUG: Informação detalhada para debugging
 * - INFO: Informações gerais
 * - WARN: Avisos que não impedem execução
 * - ERROR: Erros que impedem execução
 * - SYSTEM: Eventos de sistema
 * - AGENT: Eventos de agentes
 * 
 * Formato consistente com:
 * - correlationId
 * - timestamp
 * - module
 * - source
 * - severity
 */
export class Logger {
  private static instance: Logger;
  private config: LoggerConfig;
  private logFile: string;

  private constructor(config?: Partial<LoggerConfig>) {
    this.config = {
      level: 'info',
      includeTimestamp: true,
      includeCorrelationId: true,
      output: 'both',
      ...config
    };

    this.logFile = path.join(process.cwd(), '.dev-agents', 'logs', 'system.log');
    this.ensureLogDirectory();
  }

  static getInstance(config?: Partial<LoggerConfig>): Logger {
    if (!Logger.instance) {
      Logger.instance = new Logger(config);
    }
    return Logger.instance;
  }

  private async ensureLogDirectory(): Promise<void> {
    const logDir = path.dirname(this.logFile);
    try {
      await fs.mkdir(logDir, { recursive: true });
    } catch (error) {
      console.error('Failed to create log directory:', error);
    }
  }

  /**
   * Formatar log entry
   */
  private formatLogEntry(
    level: string,
    module: Module,
    source: Source,
    message: string,
    correlationId?: string,
    metadata?: Record<string, any>
  ): string {
    const timestamp = this.config.includeTimestamp ? new Date().toISOString() : '';
    const correlation = this.config.includeCorrelationId && correlationId ? `[${correlationId}]` : '';
    const meta = metadata ? ` ${JSON.stringify(metadata)}` : '';

    return `[${timestamp}] [${level.toUpperCase()}] [${module}] [${source}]${correlation} ${message}${meta}`;
  }

  /**
   * Escrever log
   */
  private async writeLog(entry: string): Promise<void> {
    if (this.config.output === 'console' || this.config.output === 'both') {
      console.log(entry);
    }

    if (this.config.output === 'file' || this.config.output === 'both') {
      try {
        await fs.appendFile(this.logFile, entry + '\n', 'utf-8');
      } catch (error) {
        console.error('Failed to write to log file:', error);
      }
    }
  }

  /**
   * Log DEBUG
   */
  async debug(
    module: Module,
    source: Source,
    message: string,
    correlationId?: string,
    metadata?: Record<string, any>
  ): Promise<void> {
    if (this.config.level !== 'debug') {
      return;
    }

    const entry = this.formatLogEntry('debug', module, source, message, correlationId, metadata);
    await this.writeLog(entry);
  }

  /**
   * Log INFO
   */
  async info(
    module: Module,
    source: Source,
    message: string,
    correlationId?: string,
    metadata?: Record<string, any>
  ): Promise<void> {
    if (this.config.level === 'error') {
      return;
    }

    const entry = this.formatLogEntry('info', module, source, message, correlationId, metadata);
    await this.writeLog(entry);
  }

  /**
   * Log WARN
   */
  async warn(
    module: Module,
    source: Source,
    message: string,
    correlationId?: string,
    metadata?: Record<string, any>
  ): Promise<void> {
    if (this.config.level === 'error') {
      return;
    }

    const entry = this.formatLogEntry('warn', module, source, message, correlationId, metadata);
    await this.writeLog(entry);
  }

  /**
   * Log ERROR
   */
  async error(
    module: Module,
    source: Source,
    message: string,
    correlationId?: string,
    metadata?: Record<string, any>
  ): Promise<void> {
    const entry = this.formatLogEntry('error', module, source, message, correlationId, metadata);
    await this.writeLog(entry);
  }

  /**
   * Log SYSTEM
   */
  async system(
    module: Module,
    message: string,
    correlationId?: string,
    metadata?: Record<string, any>
  ): Promise<void> {
    const entry = this.formatLogEntry('system', module, 'system' as Source, message, correlationId, metadata);
    await this.writeLog(entry);
  }

  /**
   * Log AGENT
   */
  async agent(
    module: Module,
    message: string,
    correlationId?: string,
    metadata?: Record<string, any>
  ): Promise<void> {
    const entry = this.formatLogEntry('agent', module, 'agent' as Source, message, correlationId, metadata);
    await this.writeLog(entry);
  }

  /**
   * Log com evento automático no event bus
   */
  async logWithEvent(
    severity: Severity,
    module: Module,
    source: Source,
    message: string,
    correlationId?: string,
    metadata?: Record<string, any>
  ): Promise<void> {
    // Log normal
    switch (severity) {
      case 'critical':
      case 'high':
        await this.error(module, source, message, correlationId, metadata);
        break;
      case 'medium':
        await this.warn(module, source, message, correlationId, metadata);
        break;
      case 'low':
      case 'info':
        await this.info(module, source, message, correlationId, metadata);
        break;
    }

    // Emitir evento no event bus
    eventBus.emit({
      type: 'analytics' as any,
      severity,
      module,
      source,
      message,
      metadata,
      id: '',
      correlationId: correlationId || '',
      timestamp: new Date().toISOString()
    } as any);
  }

  /**
   * Ler logs
   */
  async readLogs(lines?: number): Promise<string[]> {
    try {
      const content = await fs.readFile(this.logFile, 'utf-8');
      const allLines = content.split('\n').filter(line => line.trim());

      if (lines) {
        return allLines.slice(-lines);
      }

      return allLines;
    } catch (error) {
      // Arquivo não existe ainda
      if ((error as any).code === 'ENOENT') {
        return [];
      }
      console.error('Failed to read logs:', error);
      throw error;
    }
  }

  /**
   * Limpar logs
   */
  async clearLogs(): Promise<void> {
    try {
      await fs.writeFile(this.logFile, '', 'utf-8');
    } catch (error) {
      console.error('Failed to clear logs:', error);
      throw error;
    }
  }

  /**
   * Atualizar configuração
   */
  updateConfig(config: Partial<LoggerConfig>): void {
    this.config = { ...this.config, ...config };
  }
}

// Singleton export
export const logger = Logger.getInstance();
