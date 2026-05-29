import { Module } from '../shared/types';
import { Severity } from '../shared/types';

/**
 * Noise Suppression - FASE 10.5
 * 
 * Reduzir ansiedade operacional.
 * 
 * Noise suppression:
 * - Esconder warnings irrelevantes
 * - Esconder eventos repetitivos
 * - Esconder spam
 * 
 * Critical-first UI:
 * - Sempre destacar tenant leakage
 * - Sempre destacar fiscal risk
 * - Sempre destacar RBAC
 * - Sempre destacar deploy blocked
 * 
 * Calm Mode:
 * - Modo "somente riscos críticos"
 */

export interface EventFilter {
  id: string;
  pattern: string;
  type: 'spam' | 'repetitive' | 'irrelevant' | 'duplicate';
  count: number;
  lastSeen: string;
  action: 'hide' | 'deduplicate' | 'show';
}

export interface NoiseSuppressionConfig {
  enabled: boolean;
  calmMode: boolean;
  filters: EventFilter[];
  criticalOnly: boolean;
}

export class NoiseSuppressionEngine {
  private static instance: NoiseSuppressionEngine;
  private config: NoiseSuppressionConfig = {
    enabled: true,
    calmMode: false,
    filters: [],
    criticalOnly: false
  };

  // Padrões de spam conhecidos
  private readonly spamPatterns = [
    /connection.*timeout/i,
    /retry.*attempt/i,
    /ping.*pong/i,
    /heartbeat/i,
    /keepalive/i
  ];

  // Padrões irrelevantes
  private readonly irrelevantPatterns = [
    /debug.*info/i,
    /verbose.*log/i,
    /trace.*event/i
  ];

  // Padrões críticos (SEMPRE mostrar)
  private readonly criticalPatterns = [
    /tenant.*leakage/i,
    /fiscal.*risk/i,
    /rbac.*violation/i,
    /deploy.*block/i,
    /security.*breach/i,
    /data.*loss/i,
    /critical.*error/i
  ];

  private constructor() {}

  static getInstance(): NoiseSuppressionEngine {
    if (!NoiseSuppressionEngine.instance) {
      NoiseSuppressionEngine.instance = new NoiseSuppressionEngine();
    }
    return NoiseSuppressionEngine.instance;
  }

  /**
   * Filtrar evento
   */
  shouldShowEvent(event: {
    severity: string;
    module: string;
    message: string;
    metadata?: any;
  }): boolean {
    // Se desabilitado, mostrar tudo
    if (!this.config.enabled) {
      return true;
    }

    // Calm mode: mostrar apenas críticos
    if (this.config.calmMode || this.config.criticalOnly) {
      return this.isCritical(event);
    }

    // Verificar se é crítico (sempre mostrar)
    if (this.isCritical(event)) {
      return true;
    }

    // Verificar se é spam
    if (this.isSpam(event)) {
      return false;
    }

    // Verificar se é irrelevante
    if (this.isIrrelevant(event)) {
      return false;
    }

    // Verificar se é repetitivo
    if (this.isRepetitive(event)) {
      return false;
    }

    return true;
  }

  /**
   * Verificar se evento é crítico
   */
  private isCritical(event: {
    severity: string;
    module: string;
    message: string;
    metadata?: any;
  }): boolean {
    // Severidade crítica
    if (event.severity === 'critical') {
      return true;
    }

    // Padrões críticos na mensagem
    for (const pattern of this.criticalPatterns) {
      if (pattern.test(event.message)) {
        return true;
      }
    }

    // Módulos críticos
    const criticalModules = [Module.RBAC, Module.MULTI_TENANT, Module.FISCAL];
    if (criticalModules.includes(event.module as Module)) {
      return event.severity === 'high' || event.severity === 'critical';
    }

    return false;
  }

