/**
 * Multi Monitor Mode - FASE 12.1.3
 * 
 * Suporte a múltiplos monitores para dashboard.
 * 
 * Foco:
 * - Simples e funcional
 * - Layout adaptativo por monitor
 * - SOC/NOC mode
 * - Performance otimizada
 */

export type MonitorMode = 'single' | 'dual' | 'triple' | 'soc' | 'noc';

export interface MonitorConfig {
  mode: MonitorMode;
  primaryWidgets: string[];
  secondaryWidgets: string[];
  tertiaryWidgets?: string[];
}

/**
 * Configurações de modo por monitor
 */
export const monitorConfigs: Record<MonitorMode, MonitorConfig> = {
  single: {
    mode: 'single',
    primaryWidgets: ['all'],
    secondaryWidgets: []
  },
  dual: {
    mode: 'dual',
    primaryWidgets: ['DeployConfidenceCard', 'QualityGatePanel', 'FiscalRiskPanel'],
    secondaryWidgets: ['LiveOperationalStream', 'VisualEngineeringTimeline', 'SmartRecommendationsPanel']
  },
  triple: {
    mode: 'triple',
    primaryWidgets: ['DeployConfidenceCard', 'QualityGatePanel'],
    secondaryWidgets: ['LiveOperationalStream', 'VisualEngineeringTimeline'],
    tertiaryWidgets: ['SmartRecommendationsPanel', 'IncidentInbox']
  },
  soc: {
    mode: 'soc',
    primaryWidgets: ['IncidentInbox', 'LiveOperationalStream', 'VisualEngineeringTimeline'],
    secondaryWidgets: ['DeployConfidenceCard', 'QualityGatePanel', 'EngineeringHealthScore']
  },
  noc: {
    mode: 'noc',
    primaryWidgets: ['DeployConfidenceCard', 'QualityGatePanel', 'EngineeringHealthScore'],
    secondaryWidgets: ['LiveOperationalStream', 'SmartRecommendationsPanel', 'FiscalRiskPanel']
  }
};

/**
 * Hook para gerenciar modo multi-monitor
 */
export class MultiMonitorManager {
  private currentMode: MonitorMode;
  private config: MonitorConfig;

  constructor(initialMode: MonitorMode = 'single') {
    this.currentMode = initialMode;
    this.config = monitorConfigs[initialMode];
  }

  /**
   * Obter modo atual
   */
  getMode(): MonitorMode {
    return this.currentMode;
  }

  /**
   * Definir modo
   */
  setMode(mode: MonitorMode): void {
    this.currentMode = mode;
    this.config = monitorConfigs[mode];
  }

  /**
   * Obter configuração atual
   */
  getConfig(): MonitorConfig {
    return { ...this.config };
  }

  /**
   * Obter widgets para monitor primário
   */
  getPrimaryWidgets(): string[] {
    return [...this.config.primaryWidgets];
  }

  /**
   * Obter widgets para monitor secundário
   */
  getSecondaryWidgets(): string[] {
    return [...this.config.secondaryWidgets];
  }

  /**
   * Obter widgets para monitor terciário
   */
  getTertiaryWidgets(): string[] {
    return [...(this.config.tertiaryWidgets || [])];
  }

  /**
   * Detectar número de monitores disponíveis
   */
  detectMonitors(): number {
    if (typeof window === 'undefined') return 1;
    
    // Simulação simples - em produção usar window.screen
    const screenWidth = window.screen.width;
    
    if (screenWidth >= 3840) return 3; // 4K ou maior
    if (screenWidth >= 2560) return 2; // 2K ou maior
    return 1;
  }

  /**
   * Auto-selecionar modo baseado em monitores disponíveis
   */
  autoSelectMode(): MonitorMode {
    const monitors = this.detectMonitors();
    
    switch (monitors) {
      case 1:
        this.setMode('single');
        break;
      case 2:
        this.setMode('dual');
        break;
      case 3:
      default:
        this.setMode('triple');
        break;
    }
    
    return this.currentMode;
  }

  /**
   * Alternar para modo SOC (Security Operations Center)
   */
  enableSOCMode(): void {
    this.setMode('soc');
  }

  /**
   * Alternar para modo NOC (Network Operations Center)
   */
  enableNOCMode(): void {
    this.setMode('noc');
  }

  /**
   * Resetar para modo single
   */
  resetToSingle(): void {
    this.setMode('single');
  }

  /**
   * Salvar configuração (para persistência)
   */
  saveConfig(): string {
    return JSON.stringify({
      mode: this.currentMode,
      config: this.config
    });
  }

  /**
   * Carregar configuração (da persistência)
   */
  loadConfig(configJson: string): void {
    try {
      const parsed = JSON.parse(configJson);
      this.currentMode = parsed.mode || 'single';
      this.config = parsed.config || monitorConfigs[this.currentMode];
    } catch (error) {
      console.error('Erro ao carregar configuração:', error);
    }
  }
}

/**
 * Hook React para multi-monitor
 */
export const useMultiMonitor = (initialMode?: MonitorMode) => {
  const manager = new MultiMonitorManager(initialMode);
  
  return {
    manager,
    mode: manager.getMode(),
    config: manager.getConfig(),
    primaryWidgets: manager.getPrimaryWidgets(),
    secondaryWidgets: manager.getSecondaryWidgets(),
    tertiaryWidgets: manager.getTertiaryWidgets()
  };
};
