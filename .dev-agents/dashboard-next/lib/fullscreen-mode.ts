/**
 * Fullscreen Operational Mode - FASE 12.1.4
 * 
 * Modo fullscreen para operação imersiva.
 * 
 * Foco:
 * - Simples e funcional
 * - UX imersiva
 * - Performance otimizada
 * - Não overengineer
 */

export type FullscreenMode = 'off' | 'dashboard' | 'stream' | 'timeline';

export interface FullscreenConfig {
  mode: FullscreenMode;
  hideUI: boolean;
  hideSidebar: boolean;
  hideHeader: boolean;
  autoHide: boolean;
  autoHideDelay: number;
}

/**
 * Configurações de modo fullscreen
 */
export const fullscreenConfigs: Record<FullscreenMode, FullscreenConfig> = {
  off: {
    mode: 'off',
    hideUI: false,
    hideSidebar: false,
    hideHeader: false,
    autoHide: false,
    autoHideDelay: 3000
  },
  dashboard: {
    mode: 'dashboard',
    hideUI: true,
    hideSidebar: true,
    hideHeader: false,
    autoHide: false,
    autoHideDelay: 3000
  },
  stream: {
    mode: 'stream',
    hideUI: true,
    hideSidebar: true,
    hideHeader: true,
    autoHide: true,
    autoHideDelay: 2000
  },
  timeline: {
    mode: 'timeline',
    hideUI: true,
    hideSidebar: true,
    hideHeader: false,
    autoHide: true,
    autoHideDelay: 3000
  }
};

/**
 * Hook para gerenciar modo fullscreen
 */
export class FullscreenModeManager {
  private currentMode: FullscreenMode;
  private config: FullscreenConfig;
  private autoHideTimer: NodeJS.Timeout | null = null;

  constructor(initialMode: FullscreenMode = 'off') {
    this.currentMode = initialMode;
    this.config = fullscreenConfigs[initialMode];
  }

  /**
   * Obter modo atual
   */
  getMode(): FullscreenMode {
    return this.currentMode;
  }

  /**
   * Definir modo
   */
  setMode(mode: FullscreenMode): void {
    this.currentMode = mode;
    this.config = fullscreenConfigs[mode];
    
    // Limpar timer anterior
    this.clearAutoHideTimer();
    
    // Iniciar auto-hide se necessário
    if (this.config.autoHide) {
      this.startAutoHideTimer();
    }
  }

  /**
   * Obter configuração atual
   */
  getConfig(): FullscreenConfig {
    return { ...this.config };
  }

  /**
   * Entrar em fullscreen
   */
  enterFullscreen(): void {
    if (typeof document !== 'undefined' && document.documentElement.requestFullscreen) {
      document.documentElement.requestFullscreen().catch(err => {
        console.error('Erro ao entrar em fullscreen:', err);
      });
    }
  }

  /**
   * Sair de fullscreen
   */
  exitFullscreen(): void {
    if (typeof document !== 'undefined' && document.exitFullscreen) {
      document.exitFullscreen().catch(err => {
        console.error('Erro ao sair de fullscreen:', err);
      });
    }
  }

  /**
   * Alternar fullscreen
   */
  toggleFullscreen(): void {
    if (typeof document !== 'undefined' && document.fullscreenElement) {
      this.exitFullscreen();
    } else {
      this.enterFullscreen();
    }
  }

  /**
   * Entrar em modo dashboard fullscreen
   */
  enterDashboardMode(): void {
    this.setMode('dashboard');
    this.enterFullscreen();
  }

  /**
   * Entrar em modo stream fullscreen
   */
  enterStreamMode(): void {
    this.setMode('stream');
    this.enterFullscreen();
  }

  /**
   * Entrar em modo timeline fullscreen
   */
  enterTimelineMode(): void {
    this.setMode('timeline');
    this.enterFullscreen();
  }

  /**
   * Sair de todos os modos fullscreen
   */
  exitAllModes(): void {
    this.setMode('off');
    this.exitFullscreen();
  }

  /**
   * Iniciar timer de auto-hide
   */
  private startAutoHideTimer(): void {
    this.clearAutoHideTimer();
    
    this.autoHideTimer = setTimeout(() => {
      this.config.hideUI = true;
      this.config.hideSidebar = true;
      this.config.hideHeader = true;
    }, this.config.autoHideDelay);
  }

  /**
   * Limpar timer de auto-hide
   */
  private clearAutoHideTimer(): void {
    if (this.autoHideTimer) {
      clearTimeout(this.autoHideTimer);
      this.autoHideTimer = null;
    }
  }

  /**
   * Mostrar UI (cancelar auto-hide)
   */
  showUI(): void {
    this.config.hideUI = false;
    this.config.hideSidebar = false;
    this.config.hideHeader = false;
    
    if (this.config.autoHide) {
      this.startAutoHideTimer();
    }
  }

  /**
   * Esconder UI manualmente
   */
  hideUI(): void {
    this.config.hideUI = true;
    this.config.hideSidebar = true;
    this.config.hideHeader = true;
    this.clearAutoHideTimer();
  }

  /**
   * Resetar para modo off
   */
  resetToOff(): void {
    this.setMode('off');
    this.exitFullscreen();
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
      this.currentMode = parsed.mode || 'off';
      this.config = parsed.config || fullscreenConfigs[this.currentMode];
    } catch (error) {
      console.error('Erro ao carregar configuração:', error);
    }
  }

  /**
   * Cleanup
   */
  destroy(): void {
    this.clearAutoHideTimer();
  }
}

/**
 * Hook React para fullscreen mode
 */
export const useFullscreenMode = (initialMode?: FullscreenMode) => {
  const manager = new FullscreenModeManager(initialMode);
  
  return {
    manager,
    mode: manager.getMode(),
    config: manager.getConfig(),
    enterFullscreen: () => manager.enterFullscreen(),
    exitFullscreen: () => manager.exitFullscreen(),
    toggleFullscreen: () => manager.toggleFullscreen(),
    enterDashboardMode: () => manager.enterDashboardMode(),
    enterStreamMode: () => manager.enterStreamMode(),
    enterTimelineMode: () => manager.enterTimelineMode(),
    exitAllModes: () => manager.exitAllModes(),
    showUI: () => manager.showUI(),
    hideUI: () => manager.hideUI(),
    resetToOff: () => manager.resetToOff()
  };
};