  /**
   * Verificar se evento é spam
   */
  private isSpam(event: {
    severity: string;
    module: string;
    message: string;
  }): boolean {
    // Spam patterns
    for (const pattern of this.spamPatterns) {
      if (pattern.test(event.message)) {
        this.recordFilter(event.message, 'spam');
        return true;
      }
    }

    // Eventos de baixa severidade em módulos não críticos
    if (event.severity === 'low' || event.severity === 'info') {
      const nonCriticalModules = [Module.SYSTEM];
      if (nonCriticalModules.includes(event.module as Module)) {
        this.recordFilter(event.message, 'spam');
        return true;
      }
    }

    return false;
  }

  /**
   * Verificar se evento é irrelevante
   */
  private isIrrelevant(event: {
    severity: string;
    module: string;
    message: string;
  }): boolean {
    for (const pattern of this.irrelevantPatterns) {
      if (pattern.test(event.message)) {
        this.recordFilter(event.message, 'irrelevant');
        return true;
      }
    }

    return false;
  }

  /**
   * Verificar se evento é repetitivo
   */
  private isRepetitive(event: {
    message: string;
  }): boolean {
    const message = event.message.toLowerCase();
    
    // Procurar filtro existente
    const existingFilter = this.config.filters.find(f => 
      f.pattern.toLowerCase() === message || 
      message.includes(f.pattern.toLowerCase())
    );

    if (existingFilter) {
      existingFilter.count++;
      existingFilter.lastSeen = new Date().toISOString();
      
      // Se ocorreu mais de 3 vezes nos últimos 5 minutos, esconder
      if (existingFilter.count > 3) {
        existingFilter.action = 'hide';
        return true;
      }
    } else {
      // Criar novo filtro
      this.config.filters.push({
        id: crypto.randomUUID(),
        pattern: event.message,
        type: 'repetitive',
        count: 1,
        lastSeen: new Date().toISOString(),
        action: 'show'
      });
    }

    return false;
  }

  /**
   * Registrar filtro
   */
  private recordFilter(message: string, type: 'spam' | 'irrelevant' | 'duplicate'): void {
    const existing = this.config.filters.find(f => 
      f.pattern === message && f.type === type
    );

    if (existing) {
      existing.count++;
      existing.lastSeen = new Date().toISOString();
    } else {
      this.config.filters.push({
        id: crypto.randomUUID(),
        pattern: message,
        type,
        count: 1,
        lastSeen: new Date().toISOString(),
        action: 'hide'
      });
    }
  }

  /**
   * Ativar Calm Mode
   */
  enableCalmMode(): void {
    this.config.calmMode = true;
    this.config.criticalOnly = true;
  }

  /**
   * Desativar Calm Mode
   */
  disableCalmMode(): void {
    this.config.calmMode = false;
    this.config.criticalOnly = false;
  }

  /**
   * Ativar/Desativar noise suppression
   */
  setEnabled(enabled: boolean): void {
    this.config.enabled = enabled;
  }

  /**
   * Obter configuração atual
   */
  getConfig(): NoiseSuppressionConfig {
    return { ...this.config };
  }

  /**
   * Limpar filtros
   */
  clearFilters(): void {
    this.config.filters = [];
  }

  /**
   * Obter estatísticas de filtragem
   */
  getFilterStats(): {
    totalFilters: number;
    spamCount: number;
    irrelevantCount: number;
    repetitiveCount: number;
    duplicateCount: number;
  } {
    return {
      totalFilters: this.config.filters.length,
      spamCount: this.config.filters.filter(f => f.type === 'spam').length,
      irrelevantCount: this.config.filters.filter(f => f.type === 'irrelevant').length,
      repetitiveCount: this.config.filters.filter(f => f.type === 'repetitive').length,
      duplicateCount: this.config.filters.filter(f => f.type === 'duplicate').length
    };
  }
}

// Singleton export
export const noiseSuppressionEngine = NoiseSuppressionEngine.getInstance();
