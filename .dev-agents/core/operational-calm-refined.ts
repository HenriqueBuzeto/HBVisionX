import { noiseSuppressionEngine } from './noise-suppression';
import { Module } from '../shared/types';

/**
 * Operational Calm Refinado - FASE 12.3
 * 
 * Refinamento do sistema de calma operacional.
 * 
 * Foco:
 * - Reduzir ansiedade operacional
 * - Agrupar eventos relacionados
 * - Destacar só o crítico
 * - Reduzir spam operacional
 */

export interface EventGroup {
  id: string;
  category: string;
  events: any[];
  priority: 'critical' | 'high' | 'medium' | 'low';
  summary: string;
  timestamp: string;
}

export interface CalmConfig {
  groupEvents: boolean;
  groupInterval: number; // ms
  hideDeduplicated: boolean;
  hideLowPriority: boolean;
  showOnlyCritical: boolean;
  maxEventsPerGroup: number;
}

/**
 * Hook para gerenciar calma operacional refinada
 */
export class OperationalCalmRefined {
  private config: CalmConfig;
  private eventGroups: Map<string, EventGroup>;
  private lastGroupTime: number;

  constructor() {
    this.config = {
      groupEvents: true,
      groupInterval: 5000, // 5 segundos
      hideDeduplicated: true,
      hideLowPriority: false,
      showOnlyCritical: false,
      maxEventsPerGroup: 10
    };
    this.eventGroups = new Map();
    this.lastGroupTime = Date.now();
  }

  /**
   * Obter configuração
   */
  getConfig(): CalmConfig {
    return { ...this.config };
  }

  /**
   * Definir configuração
   */
  setConfig(config: Partial<CalmConfig>): void {
    this.config = { ...this.config, ...config };
  }

  /**
   * Processar evento com calma operacional
   */
  processEvent(event: any): boolean {
    // Se showOnlyCritical e evento não é crítico, esconder
    if (this.config.showOnlyCritical && event.severity !== 'critical') {
      return false;
    }

    // Se hideLowPriority e evento é low, esconder
    if (this.config.hideLowPriority && event.severity === 'low') {
      return false;
    }

    // Aplicar noise suppression
    if (!noiseSuppressionEngine.shouldShowEvent(event)) {
      return false;
    }

    // Se grouping desativado, mostrar evento
    if (!this.config.groupEvents) {
      return true;
    }

    // Agrupar evento
    this.groupEvent(event);
    return false; // Evento agrupado, não mostrar individualmente
  }

  /**
   * Agrupar evento
   */
  private groupEvent(event: any): void {
    const category = this.getEventCategory(event);
    const now = Date.now();

    // Criar ou atualizar grupo
    if (!this.eventGroups.has(category)) {
      this.eventGroups.set(category, {
        id: crypto.randomUUID(),
        category,
        events: [],
        priority: this.determineGroupPriority(event),
        summary: this.generateSummary(category, event),
        timestamp: new Date().toISOString()
      });
    }

    const group = this.eventGroups.get(category)!;
    group.events.push(event);

    // Atualizar prioridade do grupo se necessário
    const eventPriority = event.severity;
    const currentPriority = group.priority;
    const priorityOrder = { critical: 0, high: 1, medium: 2, low: 3 };
    
    if (priorityOrder[eventPriority] < priorityOrder[currentPriority]) {
      group.priority = eventPriority;
    }

    // Limitar número de eventos por grupo
    if (group.events.length > this.config.maxEventsPerGroup) {
      group.events = group.events.slice(-this.config.maxEventsPerGroup);
    }
  }

  /**
   * Obter categoria do evento
   */
  private getEventCategory(event: any): string {
    const message = event.message?.toLowerCase() || '';
    const module = event.module?.toLowerCase() || '';

    // Categorias baseadas em padrões
    if (message.includes('deploy') || message.includes('build')) {
      return 'deploy';
    }
    if (message.includes('fiscal') || module.includes('fiscal')) {
      return 'fiscal';
    }
    if (message.includes('payment') || message.includes('asaas')) {
      return 'payment';
    }
    if (message.includes('incident') || message.includes('error')) {
      return 'incident';
    }
    if (message.includes('rbac') || message.includes('permission')) {
      return 'rbac';
    }
    if (message.includes('tenant') || message.includes('branch')) {
      return 'tenant';
    }

    return 'general';
  }

  /**
   * Determinar prioridade do grupo
   */
  private determineGroupPriority(event: any): 'critical' | 'high' | 'medium' | 'low' {
    const severity = event.severity?.toLowerCase();
    
    if (severity === 'critical') return 'critical';
    if (severity === 'high') return 'high';
    if (severity === 'medium') return 'medium';
    return 'low';
  }

  /**
   * Gerar resumo do grupo
   */
  private generateSummary(category: string, event: any): string {
    const count = this.eventGroups.get(category)?.events.length || 1;
    
    switch (category) {
      case 'deploy':
        return `${count} evento(s) de deploy`;
      case 'fiscal':
        return `${count} evento(s) fiscal(is)`;
      case 'payment':
        return `${count} evento(s) de pagamento`;
      case 'incident':
        return `${count} incidente(s)`;
      case 'rbac':
        return `${count} evento(s) RBAC`;
      case 'tenant':
        return `${count} evento(s) de tenant`;
      default:
        return `${count} evento(s) geral(is)`;
    }
  }

  /**
   * Obter grupos prontos para exibir
   */
  getReadyGroups(): EventGroup[] {
    const now = Date.now();
    const readyGroups: EventGroup[] = [];

    for (const [category, group] of this.eventGroups.entries()) {
      const groupAge = now - this.lastGroupTime;

      // Se grupo está pronto para exibir (passou o intervalo)
      if (groupAge >= this.config.groupInterval) {
        readyGroups.push({ ...group });
        this.eventGroups.delete(category);
      }
    }

    this.lastGroupTime = now;
    return readyGroups;
  }

  /**
   * Forçar flush de grupos
   */
  flushGroups(): EventGroup[] {
    const groups: EventGroup[] = [];

    for (const group of this.eventGroups.values()) {
      groups.push({ ...group });
    }

    this.eventGroups.clear();
    this.lastGroupTime = Date.now();

    return groups;
  }

  /**
   * Ativar modo "somente crítico"
   */
  enableCriticalOnly(): void {
    this.config.showOnlyCritical = true;
  }

  /**
   * Desativar modo "somente crítico"
   */
  disableCriticalOnly(): void {
    this.config.showOnlyCritical = false;
  }

  /**
   * Ativar agrupamento
   */
  enableGrouping(): void {
    this.config.groupEvents = true;
  }

  /**
   * Desativar agrupamento
   */
  disableGrouping(): void {
    this.config.groupEvents = false;
    this.flushGroups();
  }

  /**
   * Resetar configuração
   */
  resetConfig(): void {
    this.config = {
      groupEvents: true,
      groupInterval: 5000,
      hideDeduplicated: true,
      hideLowPriority: false,
      showOnlyCritical: false,
      maxEventsPerGroup: 10
    };
  }
}

// Singleton export
export const operationalCalmRefined = OperationalCalmRefined.getInstance();
