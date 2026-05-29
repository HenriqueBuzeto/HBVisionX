import { SessionContext } from '../../core/session-context';

/**
 * Contextual Layout - FASE 10.1
 * 
 * Layout adaptativo baseado em Session Context.
 * 
 * Exemplo:
 * FOCUS: Fiscal
 * Dashboard automaticamente:
 * - mostra riscos fiscais primeiro
 * - timeline fiscal
 * - workflows fiscais
 * - preflight
 * - Focus provider
 * - séries/numeração
 */

export interface WidgetConfig {
  id: string;
  component: string;
  priority: number;
  size: 'small' | 'medium' | 'large' | 'full';
  position: 'top' | 'middle' | 'bottom';
  contexts: SessionContext[];
  defaultVisible: boolean;
}

export interface LayoutConfig {
  widgets: WidgetConfig[];
  grid: {
    columns: number;
    rows: number;
  };
}

export class ContextualLayoutManager {
  private static instance: ContextualLayoutManager;
  
  private constructor() {}

  static getInstance(): ContextualLayoutManager {
    if (!ContextualLayoutManager.instance) {
      ContextualLayoutManager.instance = new ContextualLayoutManager();
    }
    return ContextualLayoutManager.instance;
  }

  /**
   * Obter layout baseado no session context
   */
  getLayout(context: SessionContext): LayoutConfig {
    switch (context) {
      case 'fiscal':
        return this.getFiscalLayout();
      case 'financeiro':
        return this.getFinanceiroLayout();
      case 'pdv':
        return this.getPdvLayout();
      case 'migration':
        return this.getMigrationLayout();
      case 'rbac':
        return this.getRbacLayout();
      case 'frontend':
        return this.getFrontendLayout();
      case 'backend':
        return this.getBackendLayout();
      default:
        return this.getGeneralLayout();
    }
  }

  /**
   * Layout Fiscal
   */
  private getFiscalLayout(): LayoutConfig {
    return {
      widgets: [
        {
          id: 'deploy-confidence',
          component: 'DeployConfidenceCard',
          priority: 1,
          size: 'medium',
          position: 'top',
          contexts: ['fiscal'],
          defaultVisible: true
        },
        {
          id: 'fiscal-risk',
          component: 'FiscalRiskPanel',
          priority: 2,
          size: 'medium',
          position: 'top',
          contexts: ['fiscal'],
          defaultVisible: true
        },
        {
          id: 'quality-gate',
          component: 'QualityGatePanel',
          priority: 3,
          size: 'medium',
          position: 'top',
          contexts: ['fiscal'],
          defaultVisible: true
        },
        {
          id: 'fiscal-timeline',
          component: 'VisualEngineeringTimeline',
          priority: 4,
          size: 'large',
          position: 'middle',
          contexts: ['fiscal'],
          defaultVisible: true
        },
        {
          id: 'live-stream',
          component: 'LiveOperationalStream',
          priority: 5,
          size: 'medium',
          position: 'middle',
          contexts: ['fiscal'],
          defaultVisible: true
        },
        {
          id: 'smart-recommendations',
          component: 'SmartRecommendationsPanel',
          priority: 6,
          size: 'medium',
          position: 'bottom',
          contexts: ['fiscal'],
          defaultVisible: true
        },
        {
          id: 'incident-inbox',
          component: 'IncidentInbox',
          priority: 7,
          size: 'medium',
          position: 'bottom',
          contexts: ['fiscal'],
          defaultVisible: true
        }
      ],
      grid: {
        columns: 3,
        rows: 4
      }
    };
  }

  /**
   * Layout Financeiro
   */
  private getFinanceiroLayout(): LayoutConfig {
    return {
      widgets: [
        {
          id: 'deploy-confidence',
          component: 'DeployConfidenceCard',
          priority: 1,
          size: 'medium',
          position: 'top',
          contexts: ['financeiro'],
          defaultVisible: true
        },
        {
          id: 'finance-risk',
          component: 'FinanceRiskPanel',
          priority: 2,
          size: 'medium',
          position: 'top',
          contexts: ['financeiro'],
          defaultVisible: true
        },
        {
          id: 'quality-gate',
          component: 'QualityGatePanel',
          priority: 3,
          size: 'medium',
          position: 'top',
          contexts: ['financeiro'],
          defaultVisible: true
        },
        {
          id: 'finance-timeline',
          component: 'VisualEngineeringTimeline',
          priority: 4,
          size: 'large',
          position: 'middle',
          contexts: ['financeiro'],
          defaultVisible: true
        },
        {
          id: 'live-stream',
          component: 'LiveOperationalStream',
          priority: 5,
          size: 'medium',
          position: 'middle',
          contexts: ['financeiro'],
          defaultVisible: true
        },
        {
          id: 'smart-recommendations',
          component: 'SmartRecommendationsPanel',
          priority: 6,
          size: 'medium',
          position: 'bottom',
          contexts: ['financeiro'],
          defaultVisible: true
        }
      ],
      grid: {
        columns: 3,
        rows: 4
      }
    };
  }

