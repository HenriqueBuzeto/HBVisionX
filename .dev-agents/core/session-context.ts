import { promises as fs } from 'fs';
import path from 'path';
import { Module } from '../shared/types';
import { logger } from './logger';
import { eventBus } from './event-bus';

/**
 * Session Context - FASE 9.1
 * 
 * O sistema precisa saber no que estou trabalhando agora.
 * 
 * Estados suportados:
 * - general
 * - fiscal
 * - financeiro
 * - pdv
 * - migration
 * - rbac
 * - frontend
 * - backend
 * 
 * Session Context influencia:
 * - Eventos destacados
 * - Workflows recomendados
 * - Dashboard
 * - Filtros
 * - Noise reduction
 * - AI CTO summary
 * - Deploy confidence
 */
export type SessionContext = 'general' | 'fiscal' | 'financeiro' | 'pdv' | 'migration' | 'rbac' | 'frontend' | 'backend';

export interface SessionState {
  context: SessionContext;
  setAt: string;
  metadata?: {
    branch?: string;
    task?: string;
    notes?: string;
  };
}

export class SessionContextManager {
  private static instance: SessionContextManager;
  private sessionPath: string;
  private currentState: SessionState | null = null;

  private constructor() {
    this.sessionPath = path.join(process.cwd(), '.dev-agents', 'session', 'session-state.json');
  }

  static getInstance(): SessionContextManager {
    if (!SessionContextManager.instance) {
      SessionContextManager.instance = new SessionContextManager();
    }
    return SessionContextManager.instance;
  }

  /**
   * Definir session context
   */
  async setContext(context: SessionContext, metadata?: Record<string, string>): Promise<void> {
    const state: SessionState = {
      context,
      setAt: new Date().toISOString(),
      metadata
    };

    await this.saveState(state);
    this.currentState = state;

    await logger.system(Module.SYSTEM, `Session context set to: ${context}`);

    // Emitir evento
    eventBus.emit({
      type: 'system' as any,
      severity: 'info' as any,
      module: Module.SYSTEM,
      source: 'system' as any,
      message: `Session context changed to ${context}`,
      metadata: { context, ...metadata },
      id: '',
      correlationId: '',
      timestamp: new Date().toISOString()
    } as any);
  }

  /**
   * Obter session context atual
   */
  async getContext(): Promise<SessionState | null> {
    if (this.currentState) {
      return this.currentState;
    }

    return await this.loadState();
  }

  /**
   * Limpar session context
   */
  async clearContext(): Promise<void> {
    await this.saveState(null);
    this.currentState = null;

    await logger.system(Module.SYSTEM, 'Session context cleared');

    // Emitir evento
    eventBus.emit({
      type: 'system' as any,
      severity: 'info' as any,
      module: Module.SYSTEM,
      source: 'system' as any,
      message: 'Session context cleared',
      id: '',
      correlationId: '',
      timestamp: new Date().toISOString()
    } as any);
  }

  /**
   * Salvar estado
   */
  private async saveState(state: SessionState | null): Promise<void> {
    const sessionDir = path.dirname(this.sessionPath);
    
    try {
      await fs.mkdir(sessionDir, { recursive: true });
    } catch (error) {
      // Diretório já existe
    }

    if (state) {
      await fs.writeFile(this.sessionPath, JSON.stringify(state, null, 2), 'utf-8');
    } else {
      try {
        await fs.unlink(this.sessionPath);
      } catch (error) {
        // Arquivo não existe
      }
    }
  }

  /**
   * Carregar estado
   */
  private async loadState(): Promise<SessionState | null> {
    try {
      const content = await fs.readFile(this.sessionPath, 'utf-8');
      const state = JSON.parse(content) as SessionState;
      this.currentState = state;
      return state;
    } catch (error) {
      // Arquivo não existe
      return null;
    }
  }

  /**
   * Mapear context para módulo
   */
  contextToModule(context: SessionContext): Module {
    switch (context) {
      case 'fiscal':
        return Module.FISCAL;
      case 'financeiro':
        return Module.FINANCEIRO;
      case 'pdv':
        return Module.PDV;
      case 'migration':
        return Module.MULTI_TENANT;
      case 'rbac':
        return Module.RBAC;
      case 'frontend':
        return Module.FRONTEND;
      case 'backend':
        return Module.BACKEND;
      default:
        return Module.SYSTEM;
    }
  }

  /**
   * Obter contexto padrão
   */
  static getDefaultContext(): SessionContext {
    return 'general';
  }

  /**
   * Validar context string
   */
  static isValidContext(context: string): context is SessionContext {
    const validContexts: SessionContext[] = ['general', 'fiscal', 'financeiro', 'pdv', 'migration', 'rbac', 'frontend', 'backend'];
    return validContexts.includes(context as SessionContext);
  }
}

// Singleton export
export const sessionContextManager = SessionContextManager.getInstance();

// CLI interface
async function main() {
  const args = process.argv.slice(2);
  const command = args[0];

  if (!command) {
    console.error('Usage: tsx session-context.ts <command> [args]');
    console.error('Commands: set, get, clear');
    process.exit(1);
  }

  switch (command) {
    case 'set': {
      const context = args[1];
      if (!context || !SessionContextManager.isValidContext(context)) {
        console.error('Invalid context. Valid contexts: general, fiscal, financeiro, pdv, migration, rbac, frontend, backend');
        process.exit(1);
      }
      await sessionContextManager.setContext(context);
      console.log(`Session context set to: ${context}`);
      break;
    }
    case 'get': {
      const state = await sessionContextManager.getContext();
      if (state) {
        console.log(JSON.stringify(state, null, 2));
      } else {
        console.log('No session context set');
      }
      break;
    }
    case 'clear': {
      await sessionContextManager.clearContext();
      console.log('Session context cleared');
      break;
    }
    default:
      console.error('Unknown command:', command);
      console.error('Commands: set, get, clear');
      process.exit(1);
  }
}

// Executar se chamado diretamente
if (require.main === module) {
  main().catch(console.error);
}
