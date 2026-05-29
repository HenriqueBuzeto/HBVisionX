/**
 * Widget Layout System - FASE 12.1.2
 * 
 * Sistema de layout de widgets com suporte a resize e drag/drop.
 * 
 * Foco:
 * - Simples e funcional
 * - Performance otimizada
 * - UX premium
 * - Não overengineer
 */

export interface WidgetPosition {
  id: string;
  x: number;
  y: number;
  width: number;
  height: number;
}

export interface WidgetLayout {
  widgets: WidgetPosition[];
  columns: number;
  rowHeight: number;
  gap: number;
}

export interface DragState {
  isDragging: boolean;
  widgetId: string | null;
  startX: number;
  startY: number;
  startPositions: WidgetPosition[];
}

export interface ResizeState {
  isResizing: boolean;
  widgetId: string | null;
  direction: 'n' | 's' | 'e' | 'w' | 'ne' | 'nw' | 'se' | 'sw' | null;
  startX: number;
  startY: number;
  startWidth: number;
  startHeight: number;
}

/**
 * Layout padrão do dashboard
 */
export const defaultLayout: WidgetLayout = {
  widgets: [],
  columns: 12,
  rowHeight: 80,
  gap: 16
};

/**
 * Hook para gerenciar layout de widgets
 */
export class WidgetLayoutManager {
  private layout: WidgetLayout;
  private dragState: DragState;
  private resizeState: ResizeState;

  constructor(initialLayout?: Partial<WidgetLayout>) {
    this.layout = { ...defaultLayout, ...initialLayout };
    this.dragState = {
      isDragging: false,
      widgetId: null,
      startX: 0,
      startY: 0,
      startPositions: []
    };
    this.resizeState = {
      isResizing: false,
      widgetId: null,
      direction: null,
      startX: 0,
      startY: 0,
      startWidth: 0,
      startHeight: 0
    };
  }

  /**
   * Obter layout atual
   */
  getLayout(): WidgetLayout {
    return { ...this.layout };
  }

  /**
   * Adicionar widget ao layout
   */
  addWidget(widget: WidgetPosition): void {
    this.layout.widgets.push({ ...widget });
  }

  /**
   * Remover widget do layout
   */
  removeWidget(widgetId: string): void {
    this.layout.widgets = this.layout.widgets.filter(w => w.id !== widgetId);
  }

  /**
   * Atualizar posição do widget
   */
  updateWidgetPosition(widgetId: string, position: Partial<WidgetPosition>): void {
    const widget = this.layout.widgets.find(w => w.id === widgetId);
    if (widget) {
      Object.assign(widget, position);
    }
  }

  /**
   * Iniciar drag
   */
  startDrag(widgetId: string, startX: number, startY: number): void {
    this.dragState = {
      isDragging: true,
      widgetId,
      startX,
      startY,
      startPositions: this.layout.widgets.map(w => ({ ...w }))
    };
  }

  /**
   * Atualizar drag
   */
  updateDrag(deltaX: number, deltaY: number): void {
    if (!this.dragState.isDragging || !this.dragState.widgetId) return;

    const widget = this.layout.widgets.find(w => w.id === this.dragState.widgetId);
    if (!widget) return;

    // Calcular nova posição em unidades de grid
    const newX = Math.round((widget.x * this.layout.gap + deltaX) / this.layout.gap);
    const newY = Math.round((widget.y * this.layout.rowHeight + deltaY) / this.layout.rowHeight);

    // Limitar aos limites do grid
    const maxX = this.layout.columns - widget.width;
    const maxY = 100; // Altura máxima arbitrária

    widget.x = Math.max(0, Math.min(newX, maxX));
    widget.y = Math.max(0, Math.min(newY, maxY));
  }

  /**
   * Finalizar drag
   */
  endDrag(): void {
    this.dragState = {
      isDragging: false,
      widgetId: null,
      startX: 0,
      startY: 0,
      startPositions: []
    };
  }

  /**
   * Iniciar resize
   */
  startResize(
    widgetId: string,
    direction: 'n' | 's' | 'e' | 'w' | 'ne' | 'nw' | 'se' | 'sw',
    startX: number,
    startY: number
  ): void {
    const widget = this.layout.widgets.find(w => w.id === widgetId);
    if (!widget) return;

    this.resizeState = {
      isResizing: true,
      widgetId,
      direction,
      startX,
      startY,
      startWidth: widget.width,
      startHeight: widget.height
    };
  }

  /**
   * Atualizar resize
   */
  updateResize(deltaX: number, deltaY: number): void {
    if (!this.resizeState.isResizing || !this.resizeState.widgetId || !this.resizeState.direction) return;

    const widget = this.layout.widgets.find(w => w.id === this.resizeState.widgetId);
    if (!widget) return;

    const { direction, startWidth, startHeight } = this.resizeState;

    // Calcular novo tamanho em unidades de grid
    let newWidth = startWidth;
    let newHeight = startHeight;

    if (direction.includes('e')) {
      newWidth = Math.round((startWidth * this.layout.gap + deltaX) / this.layout.gap);
    }
    if (direction.includes('w')) {
      newWidth = Math.round((startWidth * this.layout.gap - deltaX) / this.layout.gap);
    }
    if (direction.includes('s')) {
      newHeight = Math.round((startHeight * this.layout.rowHeight + deltaY) / this.layout.rowHeight);
    }
    if (direction.includes('n')) {
      newHeight = Math.round((startHeight * this.layout.rowHeight - deltaY) / this.layout.rowHeight);
    }

    // Limitar tamanho mínimo e máximo
    widget.width = Math.max(2, Math.min(newWidth, this.layout.columns));
    widget.height = Math.max(2, Math.min(newHeight, 20));
  }

  /**
   * Finalizar resize
   */
  endResize(): void {
    this.resizeState = {
      isResizing: false,
      widgetId: null,
      direction: null,
      startX: 0,
      startY: 0,
      startWidth: 0,
      startHeight: 0
    };
  }

  /**
   * Obter estado de drag
   */
  getDragState(): DragState {
    return { ...this.dragState };
  }

  /**
   * Obter estado de resize
   */
  getResizeState(): ResizeState {
    return { ...this.resizeState };
  }

  /**
   * Resetar layout para padrão
   */
  resetLayout(): void {
    this.layout = { ...defaultLayout };
  }

  /**
   * Salvar layout (para persistência)
   */
  saveLayout(): string {
    return JSON.stringify(this.layout);
  }

  /**
   * Carregar layout (da persistência)
   */
  loadLayout(layoutJson: string): void {
    try {
      const parsed = JSON.parse(layoutJson);
      this.layout = { ...defaultLayout, ...parsed };
    } catch (error) {
      console.error('Erro ao carregar layout:', error);
    }
  }
}

/**
 * Hook React para widget layout
 */
export const useWidgetLayout = (initialLayout?: Partial<WidgetLayout>) => {
  const manager = new WidgetLayoutManager(initialLayout);
  
  return {
    manager,
    layout: manager.getLayout(),
    dragState: manager.getDragState(),
    resizeState: manager.getResizeState()
  };
};