  /**
   * Layout PDV
   */
  private getPdvLayout(): LayoutConfig {
    return {
      widgets: [
        {
          id: 'deploy-confidence',
          component: 'DeployConfidenceCard',
          priority: 1,
          size: 'medium',
          position: 'top',
          contexts: ['pdv'],
          defaultVisible: true
        },
        {
          id: 'pdv-risk',
          component: 'PDVRiskPanel',
          priority: 2,
          size: 'medium',
          position: 'top',
          contexts: ['pdv'],
          defaultVisible: true
        },
        {
          id: 'quality-gate',
          component: 'QualityGatePanel',
          priority: 3,
          size: 'medium',
          position: 'top',
          contexts: ['pdv'],
          defaultVisible: true
        },
        {
          id: 'pdv-timeline',
          component: 'VisualEngineeringTimeline',
          priority: 4,
          size: 'large',
          position: 'middle',
          contexts: ['pdv'],
          defaultVisible: true
        },
        {
          id: 'live-stream',
          component: 'LiveOperationalStream',
          priority: 5,
          size: 'medium',
          position: 'middle',
          contexts: ['pdv'],
          defaultVisible: true
        }
      ],
      grid: {
        columns: 3,
        rows: 4
      }
    };
  }

  /**
   * Layout Migration
   */
  private getMigrationLayout(): LayoutConfig {
    return {
      widgets: [
        {
          id: 'deploy-confidence',
          component: 'DeployConfidenceCard',
          priority: 1,
          size: 'medium',
          position: 'top',
          contexts: ['migration'],
          defaultVisible: true
        },
        {
          id: 'migration-safety',
          component: 'MigrationSafetyPanel',
          priority: 2,
          size: 'medium',
          position: 'top',
          contexts: ['migration'],
          defaultVisible: true
        },
        {
          id: 'quality-gate',
          component: 'QualityGatePanel',
          priority: 3,
          size: 'medium',
          position: 'top',
          contexts: ['migration'],
          defaultVisible: true
        },
        {
          id: 'migration-timeline',
          component: 'VisualEngineeringTimeline',
          priority: 4,
          size: 'large',
          position: 'middle',
          contexts: ['migration'],
          defaultVisible: true
        },
        {
          id: 'live-stream',
          component: 'LiveOperationalStream',
          priority: 5,
          size: 'medium',
          position: 'middle',
          contexts: ['migration'],
          defaultVisible: true
        },
        {
          id: 'smart-recommendations',
          component: 'SmartRecommendationsPanel',
          priority: 6,
          size: 'medium',
          position: 'bottom',
          contexts: ['migration'],
          defaultVisible: true
        }
      ],
      grid: {
        columns: 3,
        rows: 4
      }
    };
  }

  /**
   * Layout RBAC
   */
  private getRbacLayout(): LayoutConfig {
    return {
      widgets: [
        {
          id: 'deploy-confidence',
          component: 'DeployConfidenceCard',
          priority: 1,
          size: 'medium',
          position: 'top',
          contexts: ['rbac'],
          defaultVisible: true
        },
        {
          id: 'rbac-check',
          component: 'RBACCheckPanel',
          priority: 2,
          size: 'medium',
          position: 'top',
          contexts: ['rbac'],
          defaultVisible: true
        },
        {
          id: 'quality-gate',
          component: 'QualityGatePanel',
          priority: 3,
          size: 'medium',
          position: 'top',
          contexts: ['rbac'],
          defaultVisible: true
        },
        {
          id: 'rbac-timeline',
          component: 'VisualEngineeringTimeline',
          priority: 4,
          size: 'large',
          position: 'middle',
          contexts: ['rbac'],
          defaultVisible: true
        },
        {
          id: 'live-stream',
          component: 'LiveOperationalStream',
          priority: 5,
          size: 'medium',
          position: 'middle',
          contexts: ['rbac'],
          defaultVisible: true
        }
      ],
      grid: {
        columns: 3,
        rows: 4
      }
    };
  }

