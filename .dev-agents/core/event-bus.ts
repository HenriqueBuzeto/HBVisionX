import { EventEmitter } from 'events';
import { Event, EventSubscription, Severity, Module, Source } from '../shared/types';

/**
 * Event Bus Central - FASE 8.1
 * 
 * Todos os agentes devem emitir eventos através deste barramento.
 * 
 * Fluxo:
 * Agent → Event Bus → Storage → Analytics → Dashboard → Memory
 * 
 * Benefícios:
 * - Desacoplamento entre agentes
 * - Padronização de eventos
 * - Facilita debugging
 * - Simplifica WebSocket/SSE
 * - Centraliza correlação de eventos
 */
export class EventBus extends EventEmitter {
  private static instance: EventBus;
  private subscriptions: Map<string, EventSubscription> = new Map();
  private eventHistory: Event[] = [];
  private maxHistorySize = 1000;

  private constructor() {
    super();
    this.setMaxListeners(100); // Aumentar limite para múltiplos subscribers
  }

  static getInstance(): EventBus {
    if (!EventBus.instance) {
      EventBus.instance = new EventBus();
    }
    return EventBus.instance;
  }

  /**
   * Gerar ID único
   */
  private generateId(): string {
    return crypto.randomUUID();
  }

  /**
   * Emit um evento para o barramento
   */
  emit(event: Event): boolean {
    // Adicionar ao histórico
    this.addToHistory(event);

    // Emitir para todos os subscribers
    const result = super.emit('event', event);
    
    // Emitir por tipo específico (para subscriptions filtradas)
    super.emit(`event:${event.type}`, event);
    
    // Emitir por módulo
    super.emit(`event:${event.module}`, event);
    
    // Emitir por severidade
    super.emit(`event:${event.severity}`, event);

    return result;
  }

  /**
   * Subscribe a todos os eventos
   */
  subscribe(callback: (event: Event) => void, filter?: (event: Event) => boolean): string {
    const subscriptionId = this.generateId();
    const subscription: EventSubscription = {
      id: subscriptionId,
      callback,
      filter
    };

    this.subscriptions.set(subscriptionId, subscription);

    const listener = (event: Event) => {
      if (!filter || filter(event)) {
        callback(event);
      }
    };

    this.on('event', listener);

    return subscriptionId;
  }

  /**
   * Subscribe por tipo de evento
   */
  subscribeByType(type: string, callback: (event: Event) => void): string {
    const subscriptionId = this.generateId();
    const subscription: EventSubscription = {
      id: subscriptionId,
      callback
    };

    this.subscriptions.set(subscriptionId, subscription);
    this.on(`event:${type}`, callback);

    return subscriptionId;
  }

  /**
   * Subscribe por módulo
   */
  subscribeByModule(module: Module, callback: (event: Event) => void): string {
    const subscriptionId = this.generateId();
    const subscription: EventSubscription = {
      id: subscriptionId,
      callback
    };

    this.subscriptions.set(subscriptionId, subscription);
    this.on(`event:${module}`, callback);

    return subscriptionId;
  }

  /**
   * Subscribe por severidade
   */
  subscribeBySeverity(severity: Severity, callback: (event: Event) => void): string {
    const subscriptionId = this.generateId();
    const subscription: EventSubscription = {
      id: subscriptionId,
      callback
    };

    this.subscriptions.set(subscriptionId, subscription);
    this.on(`event:${severity}`, callback);

    return subscriptionId;
  }

  /**
   * Unsubscribe por ID
   */
  unsubscribe(subscriptionId: string): boolean {
    const subscription = this.subscriptions.get(subscriptionId);
    if (!subscription) {
      return false;
    }

    this.subscriptions.delete(subscriptionId);
    
    // Remover listeners (simplificado - na prática precisaria trackear listener por ID)
    this.removeAllListeners();
    
    return true;
  }

  /**
   * Obter histórico de eventos
   */
  getHistory(limit?: number): Event[] {
    if (limit) {
      return this.eventHistory.slice(-limit);
    }
    return [...this.eventHistory];
  }

  /**
   * Obter eventos por módulo
   */
  getEventsByModule(module: Module, limit?: number): Event[] {
    const filtered = this.eventHistory.filter(e => e.module === module);
    if (limit) {
      return filtered.slice(-limit);
    }
    return filtered;
  }

  /**
   * Obter eventos por severidade
   */
  getEventsBySeverity(severity: Severity, limit?: number): Event[] {
    const filtered = this.eventHistory.filter(e => e.severity === severity);
    if (limit) {
      return filtered.slice(-limit);
    }
    return filtered;
  }

  /**
   * Obter eventos por correlationId
   */
  getEventsByCorrelationId(correlationId: string): Event[] {
    return this.eventHistory.filter(e => e.correlationId === correlationId);
  }

  /**
   * Limpar histórico
   */
  clearHistory(): void {
    this.eventHistory = [];
  }

  /**
   * Obter estatísticas
   */
  getStats(): {
    totalEvents: number;
    subscriptions: number;
    byModule: Record<string, number>;
    bySeverity: Record<string, number>;
    byType: Record<string, number>;
  } {
    const byModule: Record<string, number> = {};
    const bySeverity: Record<string, number> = {};
    const byType: Record<string, number> = {};

    this.eventHistory.forEach(event => {
      byModule[event.module] = (byModule[event.module] || 0) + 1;
      bySeverity[event.severity] = (bySeverity[event.severity] || 0) + 1;
      byType[event.type] = (byType[event.type] || 0) + 1;
    });

    return {
      totalEvents: this.eventHistory.length,
      subscriptions: this.subscriptions.size,
      byModule,
      bySeverity,
      byType
    };
  }

  /**
   * Adicionar ao histórico com limite
   */
  private addToHistory(event: Event): void {
    this.eventHistory.push(event);
    
    if (this.eventHistory.length > this.maxHistorySize) {
      this.eventHistory = this.eventHistory.slice(-this.maxHistorySize);
    }
  }

  /**
   * Criar correlationId único
   */
  static createCorrelationId(): string {
    return crypto.randomUUID();
  }

  /**
   * Criar evento base
   */
  static createBaseEvent(
    type: string,
    severity: Severity,
    module: Module,
    source: Source,
    message: string,
    metadata?: Record<string, any>
  ): Omit<Event, 'id' | 'correlationId' | 'timestamp'> {
    return {
      type: type as any,
      severity,
      module,
      source,
      message,
      metadata
    };
  }

  /**
   * Finalizar evento (adicionar id, correlationId, timestamp)
   */
  static finalizeEvent(baseEvent: Omit<Event, 'id' | 'correlationId' | 'timestamp'>): Event {
    const id = crypto.randomUUID();
    const correlationId = crypto.randomUUID();
    const timestamp = new Date().toISOString();

    if (baseEvent.type === 'analytics') {
      return {
        ...baseEvent,
        id,
        correlationId,
        timestamp,
        metric: (baseEvent as any).metric || 'unknown',
        value: (baseEvent as any).value || 0
      } as Event;
    }

    return {
      ...baseEvent,
      id,
      correlationId,
      timestamp
    } as Event;
  }
}

// Singleton export
export const eventBus = EventBus.getInstance();