  /**
   * Layout Frontend
   */
  private getFrontendLayout(): LayoutConfig {
    return {
      widgets: [
        {
          id: 'deploy-confidence',
          component: 'DeployConfidenceCard',
          priority: 1,
          size: 'medium',
          position: 'top',
          contexts: ['frontend'],
          defaultVisible: true
        },
        {
          id: 'frontend-risk',
          component: 'FrontendRiskPanel',
          priority: 2,
          size: 'medium',
          position: 'top',
          contexts: ['frontend'],
          defaultVisible: true
        },
        {
          id: 'quality-gate',
          component: 'QualityGatePanel',
          priority: 3,
          size: 'medium',
          position: 'top',
          contexts: ['frontend'],
          defaultVisible: true
        },
        {
          id: 'frontend-timeline',
          component: 'VisualEngineeringTimeline',
          priority: 4,
          size: 'large',
          position: 'middle',
          contexts: ['frontend'],
          defaultVisible: true
        },
        {
          id: 'live-stream',
          component: 'LiveOperationalStream',
          priority: 5,
          size: 'medium',
          position: 'middle',
          contexts: ['frontend'],
          defaultVisible: true
        }
      ],
      grid: {
        columns: 3,
        rows: 4
      }
    };
  }

  /**
   * Layout Backend
   */
  private getBackendLayout(): LayoutConfig {
    return {
      widgets: [
        {
          id: 'deploy-confidence',
          component: 'DeployConfidenceCard',
          priority: 1,
          size: 'medium',
          position: 'top',
          contexts: ['backend'],
          defaultVisible: true
        },
        {
          id: 'backend-risk',
          component: 'BackendRiskPanel',
          priority: 2,
          size: 'medium',
          position: 'top',
          contexts: ['backend'],
          defaultVisible: true
        },
        {
          id: 'quality-gate',
          component: 'QualityGatePanel',
          priority: 3,
          size: 'medium',
          position: 'top',
          contexts: ['backend'],
          defaultVisible: true
        },
        {
          id: 'backend-timeline',
          component: 'VisualEngineeringTimeline',
          priority: 4,
          size: 'large',
          position: 'middle',
          contexts: ['backend'],
          defaultVisible: true
        },
        {
          id: 'live-stream',
          component: 'LiveOperationalStream',
          priority: 5,
          size: 'medium',
          position: 'middle',
          contexts: ['backend'],
          defaultVisible: true
        }
      ],
      grid: {
        columns: 3,
        rows: 4
      }
    };
  }

  /**
   * Layout General (padrão)
   */
  private getGeneralLayout(): LayoutConfig {
    return {
      widgets: [
        {
          id: 'kpi-cards',
          component: 'KPICards',
          priority: 1,
          size: 'full',
          position: 'top',
          contexts: ['general'],
          defaultVisible: true
        },
        {
          id: 'risk-heatmap',
          component: 'RiskHeatmap',
          priority: 2,
          size: 'medium',
          position: 'top',
          contexts: ['general'],
          defaultVisible: true
        },
        {
          id: 'incident-timeline',
          component: 'IncidentTimeline',
          priority: 3,
          size: 'medium',
          position: 'top',
          contexts: ['general'],
          defaultVisible: true
        },
        {
          id: 'incident-inbox',
          component: 'IncidentInbox',
          priority: 4,
          size: 'medium',
          position: 'middle',
          contexts: ['general'],
          defaultVisible: true
        },
        {
          id: 'ai-cto-summary',
          component: 'AICTOSummary',
          priority: 5,
          size: 'medium',
          position: 'middle',
          contexts: ['general'],
          defaultVisible: true
        },
        {
          id: 'quality-gate',
          component: 'QualityGatePanel',
          priority: 6,
          size: 'medium',
          position: 'middle',
          contexts: ['general'],
          defaultVisible: true
        },
        {
          id: 'git-deploy',
          component: 'GitDeployPanel',
          priority: 7,
          size: 'full',
          position: 'bottom',
          contexts: ['general'],
          defaultVisible: true
        },
        {
          id: 'live-stream',
          component: 'LiveOperationalStream',
          priority: 8,
          size: 'medium',
          position: 'bottom',
          contexts: ['general'],
          defaultVisible: true
        },
        {
          id: 'visual-timeline',
          component: 'VisualEngineeringTimeline',
          priority: 9,
          size: 'medium',
          position: 'bottom',
          contexts: ['general'],
          defaultVisible: true
        }
      ],
      grid: {
        columns: 3,
        rows: 5
      }
    };
  }
}

// Singleton export
export const contextualLayoutManager = ContextualLayoutManager.getInstance();
